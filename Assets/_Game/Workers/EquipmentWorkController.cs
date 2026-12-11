using System.Collections.Generic;
using GoldMineFrontier.AI;
using GoldMineFrontier.Core;
using GoldMineFrontier.Mining;
using GoldMineFrontier.Vehicles;
using UnityEngine;

namespace GoldMineFrontier.Workers
{
    /// <summary>
    /// Drives the machines in the mine to match their jobs (STEP 071, developer decision: they drive along the walkable map at the
    /// card speed). Every frame each machine is compared with what it should do: with a vein job → drive (Moving) to the vein's
    /// excavator spot, then Working on arrival; without one → drive (Moving) back to a free parking spot, then Parked.
    /// The fleet keeps the position the machine is heading for (its spot once it gets there), so a parking spot is taken from the
    /// moment a machine heads for it and a save made on the way puts the machine at its destination (developer decision STEP 069:
    /// moving → parked; a machine loaded beside its vein starts digging again at once). A drive that fails gives up the job.
    /// States change only through <see cref="EquipmentFleet"/>, jobs only through <see cref="EquipmentJobs"/>.
    /// (장비를 작업에 맞게 움직임: 배정되면 광맥 굴착기 자리로 가서 작업, 배정이 없으면 빈 주차 칸으로 돌아가 주차)
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class EquipmentWorkController : MonoBehaviour
    {
        private const string LogCategory = "Vehicles";

        [Tooltip("The machines to drive (same object's EquipmentSpawner when empty).")]
        [SerializeField] private EquipmentSpawner _spawner;

        private readonly Dictionary<GameId, Goal> _goals = new Dictionary<GameId, Goal>();
        private readonly Dictionary<GameId, OreVeinView> _veinViews = new Dictionary<GameId, OreVeinView>();
        private readonly List<EquipmentView> _views = new List<EquipmentView>();

        // Stranded = could not drive back; stays parked where it is until it gets a job (no retry every frame).
        private enum Goal { None, ToVein, ToParking, Stranded }

        public EquipmentSpawner Spawner => _spawner;

        private void Awake()
        {
            if (_spawner == null)
            {
                _spawner = GetComponent<EquipmentSpawner>();
            }
        }

        private void Update()
        {
            Step();
        }

        /// <summary>Brings every machine one step closer to its job (called every frame; tests call it directly).</summary>
        public void Step()
        {
            WorkerSystem workers = WorkerSystem.Current;
            VehicleSystem vehicles = VehicleSystem.Current;
            if (_spawner == null || workers == null || workers.EquipmentJobs == null || vehicles == null || vehicles.Fleet == null)
            {
                return;
            }
            _views.Clear();
            _views.AddRange(_spawner.Views);
            foreach (EquipmentView view in _views)
            {
                if (view != null && view.isActiveAndEnabled && view.Mover.IsReady)
                {
                    StepMachine(view, vehicles, workers.EquipmentJobs);
                }
            }
        }

        /// <summary>World position of a vein's excavator spot, snapped to the walkable map. False when the vein or spot is missing.</summary>
        public bool TryGetVeinSpot(GameId veinId, out Vector3 position, out Vector3 veinCenter)
        {
            position = default;
            veinCenter = default;
            OreVeinView view = FindVeinView(veinId);
            if (view == null || view.EquipmentSpot == null)
            {
                return false;
            }
            veinCenter = view.transform.position;
            position = view.EquipmentSpot.position;
            NavMap map = NavMap.Current;
            if (map != null && map.TrySnap(position, out Vector3 walkable))
            {
                position = walkable;
            }
            return true;
        }

        private void StepMachine(EquipmentView view, VehicleSystem vehicles, EquipmentJobs jobs)
        {
            EquipmentFleet fleet = vehicles.Fleet;
            GameId id = view.EquipmentId;
            if (!fleet.TryGet(id, out EquipmentState machine))
            {
                return;
            }
            CharacterMover mover = view.Mover;
            _goals.TryGetValue(id, out Goal goal);
            GameId veinId = jobs.FindVeinOf(id);
            // STEP 072 (developer decision): a machine moves and works only with its operator aboard and Driving.
            EquipmentOperators operators = WorkerSystem.Current != null ? WorkerSystem.Current.Operators : null;
            bool driven = operators == null || operators.IsDriven(id);
            if (!driven && machine.WorkState == EquipmentWorkState.Moving)
            {
                Halt(view, fleet); // the operator got out or fell asleep on the way: it stops where it is
                return;
            }

            if (veinId.IsValid)
            {
                switch (machine.WorkState)
                {
                    case EquipmentWorkState.Parked:
                        if (driven && fleet.TryChangeState(id, EquipmentWorkState.Moving) == EquipmentResult.Success)
                        {
                            DriveToVein(view, veinId, fleet, jobs);
                        }
                        break;
                    case EquipmentWorkState.Moving:
                        if (goal != Goal.ToVein || mover.State == MoveState.Idle)
                        {
                            DriveToVein(view, veinId, fleet, jobs); // was driving back (turn around) or was stopped
                        }
                        else if (mover.State == MoveState.Arrived)
                        {
                            _goals.Remove(id);
                            if (TryGetVeinSpot(veinId, out Vector3 spot, out Vector3 center))
                            {
                                FaceAndRecord(view, fleet, spot, HeadingTo(spot, center));
                            }
                            fleet.TryChangeState(id, EquipmentWorkState.Working);
                        }
                        else if (mover.State == MoveState.Failed)
                        {
                            GiveUp(view, "cannot reach the vein (" + mover.Failure + ")", fleet, jobs);
                        }
                        break;
                }
                return;
            }

            // No job.
            switch (machine.WorkState)
            {
                case EquipmentWorkState.Parked:
                    if (operators != null && machine.OperatorId.IsValid)
                    {
                        EquipmentPurchase purchase = vehicles.Purchase;
                        bool atSpot = purchase == null || SpotAt(purchase, machine.X, machine.Z) >= 0;
                        if (atSpot || goal == Goal.Stranded)
                        {
                            operators.TryRelease(id); // back home (or cannot get there): the operator gets out and walks off
                        }
                        else if (driven && fleet.TryChangeState(id, EquipmentWorkState.Moving) == EquipmentResult.Success)
                        {
                            DriveToParking(view, machine, vehicles); // recalled while the operator rested or walked: drive home now
                        }
                    }
                    break;
                case EquipmentWorkState.Working:
                    if (driven && fleet.TryChangeState(id, EquipmentWorkState.Moving) == EquipmentResult.Success)
                    {
                        DriveToParking(view, machine, vehicles);
                    }
                    else if (!driven)
                    {
                        fleet.TryChangeState(id, EquipmentWorkState.Parked); // recalled with nobody at the wheel: it waits here
                    }
                    break;
                case EquipmentWorkState.Moving:
                    if (goal != Goal.ToParking || mover.State == MoveState.Idle)
                    {
                        DriveToParking(view, machine, vehicles);
                    }
                    else if (mover.State == MoveState.Arrived)
                    {
                        _goals.Remove(id);
                        FaceAndRecord(view, fleet, new Vector3(machine.X, view.transform.position.y, machine.Z), machine.Heading);
                        fleet.TryChangeState(id, EquipmentWorkState.Parked);
                    }
                    else if (mover.State == MoveState.Failed)
                    {
                        Strand(view, fleet, "cannot drive back (" + mover.Failure + ")");
                    }
                    break;
            }
        }

        private void DriveToVein(EquipmentView view, GameId veinId, EquipmentFleet fleet, EquipmentJobs jobs)
        {
            if (!TryGetVeinSpot(veinId, out Vector3 target, out _))
            {
                GiveUp(view, "has no excavator spot at " + veinId + " in the scene", fleet, jobs);
                return;
            }
            MoveFailure failure = view.Mover.MoveTo(target);
            if (failure != MoveFailure.None)
            {
                GiveUp(view, "cannot drive to the vein (" + failure + ")", fleet, jobs);
                return;
            }
            Record(fleet, view.EquipmentId, target, view.transform.eulerAngles.y);
            _goals[view.EquipmentId] = Goal.ToVein;
        }

        private void DriveToParking(EquipmentView view, EquipmentState machine, VehicleSystem vehicles)
        {
            EquipmentPurchase purchase = vehicles.Purchase;
            int spot = purchase != null ? SpotAt(purchase, machine.X, machine.Z) : -1; // already heading for a spot
            if (spot < 0 && purchase != null)
            {
                spot = purchase.FindFreeSpot();
            }
            if (spot < 0)
            {
                Strand(view, vehicles.Fleet, "has no free parking spot");
                return;
            }
            ParkingSpot parking = purchase.Spots[spot];
            Vector3 target = new Vector3(parking.X, view.transform.position.y, parking.Z);
            MoveFailure failure = view.Mover.MoveTo(target);
            if (failure != MoveFailure.None)
            {
                Strand(view, vehicles.Fleet, "cannot drive to parking spot " + spot + " (" + failure + ")");
                return;
            }
            vehicles.Fleet.TryMove(view.EquipmentId, parking.X, parking.Z, parking.Heading);
            _goals[view.EquipmentId] = Goal.ToParking;
        }

        // No driver: stop where it is and count as parked there (it drives on when its operator is back at the wheel).
        private void Halt(EquipmentView view, EquipmentFleet fleet)
        {
            view.Mover.Stop();
            _goals.Remove(view.EquipmentId);
            Record(fleet, view.EquipmentId, view.transform.position, view.transform.eulerAngles.y);
            fleet.TryChangeState(view.EquipmentId, EquipmentWorkState.Parked);
        }

        // The vein job cannot be done from here: drop it; the machine parks where it is.
        private void GiveUp(EquipmentView view, string reason, EquipmentFleet fleet, EquipmentJobs jobs)
        {
            GameId veinId = jobs.FindVeinOf(view.EquipmentId);
            if (veinId.IsValid)
            {
                jobs.TryRecall(veinId);
            }
            Strand(view, fleet, reason + "; the job was cancelled");
        }

        private void Strand(EquipmentView view, EquipmentFleet fleet, string reason)
        {
            view.Mover.Stop();
            _goals[view.EquipmentId] = Goal.Stranded;
            Record(fleet, view.EquipmentId, view.transform.position, view.transform.eulerAngles.y);
            if (fleet.TryGet(view.EquipmentId, out EquipmentState machine) && machine.WorkState != EquipmentWorkState.Parked)
            {
                fleet.TryChangeState(view.EquipmentId, EquipmentWorkState.Parked);
            }
            GameLog.Warning(LogCategory, view.name + " " + reason + "; parked where it is.", view);
        }

        private static void FaceAndRecord(EquipmentView view, EquipmentFleet fleet, Vector3 position, float heading)
        {
            view.transform.rotation = Quaternion.Euler(0f, heading, 0f);
            Record(fleet, view.EquipmentId, position, heading);
        }

        private static void Record(EquipmentFleet fleet, GameId id, Vector3 position, float heading)
        {
            fleet.TryMove(id, position.x, position.z, Normalize(heading));
        }

        /// <summary>Compass heading (degrees, 0 = +z, clockwise) from one point toward another on the ground.</summary>
        public static float HeadingTo(Vector3 from, Vector3 to)
        {
            float dx = to.x - from.x;
            float dz = to.z - from.z;
            if (dx * dx + dz * dz < 0.0001f)
            {
                return 0f;
            }
            return Normalize(Mathf.Atan2(dx, dz) * Mathf.Rad2Deg);
        }

        private static float Normalize(float degrees)
        {
            float h = degrees % 360f;
            if (h < 0f)
            {
                h += 360f;
            }
            return h >= 360f ? 0f : h;
        }

        // The parking spot at this position, or -1.
        private static int SpotAt(EquipmentPurchase purchase, float x, float z)
        {
            for (int i = 0; i < purchase.Spots.Count; i++)
            {
                ParkingSpot spot = purchase.Spots[i];
                if (spot != null && Mathf.Abs(spot.X - x) <= EquipmentPurchase.SpotRadius && Mathf.Abs(spot.Z - z) <= EquipmentPurchase.SpotRadius)
                {
                    return i;
                }
            }
            return -1;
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
