using System.Collections.Generic;
using GoldMineFrontier.AI;
using GoldMineFrontier.Core;
using GoldMineFrontier.Mining;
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
        private enum Goal { None, ToSpot, ToHome, Stranded }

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
                if (miner != null && miner.isActiveAndEnabled && miner.Mover.IsReady)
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

        private static bool IsNear(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).sqrMagnitude <= HomeRadius * HomeRadius;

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
