using System;
using System.Collections.Generic;
using GoldMineFrontier.Core;
using GoldMineFrontier.Vehicles;

namespace GoldMineFrontier.Workers
{
    /// <summary>
    /// Machine operators (STEP 072) — the only place a miner is put in or taken out of a driver seat. The fleet keeps the seat
    /// (<see cref="EquipmentState.OperatorId"/>, saved with the machine); this class adds the rules: one seat per miner, one
    /// miner per seat, no seat for a miner with a vein job, a busy miner or one owed wages (and an unpaid operator leaves the
    /// seat at the payday). Picking another miner replaces the operator; the old one gets out. Developer decisions: the picked
    /// miner walks to the machine and gets in (scene side, MinerWorkController), a machine works only with its operator aboard
    /// and Driving, and an operator rests inside when tired.
    /// (장비 운전원 배정·교체·하차의 유일한 곳: 한 사람 한 자리, 한 자리 한 사람, 광맥 작업·급여 미지급·바쁜 광부는 불가)
    /// </summary>
    public sealed class EquipmentOperators : IDisposable
    {
        private const string LogCategory = "Vehicles";

        private readonly EquipmentFleet _fleet;
        private readonly WorkerRoster _roster;
        private readonly MinerActivities _activities;
        private readonly MinerJobs _jobs;
        private readonly Func<GameId, bool> _isUnpaid;
        private readonly EventBus _events;
        private readonly List<GameId> _scratch = new List<GameId>();

        public EquipmentOperators(EquipmentFleet fleet, WorkerRoster roster, MinerActivities activities, MinerJobs jobs,
            Func<GameId, bool> isUnpaid, EventBus events)
        {
            _fleet = fleet ?? throw new ArgumentNullException(nameof(fleet));
            _roster = roster ?? throw new ArgumentNullException(nameof(roster));
            _activities = activities ?? throw new ArgumentNullException(nameof(activities));
            _jobs = jobs;
            _isUnpaid = isUnpaid ?? (id => false);
            _events = events;
            _events?.Subscribe<PayrollPaidEvent>(OnPayrollPaid);
        }

        public void Dispose()
        {
            _events?.Unsubscribe<PayrollPaidEvent>(OnPayrollPaid);
        }

        /// <summary>The hired miner in a machine's seat, or None.</summary>
        public GameId OperatorOf(GameId equipmentId) =>
            _fleet.TryGet(equipmentId, out EquipmentState e) && e.OperatorId.IsValid && _roster.Contains(e.OperatorId) ? e.OperatorId : GameId.None;

        /// <summary>The machine whose seat a miner has, or None.</summary>
        public GameId FindMachineOf(GameId workerId)
        {
            if (!workerId.IsValid)
            {
                return GameId.None;
            }
            for (int k = 0; k < _fleet.EquipmentIds.Count; k++)
            {
                GameId id = _fleet.EquipmentIds[k];
                if (_fleet.TryGet(id, out EquipmentState e) && e.OperatorId == workerId)
                {
                    return id;
                }
            }
            return GameId.None;
        }

        public bool IsOperator(GameId workerId) => FindMachineOf(workerId).IsValid;

        /// <summary>True while an operator sits in its machine (Driving, or Resting inside).</summary>
        public bool IsAboard(GameId workerId)
        {
            MinerActivity a = _activities.Get(workerId);
            return (a == MinerActivity.Driving || a == MinerActivity.Resting) && IsOperator(workerId);
        }

        /// <summary>True when the machine's operator is aboard and Driving (the machine can move and work).</summary>
        public bool IsDriven(GameId equipmentId)
        {
            GameId op = OperatorOf(equipmentId);
            return op.IsValid && _activities.Get(op) == MinerActivity.Driving;
        }

        /// <summary>What <see cref="TryAssign"/> would answer now, without changing anything (for the picker).</summary>
        public OperatorResult Check(GameId equipmentId, GameId workerId)
        {
            if (!_fleet.TryGet(equipmentId, out EquipmentState machine))
            {
                return OperatorResult.UnknownEquipment;
            }
            if (!_roster.Contains(workerId))
            {
                return OperatorResult.UnknownWorker;
            }
            if (machine.OperatorId == workerId)
            {
                return OperatorResult.Success;
            }
            if (FindMachineOf(workerId).IsValid)
            {
                return OperatorResult.AlreadyDriving;
            }
            if (_jobs != null && _jobs.TryGetJob(workerId, out _, out _))
            {
                return OperatorResult.HasVeinJob;
            }
            if (_isUnpaid(workerId))
            {
                return OperatorResult.Unpaid;
            }
            MinerActivity activity = _activities.Get(workerId);
            if (activity != MinerActivity.Idle && activity != MinerActivity.Moving)
            {
                return OperatorResult.Busy;
            }
            return OperatorResult.Success;
        }

