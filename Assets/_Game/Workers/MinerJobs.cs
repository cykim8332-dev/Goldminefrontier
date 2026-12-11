using System;
using System.Collections.Generic;
using GoldMineFrontier.Core;
using GoldMineFrontier.Mining;

namespace GoldMineFrontier.Workers
{
    /// <summary>
    /// Assigns miners to ore veins and reserves their work spots (STEP 064) — the only place a miner is given or loses a vein job.
    /// The vein's worker list (<see cref="OreVeins"/>) stays the one record of who works where (max workers, never two veins);
    /// this class adds the rules and the spot each miner stands on (spot numbers 0 .. max workers − 1, one miner per spot).
    /// Developer decisions: an unpaid miner cannot be assigned, and loses its job at the payday that leaves it unpaid.
    /// Only an Idle or walking miner can be assigned. Spots follow every change of the vein lists (fired workers, other code),
    /// and are rebuilt from them after loading (<see cref="ResetToVeins"/>); they are not saved.
    /// (광부 작업 배정: 광맥 자리·작업 위치 예약, 최대 인원, 중복 배정 방지, 취소. 밀린 급여 광부는 배정 안 함)
    /// </summary>
    public sealed class MinerJobs : IDisposable
    {
        private const string LogCategory = "Workers";

        private readonly OreVeins _veins;
        private readonly WorkerRoster _roster;
        private readonly MinerActivities _activities;
        private readonly Func<GameId, bool> _isUnpaid;
        private readonly EventBus _events;
        private readonly Dictionary<GameId, Job> _jobs = new Dictionary<GameId, Job>();
        private readonly List<GameId> _scratch = new List<GameId>();

        public MinerJobs(OreVeins veins, WorkerRoster roster, MinerActivities activities, Func<GameId, bool> isUnpaid, EventBus events)
        {
            _veins = veins ?? throw new ArgumentNullException(nameof(veins));
            _roster = roster ?? throw new ArgumentNullException(nameof(roster));
            _activities = activities;
            _isUnpaid = isUnpaid ?? (id => false);
            _events = events;
            _events?.Subscribe<VeinChangedEvent>(OnVeinChanged);
            _events?.Subscribe<PayrollPaidEvent>(OnPayrollPaid);
            ResetToVeins();
        }

        public void Dispose()
        {
            _events?.Unsubscribe<VeinChangedEvent>(OnVeinChanged);
            _events?.Unsubscribe<PayrollPaidEvent>(OnPayrollPaid);
            _jobs.Clear();
        }

        /// <summary>Number of miners with a vein job.</summary>
        public int Count
        {
            get
            {
                int count = 0;
                foreach (GameId veinId in _veins.VeinIds)
                {
                    if (_veins.TryGet(veinId, out OreVeinState vein))
                    {
                        foreach (GameId workerId in vein.WorkerIds)
                        {
                            if (_jobs.TryGetValue(workerId, out Job job) && job.Vein == veinId)
                            {
                                count++;
                            }
                        }
                    }
                }
                return count;
            }
        }

        /// <summary>The vein and work spot of a miner, if it has a job.</summary>
        public bool TryGetJob(GameId workerId, out GameId veinId, out int spot)
        {
            if (TryGetLiveJob(workerId, out Job job))
            {
                veinId = job.Vein;
                spot = job.Spot;
                return true;
            }
            veinId = GameId.None;
            spot = -1;
            return false;
        }

        /// <summary>The miner's vein, or None.</summary>
        public GameId VeinOf(GameId workerId) => TryGetLiveJob(workerId, out Job job) ? job.Vein : GameId.None;

        // A job is live only while the vein still lists the miner (vein lists can be replaced without events: new game, loading).
        private bool TryGetLiveJob(GameId workerId, out Job job)
        {
            if (_jobs.TryGetValue(workerId, out job))
            {
                if (_veins.FindVeinOf(workerId) == job.Vein)
                {
                    return true;
                }
                _jobs.Remove(workerId);
            }
            return false;
        }

        /// <summary>The miner on spot <paramref name="spot"/> of a vein, or None.</summary>
        public GameId WorkerAt(GameId veinId, int spot)
        {
            if (!_veins.TryGet(veinId, out OreVeinState vein))
            {
                return GameId.None;
            }
            foreach (GameId workerId in vein.WorkerIds)
            {
                if (_jobs.TryGetValue(workerId, out Job job) && job.Vein == veinId && job.Spot == spot)
                {
                    return workerId;
                }
            }
            return GameId.None;
        }

        /// <summary>What <see cref="TryAssign"/> would answer now (nothing changes).</summary>
        /// <summary>STEP 072: true for a miner with a driver seat (set by the worker system) — an operator gets no vein job.</summary>
        public Func<GameId, bool> IsOperator { get; set; }

        public AssignResult Check(GameId workerId, GameId veinId)
        {
            if (!_roster.Contains(workerId))
            {
                return AssignResult.UnknownWorker;
            }
            if (!_veins.TryGet(veinId, out OreVeinState vein))
            {
                return AssignResult.UnknownVein;
            }
            if (_veins.FindVeinOf(workerId).IsValid)
            {
                return AssignResult.AlreadyAssigned;
            }
            if (vein.IsDepleted)
            {
                return AssignResult.VeinDepleted;
            }
            if (!vein.HasFreeWorkerSlot || FreeSpot(vein) < 0)
            {
                return AssignResult.VeinFull;
            }
            if (_isUnpaid(workerId))
            {
                return AssignResult.Unpaid;
            }
            if (IsOperator != null && IsOperator(workerId))
            {
                return AssignResult.Busy; // drives a machine (STEP 072)
            }
            MinerActivity activity = _activities != null ? _activities.Get(workerId) : MinerActivity.Idle;
            if (activity != MinerActivity.Idle && activity != MinerActivity.Moving)
            {
                return AssignResult.Busy;
            }
            return AssignResult.Success;
        }

