using System.Collections.Generic;
using GoldMineFrontier.AI;
using GoldMineFrontier.Core;
using GoldMineFrontier.Mining;
using GoldMineFrontier.Vehicles;
using UnityEngine;

namespace GoldMineFrontier.Workers
{
    /// <summary>
    /// Moves the miners in the mine to match their jobs (STEP 064). Every frame each miner is compared with what it should do:
    /// with a vein job → walk (Moving) to its reserved work spot, then Mining on arrival; without a job → finish any work
    /// (Finishing, a few game minutes), then walk back to its place next to the ore storage and be Idle there (developer decision).
    /// Because it only compares, it also recovers after loading, a scene reload or a forced stop. A walk that fails gives up
    /// the job (so the miner never waits forever). Activities change only through <see cref="MinerActivities"/>, jobs only through
    /// <see cref="MinerJobs"/>.
    /// (광부를 작업에 맞게 움직임: 배정되면 작업 위치로 걸어가 채굴, 배정이 없으면 마무리 후 대기 장소로 복귀)
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MinerWorkController : MonoBehaviour
    {
        private const string LogCategory = "Workers";

        /// <summary>A miner this close to its home place counts as home (meters).</summary>
        public const float HomeRadius = 0.6f;

        [Tooltip("The miners to move (same object's MinerSpawner when empty).")]
        [SerializeField] private MinerSpawner _spawner;

        private readonly Dictionary<GameId, Goal> _goals = new Dictionary<GameId, Goal>();
        private readonly Dictionary<GameId, OreVeinView> _veinViews = new Dictionary<GameId, OreVeinView>();
        private readonly List<MinerView> _miners = new List<MinerView>();

        // Stranded = could not walk home; waits where it is until it gets a job (no retry every frame).
        private enum Goal { None, ToSpot, ToHome, Stranded, ToMachine }

        /// <summary>Meters beside a machine where its operator gets in and out (STEP 072).</summary>
        public const float DoorOffset = 2.3f; // STEP 073: beside the machine body at its standard size (excavator 3.0 m wide)

        private EquipmentSpawner _machines;

        public MinerSpawner Spawner => _spawner;

        private void Awake()
        {
            if (_spawner == null)
            {
                _spawner = GetComponent<MinerSpawner>();
            }
        }

        private void Update()
        {
            Step();
        }

        /// <summary>Brings every miner one step closer to its job (called every frame; tests call it directly).</summary>
        public void Step()
        {
            WorkerSystem workers = WorkerSystem.Current;
            if (_spawner == null || workers == null || workers.Activities == null || workers.Jobs == null)
            {
                return;
            }
            _miners.Clear();
            _miners.AddRange(_spawner.Miners);
            foreach (MinerView miner in _miners)
            {
                if (miner != null && miner.isActiveAndEnabled && (miner.IsRiding || miner.Mover.IsReady))
                {
                    StepMiner(miner, workers.Activities, workers.Jobs);
                }
            }
        }

        /// <summary>World position of a vein's work spot, snapped to the walkable map. False when the vein is not in the scene.</summary>
        public bool TryGetSpotPosition(GameId veinId, int spot, out Vector3 position)
        {
            position = default;
            OreVeinView view = FindVeinView(veinId);
            if (view == null || spot < 0 || spot >= view.WorkSpots.Count || view.WorkSpots[spot] == null)
            {
                return false;
            }
            position = view.WorkSpots[spot].position;
            NavMap map = NavMap.Current;
            if (map != null && map.TrySnap(position, out Vector3 walkable))
            {
                position = walkable;
            }
            return true;
        }

        private void StepMiner(MinerView miner, MinerActivities activities, MinerJobs jobs)
        {
            GameId id = miner.WorkerId;
            CharacterMover mover = miner.Mover;
            MinerActivity activity = activities.Get(id);
            _goals.TryGetValue(id, out Goal goal);

            // STEP 072: operators walk to their machine, ride inside it, and get out beside it when they lose the seat.
            EquipmentOperators operators = WorkerSystem.Current != null ? WorkerSystem.Current.Operators : null;
            GameId machine = operators != null ? operators.FindMachineOf(id) : GameId.None;
            if (miner.IsRiding)
            {
                if (machine.IsValid && operators.IsAboard(id) && TryGetMachine(machine, out EquipmentView seat))
                {
                    miner.transform.position = seat.transform.position; // rides along
                    return;
                }
                GetOut(miner, machine);
                activity = activities.Get(id);
                if (!miner.Mover.IsReady)
                {
                    return;
                }
            }
            if (machine.IsValid)
            {
                StepOperator(miner, machine, activity, goal, activities, operators);
                return;
            }

            if (jobs.TryGetJob(id, out GameId veinId, out int spot))
            {
                switch (activity)
                {
                    case MinerActivity.Idle:
                        if (activities.TryChange(id, MinerActivity.Moving) == MinerActivityResult.Success)
                        {
                            WalkToSpot(miner, veinId, spot, activities, jobs);
                        }
                        break;
                    case MinerActivity.Moving:
                        if (goal != Goal.ToSpot || mover.State == MoveState.Idle)
                        {
                            WalkToSpot(miner, veinId, spot, activities, jobs); // was walking home (turn around) or was stopped
                        }
                        else if (mover.State == MoveState.Arrived)
                        {
                            _goals.Remove(id);
                            MinerActivityResult result = activities.TryChange(id, MinerActivity.Mining);
                            if (result != MinerActivityResult.Success)
                            {
                                jobs.TryCancel(id); // unpaid on arrival: no work for it
                            }
                        }
                        else if (mover.State == MoveState.Failed)
                        {
                            GiveUp(miner, "cannot reach its work spot (" + mover.Failure + ")", activities, jobs);
                        }
                        break;
                    case MinerActivity.Mining:
                        FaceVein(miner, veinId); // STEP 117: digs into the vein, not the way it walked in (only the look)
                        break;
                }
                return;
            }

            // No job.
            switch (activity)
            {
                case MinerActivity.Mining:
                case MinerActivity.Driving:
                    _goals.Remove(id);
                    activities.TryChange(id, MinerActivity.Finishing); // developer decision: wrap up, then walk back
                    break;
                case MinerActivity.Resting:
                    // STEP 066: it was resting at a work spot whose job is gone (cancelled, vein dry, unpaid) — stop resting, walk back.
                    _goals.Remove(id);
                    activities.TryChange(id, MinerActivity.Idle);
                    break;
                case MinerActivity.Idle:
                    if (goal != Goal.Stranded && _spawner.TryGetHome(id, out Vector3 home) && !IsNear(miner.transform.position, home)
                        && activities.TryChange(id, MinerActivity.Moving) == MinerActivityResult.Success)
                    {
                        WalkHome(miner, home, activities);
                    }
                    break;
                case MinerActivity.Moving:
                    if (goal != Goal.ToHome || mover.State == MoveState.Idle)
                    {
                        if (_spawner.TryGetHome(id, out Vector3 back))
                        {
                            WalkHome(miner, back, activities);
                        }
                    }
                    else if (mover.State == MoveState.Arrived)
                    {
                        _goals.Remove(id);
                        activities.TryChange(id, MinerActivity.Idle);
                    }
                    else if (mover.State == MoveState.Failed)
                    {
                        _goals[id] = Goal.Stranded;
                        activities.Stop(id); // stays where it is, Idle
                        GameLog.Warning(LogCategory, miner.name + " cannot walk back (" + mover.Failure + "); waiting here.", miner);
                    }
                    break;
            }
        }

        private void WalkToSpot(MinerView miner, GameId veinId, int spot, MinerActivities activities, MinerJobs jobs)
        {
            if (!TryGetSpotPosition(veinId, spot, out Vector3 target))
            {
                GiveUp(miner, "has no work spot " + spot + " at " + veinId + " in the scene", activities, jobs);
                return;
            }
            MoveFailure failure = miner.Mover.MoveTo(target);
            if (failure != MoveFailure.None)
            {
                GiveUp(miner, "cannot walk to its work spot (" + failure + ")", activities, jobs);
                return;
            }
            _goals[miner.WorkerId] = Goal.ToSpot;
        }

        private void WalkHome(MinerView miner, Vector3 home, MinerActivities activities)
        {
            MoveFailure failure = miner.Mover.MoveTo(home);
            if (failure != MoveFailure.None)
            {
                _goals[miner.WorkerId] = Goal.Stranded;
                activities.Stop(miner.WorkerId);
                GameLog.Warning(LogCategory, miner.name + " cannot walk back (" + failure + "); waiting here.", miner);
                return;
            }
            _goals[miner.WorkerId] = Goal.ToHome;
        }

        // The job cannot be done from here: drop it so the miner is free again.
        private void GiveUp(MinerView miner, string reason, MinerActivities activities, MinerJobs jobs)
        {
            _goals.Remove(miner.WorkerId);
            miner.Mover.Stop();
            activities.Stop(miner.WorkerId);
            jobs.TryCancel(miner.WorkerId);
            GameLog.Warning(LogCategory, miner.name + " " + reason + "; the job was cancelled.", miner);
        }

        // ---------- STEP 072: operators ----------

        private readonly Dictionary<GameId, GameId> _seats = new Dictionary<GameId, GameId>();

        private void StepOperator(MinerView miner, GameId machine, MinerActivity activity, Goal goal, MinerActivities activities,
            EquipmentOperators operators)
        {
            GameId id = miner.WorkerId;
            CharacterMover mover = miner.Mover;
            switch (activity)
            {
                case MinerActivity.Idle:
                    if (activities.TryChange(id, MinerActivity.Moving) == MinerActivityResult.Success)
                    {
                        WalkToMachine(miner, machine, operators);
                    }
                    break;
                case MinerActivity.Moving:
                    if (goal != Goal.ToMachine || mover.State == MoveState.Idle || MachineMovedAway(miner, machine))
                    {
                        WalkToMachine(miner, machine, operators);
                    }
                    else if (mover.State == MoveState.Arrived)
                    {
                        _goals.Remove(id);
                        if (activities.TryChange(id, MinerActivity.Driving) == MinerActivityResult.Success)
                        {
                            GetIn(miner, machine);
                        }
                        else
                        {
                            operators.TryRelease(machine); // unpaid on arrival: no seat for it
                        }
                    }
                    else if (mover.State == MoveState.Failed)
                    {
                        _goals.Remove(id);
                        mover.Stop();
                        activities.Stop(id);
                        operators.TryRelease(machine);
                        GameLog.Warning(LogCategory, miner.name + " cannot reach its machine (" + mover.Failure + "); it was taken off the seat.", miner);
                    }
                    break;
                case MinerActivity.Driving:
                case MinerActivity.Resting:
                    GetIn(miner, machine); // loaded aboard (or got in before this controller saw it)
                    break;
            }
        }

        private void WalkToMachine(MinerView miner, GameId machine, EquipmentOperators operators)
        {
            if (!TryGetMachine(machine, out EquipmentView seat))
            {
                return; // the machine is not in the scene yet; try again next frame
            }
            MoveFailure failure = miner.Mover.MoveTo(DoorPosition(seat));
            if (failure != MoveFailure.None)
            {
                _goals.Remove(miner.WorkerId);
                miner.Mover.Stop();
                WorkerSystem.Current?.Activities?.Stop(miner.WorkerId);
                operators.TryRelease(machine);
                GameLog.Warning(LogCategory, miner.name + " cannot walk to its machine (" + failure + "); it was taken off the seat.", miner);
                return;
            }
            _goals[miner.WorkerId] = Goal.ToMachine;
        }

        private bool MachineMovedAway(MinerView miner, GameId machine)
        {
            return TryGetMachine(machine, out EquipmentView seat) && Flat(miner.Mover.Destination, DoorPosition(seat)) > 1f;
        }

        private void GetIn(MinerView miner, GameId machine)
        {
            if (miner.IsRiding || !TryGetMachine(machine, out EquipmentView seat))
            {
                return;
            }
            miner.SetRiding(true, seat.transform.position);
            _seats[miner.WorkerId] = machine;
            _goals.Remove(miner.WorkerId);
        }

        private void GetOut(MinerView miner, GameId machine)
        {
            GameId last = machine.IsValid ? machine : (_seats.TryGetValue(miner.WorkerId, out GameId seatId) ? seatId : GameId.None);
            Vector3 door = TryGetMachine(last, out EquipmentView seat) ? DoorPosition(seat) : miner.transform.position;
            miner.SetRiding(false, door);
            _seats.Remove(miner.WorkerId);
            _goals.Remove(miner.WorkerId);
        }

        private bool TryGetMachine(GameId machine, out EquipmentView view)
        {
            view = null;
            if (!machine.IsValid)
            {
                return false;
            }
            if (_machines == null)
            {
                _machines = FindAnyObjectByType<EquipmentSpawner>();
            }
            return _machines != null && _machines.TryGetView(machine, out view);
        }

        /// <summary>Where an operator gets in and out: beside the machine (its right side), snapped to the walkable map.</summary>
        public static Vector3 DoorPosition(EquipmentView machine)
        {
            Vector3 door = machine.transform.position + machine.transform.right * DoorOffset;
            NavMap map = NavMap.Current;
            return map != null && map.TrySnap(door, out Vector3 walkable) ? walkable : door;
        }

        private static float Flat(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;

        private static bool IsNear(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).sqrMagnitude <= HomeRadius * HomeRadius;

        /// <summary>Turns a miner at its work spot towards the middle of its vein (STEP 117: the digging faces the rock).</summary>
        public void FaceVein(MinerView miner, GameId veinId)
        {
            OreVeinView vein = FindVeinView(veinId);
            if (miner == null || vein == null)
            {
                return;
            }
            Vector3 towards = vein.transform.position - miner.transform.position;
            towards.y = 0f;
            if (towards.sqrMagnitude > 0.01f)
            {
                miner.transform.rotation = Quaternion.LookRotation(towards);
            }
        }

        private OreVeinView FindVeinView(GameId veinId)
        {
            if (_veinViews.TryGetValue(veinId, out OreVeinView cached) && cached != null && cached.VeinId == veinId)
            {
                return cached;
            }
            OreVeins veins = MiningSystem.Current != null ? MiningSystem.Current.Veins : null;
            foreach (OreVeinView view in FindObjectsByType<OreVeinView>(FindObjectsSortMode.None))
            {
                // Match by site key so a view still holding an id from before a new game or a load is found too.
                bool sameSite = veins != null && veins.FindBySite(view.SiteKey) == veinId;
                if (view.VeinId == veinId || sameSite)
                {
                    if (view.VeinId != veinId)
                    {
                        view.Link();
                    }
                    _veinViews[veinId] = view;
                    return view;
                }
            }
            return null;
        }
    }
}