        /// <summary>Puts the miner in the machine's seat; an operator already there gets out (it is replaced).</summary>
        public OperatorResult TryAssign(GameId equipmentId, GameId workerId)
        {
            OperatorResult check = Check(equipmentId, workerId);
            if (check != OperatorResult.Success)
            {
                return check;
            }
            _fleet.TryGet(equipmentId, out EquipmentState machine);
            if (machine.OperatorId == workerId)
            {
                return OperatorResult.Success;
            }
            GameId old = machine.OperatorId;
            _fleet.TrySetOperator(equipmentId, workerId);
            GetOut(old);
            GameLog.Info(LogCategory, workerId + " will drive " + machine.Model.DisplayName + " (" + equipmentId + ")"
                + (old.IsValid ? ", replacing " + old : "") + ".");
            return OperatorResult.Success;
        }

        /// <summary>Takes the operator out of the machine (it gets out where the machine is and walks back).</summary>
        public OperatorResult TryRelease(GameId equipmentId)
        {
            if (!_fleet.TryGet(equipmentId, out EquipmentState machine))
            {
                return OperatorResult.UnknownEquipment;
            }
            if (!machine.OperatorId.IsValid)
            {
                return OperatorResult.NotAssigned;
            }
            GameId old = machine.OperatorId;
            _fleet.TrySetOperator(equipmentId, GameId.None);
            GetOut(old);
            GameLog.Info(LogCategory, old + " got out of " + machine.Model.DisplayName + " (" + equipmentId + ").");
            return OperatorResult.Success;
        }

        /// <summary>
        /// After loading or a new game: clears seats that no longer fit (a miner not hired, one with a vein job or owed wages, one
        /// in two seats) and puts the remaining operators back aboard (Driving). Returns how many seats were cleared.
        /// </summary>
        public int ResetToRoster()
        {
            int cleared = 0;
            var seen = new HashSet<GameId>();
            for (int k = 0; k < _fleet.EquipmentIds.Count; k++)
            {
                GameId id = _fleet.EquipmentIds[k];
                if (!_fleet.TryGet(id, out EquipmentState e) || !e.OperatorId.IsValid)
                {
                    continue;
                }
                GameId op = e.OperatorId;
                bool keep = _roster.Contains(op) && seen.Add(op) && !_isUnpaid(op) && (_jobs == null || !_jobs.TryGetJob(op, out _, out _));
                if (!keep)
                {
                    _fleet.TrySetOperator(id, GameId.None);
                    cleared++;
                    continue;
                }
                if (_activities.Get(op) == MinerActivity.Idle && _activities.TryChange(op, MinerActivity.Moving) == MinerActivityResult.Success)
                {
                    _activities.TryChange(op, MinerActivity.Driving); // loaded aboard: back in the seat at once
                }
            }
            return cleared;
        }

        // Out of the seat: no longer driving or resting inside (Idle; the scene walks it back).
        private void GetOut(GameId workerId)
        {
            if (!workerId.IsValid)
            {
                return;
            }
            MinerActivity activity = _activities.Get(workerId);
            if (activity == MinerActivity.Driving || activity == MinerActivity.Resting)
            {
                _activities.Stop(workerId);
            }
        }

        private void OnPayrollPaid(PayrollPaidEvent e)
        {
            _scratch.Clear();
            for (int k = 0; k < _fleet.EquipmentIds.Count; k++)
            {
                GameId id = _fleet.EquipmentIds[k];
                if (_fleet.TryGet(id, out EquipmentState machine) && machine.OperatorId.IsValid && _isUnpaid(machine.OperatorId))
                {
                    _scratch.Add(id);
                }
            }
            foreach (GameId id in _scratch)
            {
                if (TryRelease(id) == OperatorResult.Success)
                {
                    GameLog.Info(LogCategory, "The operator of " + id + " got out: wages unpaid.");
                }
            }
        }
    }
}