        /// <summary>
        /// Gives the miner the first free work spot of the vein. On success the vein lists the miner and
        /// <see cref="MinerJobChangedEvent"/> is published once; the miner then walks there (scene side).
        /// </summary>
        public AssignResult TryAssign(GameId workerId, GameId veinId)
        {
            AssignResult check = Check(workerId, veinId);
            if (check != AssignResult.Success)
            {
                return check;
            }
            VeinResult added = _veins.TryAddWorker(veinId, workerId); // the spot is reserved by the WorkerAdded event
            if (added != VeinResult.Success || !TryGetLiveJob(workerId, out Job job))
            {
                GameLog.Warning(LogCategory, "Could not assign " + workerId + " to " + veinId + ": " + added + ".");
                return added == VeinResult.Depleted ? AssignResult.VeinDepleted : AssignResult.VeinFull;
            }
            GameLog.Info(LogCategory, "Assigned " + workerId + " to " + veinId + " spot " + job.Spot + ".");
            return AssignResult.Success;
        }

        /// <summary>Takes the miner's vein job away (it wraps up and walks back on the scene side). False when it had none.</summary>
        public bool TryCancel(GameId workerId)
        {
            GameId vein = _veins.FindVeinOf(workerId);
            if (!vein.IsValid)
            {
                return false;
            }
            return _veins.TryRemoveWorker(vein, workerId) == VeinResult.Success; // the spot is freed by the WorkerRemoved event
        }

        /// <summary>Rebuilds every spot from the vein lists (new game, after loading): miners keep their join order.</summary>
        public void ResetToVeins()
        {
            _jobs.Clear();
            foreach (GameId veinId in _veins.VeinIds)
            {
                if (!_veins.TryGet(veinId, out OreVeinState vein))
                {
                    continue;
                }
                foreach (GameId workerId in vein.WorkerIds)
                {
                    int spot = FreeSpot(vein);
                    if (spot >= 0)
                    {
                        _jobs[workerId] = new Job(veinId, spot);
                    }
                }
            }
        }

        // The lowest spot number on the vein nobody stands on, or -1 when all are taken.
        private int FreeSpot(OreVeinState vein)
        {
            for (int spot = 0; spot < vein.MaxWorkers; spot++)
            {
                if (!WorkerAt(vein.Id, spot).IsValid)
                {
                    return spot;
                }
            }
            return -1;
        }

        private void OnVeinChanged(VeinChangedEvent e)
        {
            if (e.Change == VeinChange.WorkerAdded)
            {
                _jobs.Remove(e.WorkerId); // a fresh spot every time the vein takes the miner
                if (!_veins.TryGet(e.VeinId, out OreVeinState vein))
                {
                    return;
                }
                int spot = FreeSpot(vein);
                if (spot < 0)
                {
                    GameLog.Warning(LogCategory, "No free work spot on " + e.VeinId + " for " + e.WorkerId + ".");
                    return;
                }
                _jobs[e.WorkerId] = new Job(e.VeinId, spot);
                _events?.Publish(new MinerJobChangedEvent(e.WorkerId, e.VeinId, spot, true));
            }
            else if (e.Change == VeinChange.Depleted)
            {
                // Developer decision (STEP 065): a dry vein lets its miners go; they wrap up and walk back (scene side).
                ReleaseAll(e.VeinId);
            }
            else if (e.Change == VeinChange.WorkerRemoved)
            {
                if (_jobs.TryGetValue(e.WorkerId, out Job job) && job.Vein == e.VeinId)
                {
                    _jobs.Remove(e.WorkerId);
                    _events?.Publish(new MinerJobChangedEvent(e.WorkerId, job.Vein, job.Spot, false));
                }
            }
        }

        private void ReleaseAll(GameId veinId)
        {
            if (!_veins.TryGet(veinId, out OreVeinState vein))
            {
                return;
            }
            var leaving = new List<GameId>(vein.WorkerIds);
            foreach (GameId id in leaving)
            {
                if (TryCancel(id))
                {
                    GameLog.Info(LogCategory, "Miner " + id + " left " + veinId + ": the vein is depleted.");
                }
            }
        }

        // Developer decision: a miner left unpaid at payday loses its job (it walks back on the scene side).
        private void OnPayrollPaid(PayrollPaidEvent e)
        {
            _scratch.Clear();
            foreach (GameId id in _jobs.Keys)
            {
                if (_isUnpaid(id) && _veins.FindVeinOf(id).IsValid)
                {
                    _scratch.Add(id);
                }
            }
            foreach (GameId id in _scratch)
            {
                if (TryCancel(id))
                {
                    GameLog.Info(LogCategory, "Miner " + id + " lost its vein job: wages unpaid.");
                }
            }
        }

        private readonly struct Job
        {
            public Job(GameId vein, int spot)
            {
                Vein = vein;
                Spot = spot;
            }

            public GameId Vein { get; }

            public int Spot { get; }
        }
    }
}
