using System.Collections.Generic;
using GoldMineFrontier.AI;
using GoldMineFrontier.Core;
using GoldMineFrontier.Data;
using GoldMineFrontier.Mining;
using GoldMineFrontier.Vehicles;
using UnityEngine;
using UnityEngine.AI;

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
    /// STEP 074 (developer decisions): a truck on a test drive (<see cref="TruckDrives"/>) follows the scene's fixed route —
    /// path finding to each point in turn, back to its point when more than 6 m off the leg, two retries at a point that cannot be
    /// reached, then the drive gives up — and parks again at the end, where its operator gets out.
    /// STEP 077: a route point with a work spot (<see cref="TruckDrives.SpotGate"/>) is entered only with a reservation — otherwise the
    /// truck waits at its place in line and moves up — and the truck stays there for the gate's minutes before it frees the spot.
    /// STEP 078: at the spot it works one game minute at a time through the gate (loading until full or the ore storage is empty).
    /// STEP 079: unloading until empty; while the crusher hopper is full it waits at the spot (Blocked) and tries again every minute.
    /// STEP 080: <see cref="TruckHauling"/> steps first (auto haul trips are route drives); a truck on auto haul keeps its operator at home.
    /// STEP 081 (developer decisions): after the machines move, a truck with a machine close ahead stops until it has gone (head-on:
    /// the smaller id goes); a truck that should drive but has not moved for 20 s finds its way again and squeezes past, and after
    /// 20 s more gives up the drive (its spot is freed, the haul request waits again) and drives home (<see cref="TruckTraffic"/>).
    /// (장비를 작업에 맞게 움직임: 배정되면 광맥 굴착기 자리로 가서 작업, 배정이 없으면 빈 주차 칸으로 돌아가 주차)
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class EquipmentWorkController : MonoBehaviour
    {
        private const string LogCategory = "Vehicles";

        [Tooltip("The machines to drive (same object's EquipmentSpawner when empty).")]
        [SerializeField] private EquipmentSpawner _spawner;

        [Tooltip("The fixed truck route for test drives (STEP 074; the scene's TruckRoute when empty).")]
        [SerializeField] private TruckRoute _testRoute;

        private readonly Dictionary<GameId, Goal> _goals = new Dictionary<GameId, Goal>();
        private readonly Dictionary<GameId, OreVeinView> _veinViews = new Dictionary<GameId, OreVeinView>();
        private readonly List<EquipmentView> _views = new List<EquipmentView>();
        private readonly Dictionary<GameId, Vector3> _legStarts = new Dictionary<GameId, Vector3>();
        private readonly Dictionary<GameId, float> _repathAt = new Dictionary<GameId, float>();
        private readonly Dictionary<GameId, int> _waitPlaces = new Dictionary<GameId, int>();    // STEP 077: waiting in line (place)
        private readonly Dictionary<GameId, long> _nextWorkMinute = new Dictionary<GameId, long>(); // STEP 077–078: at a spot, next game minute of work
        private readonly HashSet<GameId> _refuelTrips = new HashSet<GameId>();                     // STEP 089: excavators driving home to refuel
        private readonly Dictionary<GameId, long> _noRefuelTripUntil = new Dictionary<GameId, long>(); // STEP 089: after a failed trip (game minute)

        /// <summary>STEP 089 (developer decision): an excavator at work drives home to refuel at or below this much fuel, %.</summary>
        public const int RefuelBelowPercent = 20;
        private const int RefuelRetryMinutes = 60;

        // Stranded = could not drive back; stays parked where it is until it gets a job (no retry every frame).
        private enum Goal { None, ToVein, ToParking, Stranded, OnRoute }

        // Developer decision (STEP 074): back to the point when off the leg, at most once per this many seconds.
        private const float RepathSeconds = 2f;
        private const int MaxWorkMinutesPerFrame = 60; // STEP 078: catches up after a slow frame, but never loops for long

        public EquipmentSpawner Spawner => _spawner;

        /// <summary>The test route (STEP 074), or null when the scene has none.</summary>
        public TruckRoute TestRoute => _testRoute != null ? _testRoute : (_testRoute = FindAnyObjectByType<TruckRoute>());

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
            if (workers.TruckDrives != null && workers.TruckDrives.RoutePointCount == null)
            {
                workers.TruckDrives.RoutePointCount = () => TestRoute != null ? TestRoute.Count : 0;
            }
            workers.TruckHauling?.Step(); // STEP 080: auto haul takes jobs and starts trips before the machines move
            _views.Clear();
            _views.AddRange(_spawner.Views);
            foreach (EquipmentView view in _views)
            {
                if (view != null && view.isActiveAndEnabled && view.Mover.IsReady)
                {
                    StepMachine(view, vehicles, workers.EquipmentJobs);
                }
                if (view != null && view.Motion != null)
                {
                    // STEP 118: the truck model tips its bed while the haul says it is unloading (the model only shows it)
                    view.Motion.Tipping = workers.TruckHauling != null && workers.TruckHauling.StateOf(view.EquipmentId) == HaulState.Unloading;
                }
            }
            StepTraffic(vehicles.Fleet, workers); // STEP 081: gaps between trucks and long jams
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
            TruckDrives drives = WorkerSystem.Current != null ? WorkerSystem.Current.TruckDrives : null;
            if (machine.WorkState == EquipmentWorkState.OutOfFuel || machine.WorkState == EquipmentWorkState.Broken)
            {
                StopForService(view, machine, fleet, operators, drives); // STEP 075: it stops where it is until refuelled / repaired
                return;
            }
            if (!driven && machine.WorkState == EquipmentWorkState.Moving)
            {
                if (drives != null && drives.IsDriving(id))
                {
                    _waitPlaces.Remove(id);
                    drives.LeaveSpots(id); // STEP 077: nobody at the wheel gives up its spot and its place in line
                }
                Halt(view, fleet); // the operator got out or fell asleep on the way: it stops where it is
                return;
            }

            if ((drives == null || !drives.IsDriving(id)) && (_waitPlaces.Remove(id) | _nextWorkMinute.Remove(id)))
            {
                _goals.Remove(id); // STEP 077: the drive was stopped while waiting or standing at a spot
            }
            if (drives != null && drives.TryGetProgress(id, out RouteProgress route))
            {
                StepRoute(view, machine, route, driven, goal, fleet, drives);
                return;
            }

            if (veinId.IsValid)
            {
                if (StepRefuelTrip(view, machine, vehicles, driven, goal))
                {
                    return;
                }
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
            _refuelTrips.Remove(id); // recalled on the way home to refuel: it simply parks
            switch (machine.WorkState)
            {
                case EquipmentWorkState.Parked:
                    if (operators != null && machine.OperatorId.IsValid)
                    {
                        EquipmentPurchase purchase = vehicles.Purchase;
                        bool atSpot = purchase == null || SpotAt(purchase, machine.X, machine.Z) >= 0;
                        bool excavator = machine.Model != null && machine.Model.Category == EquipmentCategory.Excavator;
                        if ((atSpot && excavator) || goal == Goal.Stranded) // a truck keeps its operator at home (it may test drive)
                        {
                            operators.TryRelease(id); // back home (or cannot get there): the operator gets out and walks off
                        }
                        else if (atSpot && IsAutoHaul(id))
                        {
                            // STEP 080: on auto haul it waits at home with its operator aboard for the next request.
                        }
                        else if (atSpot)
                        {
                            // STEP 089: a truck already at home keeps its operator aboard (Auto haul may be switched on after the
                            // operator was picked); driving "home" here would end at once and send the operator off.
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
                        if (operators != null && machine.OperatorId.IsValid && !IsAutoHaul(id))
                        {
                            operators.TryRelease(id); // home again: the operator gets out (STEP 074; STEP 080: not on auto haul)
                        }
                    }
                    else if (mover.State == MoveState.Failed)
                    {
                        if (mover.Failure == MoveFailure.Stuck && IsTruck(machine))
                        {
                            DriveToParking(view, machine, vehicles); // STEP 081: pushed about — again; a long jam is the jam watch's job
                        }
                        else
                        {
                            Strand(view, fleet, "cannot drive back (" + mover.Failure + ")");
                        }
                    }
                    break;
            }
        }

        // ---------- STEP 074: test drives along the fixed route ----------

        private void StepRoute(EquipmentView view, EquipmentState machine, RouteProgress route, bool driven, Goal goal, EquipmentFleet fleet, TruckDrives drives)
        {
            GameId id = view.EquipmentId;
            TruckRoute path = TestRoute;
            if (path == null || path.Count != route.PointCount)
            {
                drives.Fail(id, "the test route is missing or changed");
                return;
            }
            CharacterMover mover = view.Mover;
            if (_nextWorkMinute.TryGetValue(id, out long nextMinute))
            {
                // STEP 077–078: standing at a work spot, one game minute of work at a time (loading at the loading spot); when the
                // work there is finished it frees the spot and drives on. Nothing happens without the operator at the wheel.
                long now = CurrentMinute();
                if (!driven)
                {
                    _nextWorkMinute[id] = System.Math.Max(nextMinute, now + 1);
                    return;
                }
                IRouteSpotGate gate = drives.SpotGate;
                bool finished = gate == null;
                int steps = 0;
                while (!finished && now >= nextMinute && steps < MaxWorkMinutesPerFrame)
                {
                    SpotWork work = gate.WorkMinute(id, route.Index);
                    finished = work == SpotWork.Finished;
                    drives.SetBlocked(id, work == SpotWork.Blocked); // STEP 079: hopper full — it waits here and tries again each minute
                    nextMinute++;
                    steps++;
                }
                if (!finished)
                {
                    _nextWorkMinute[id] = nextMinute;
                    return;
                }
                _nextWorkMinute.Remove(id);
                drives.LeaveSpots(id);
                _legStarts[id] = path.PointAt(route.Index);
                route.Advance();
                if (route.IsFinished)
                {
                    EndRoute(id);
                    drives.Complete(id);
                }
                else if (driven && fleet.TryChangeState(id, EquipmentWorkState.Moving) == EquipmentResult.Success)
                {
                    DriveToPoint(view, path, route, fleet, drives);
                }
                return;
            }
            switch (machine.WorkState)
            {
                case EquipmentWorkState.Parked:
                case EquipmentWorkState.Working:
                    if (driven && fleet.TryChangeState(id, EquipmentWorkState.Moving) == EquipmentResult.Success)
                    {
                        _legStarts[id] = view.transform.position;
                        DriveToPoint(view, path, route, fleet, drives);
                    }
                    break;
                case EquipmentWorkState.Moving:
                    if (goal != Goal.OnRoute || mover.State == MoveState.Idle)
                    {
                        if (!_legStarts.ContainsKey(id))
                        {
                            _legStarts[id] = view.transform.position;
                        }
                        DriveToPoint(view, path, route, fleet, drives); // was driving elsewhere or was stopped
                    }
                    else if (_waitPlaces.ContainsKey(id))
                    {
                        StepWaiting(view, path, route, fleet, drives); // STEP 077: in line for a work spot
                    }
                    else if (mover.State == MoveState.Arrived && drives.SpotGate != null && drives.SpotGate.SpotName(route.Index) != null)
                    {
                        // STEP 077–079: at its reserved work spot — it works there a minute at a time (loading or unloading).
                        _nextWorkMinute[id] = CurrentMinute() + 1;
                        drives.SetAtSpot(id, drives.SpotGate.SpotName(route.Index), drives.SpotGate.IsLoadingSpot(route.Index),
                            drives.SpotGate.IsUnloadingSpot(route.Index));
                        Record(fleet, id, view.transform.position, view.transform.eulerAngles.y);
                        fleet.TryChangeState(id, EquipmentWorkState.Working);
                    }
                    else if (mover.State == MoveState.Arrived)
                    {
                        _legStarts[id] = path.PointAt(route.Index);
                        route.Advance();
                        if (route.IsFinished)
                        {
                            EndRoute(id);
                            drives.Complete(id); // drives back to a parking spot (no job any more)
                        }
                        else
                        {
                            DriveToPoint(view, path, route, fleet, drives);
                        }
                    }
                    else if (mover.State == MoveState.Failed)
                    {
                        if (mover.Failure == MoveFailure.Stuck && IsTruck(machine))
                        {
                            DriveToPoint(view, path, route, fleet, drives); // STEP 081: pushed about — again; a long jam is the jam watch's job
                        }
                        else if (route.TryRetry())
                        {
                            GameLog.Info(LogCategory, view.name + " retries route point " + (route.Index + 1) + " (" + mover.Failure + ").", view);
                            DriveToPoint(view, path, route, fleet, drives);
                        }
                        else
                        {
                            EndRoute(id);
                            drives.Fail(id, "cannot reach route point " + (route.Index + 1) + " (" + mover.Failure + ")");
                        }
                    }
                    else if (_legStarts.TryGetValue(id, out Vector3 legStart)
                        && RouteMath.IsOffRoute(legStart, path.PointAt(route.Index), view.transform.position)
                        && (!_repathAt.TryGetValue(id, out float next) || Time.time >= next))
                    {
                        _repathAt[id] = Time.time + RepathSeconds;
                        DriveToPoint(view, path, route, fleet, drives); // pushed off the route: head for the point again
                    }
                    break;
            }
        }

        private void DriveToPoint(EquipmentView view, TruckRoute path, RouteProgress route, EquipmentFleet fleet, TruckDrives drives)
        {
            GameId id = view.EquipmentId;
            IRouteSpotGate gate = drives.SpotGate;
            if (gate != null)
            {
                // STEP 077: a work spot is entered only with a reservation; otherwise the truck lines up nearby.
                SpotAccess access = gate.TryEnter(id, route.Index, out Vector3 waitAt, out int place);
                if (access == SpotAccess.Waiting)
                {
                    _waitPlaces[id] = place;
                    drives.SetWaiting(id, gate.SpotName(route.Index), place);
                    MoveToWait(view, waitAt, fleet);
                    return;
                }
                _waitPlaces.Remove(id);
                drives.ClearSpotStatus(id);
            }
            Vector3 target = path.PointAt(route.Index);
            NavMap map = NavMap.Current;
            if (map != null && map.TrySnap(target, out Vector3 walkable))
            {
                target = walkable;
            }
            MoveFailure failure = view.Mover.MoveTo(target);
            if (failure != MoveFailure.None)
            {
                if (route.TryRetry())
                {
                    return; // tried again next frame (Idle)
                }
                EndRoute(id);
                drives.Fail(id, "cannot drive to route point " + (route.Index + 1) + " (" + failure + ")");
                return;
            }
            Record(fleet, id, target, view.transform.eulerAngles.y);
            _goals[id] = Goal.OnRoute;
        }

        private void EndRoute(GameId id)
        {
            _goals.Remove(id);
            _legStarts.Remove(id);
            _repathAt.Remove(id);
            _waitPlaces.Remove(id);
            _nextWorkMinute.Remove(id);
        }

        // STEP 077: waiting in line — asks again every frame; moves up when its place changes, drives in when it gets the spot.
        private void StepWaiting(EquipmentView view, TruckRoute path, RouteProgress route, EquipmentFleet fleet, TruckDrives drives)
        {
            GameId id = view.EquipmentId;
            IRouteSpotGate gate = drives.SpotGate;
            Vector3 waitAt = default;
            int place = 0;
            SpotAccess access = gate != null ? gate.TryEnter(id, route.Index, out waitAt, out place) : SpotAccess.NoSpot;
            if (access != SpotAccess.Waiting)
            {
                _waitPlaces.Remove(id);
                DriveToPoint(view, path, route, fleet, drives);
                return;
            }
            if (place != _waitPlaces[id])
            {
                _waitPlaces[id] = place;
                drives.SetWaiting(id, gate.SpotName(route.Index), place);
                MoveToWait(view, waitAt, fleet);
            }
        }

        private void MoveToWait(EquipmentView view, Vector3 waitAt, EquipmentFleet fleet)
        {
            NavMap map = NavMap.Current;
            if (map != null && map.TrySnap(waitAt, out Vector3 walkable))
            {
                waitAt = walkable;
            }
            if (view.Mover.MoveTo(waitAt) != MoveFailure.None)
            {
                view.Mover.Stop(); // cannot reach the waiting place: wait where it is
                waitAt = view.transform.position;
            }
            Record(fleet, view.EquipmentId, waitAt, view.transform.eulerAngles.y);
            _goals[view.EquipmentId] = Goal.OnRoute;
        }

        // ---------- STEP 081: gaps between trucks and long jams ----------

        private readonly List<TrafficCar> _cars = new List<TrafficCar>();

        private struct TrafficCar
        {
            public EquipmentView View;
            public GameId Id;
            public bool Truck;
            public EquipmentWorkState WorkState;
            public bool Candidate; // a truck driving on its own way (not in line, not squeezing past)
            public Vector3 Position;
            public Vector3 Forward;
        }

        private void StepTraffic(EquipmentFleet fleet, WorkerSystem workers)
        {
            TruckTraffic traffic = workers.Traffic;
            if (traffic == null)
            {
                return;
            }
            float delta = Time.deltaTime; // game speed: quicker at 2x / 3x, nothing while paused
            _cars.Clear();
            foreach (EquipmentView view in _views)
            {
                if (view == null || !view.isActiveAndEnabled || !view.Mover.IsReady || !fleet.TryGet(view.EquipmentId, out EquipmentState machine))
                {
                    continue;
                }
                GameId id = view.EquipmentId;
                bool truck = IsTruck(machine);
                if (truck)
                {
                    traffic.Tick(id, delta);
                }
                bool candidate = truck && machine.WorkState == EquipmentWorkState.Moving && view.Mover.State == MoveState.Moving
                    && !_waitPlaces.ContainsKey(id) && !traffic.IsSqueezing(id);
                _cars.Add(new TrafficCar
                {
                    View = view,
                    Id = id,
                    Truck = truck,
                    WorkState = machine.WorkState,
                    Candidate = candidate,
                    Position = view.transform.position,
                    Forward = candidate ? WayAhead(view) : Vector3.zero,
                });
            }

            // A truck stops while another machine (not parked) is close ahead; head-on, the smaller id goes.
            for (int i = 0; i < _cars.Count; i++)
            {
                TrafficCar car = _cars[i];
                GameId blocker = GameId.None;
                for (int j = 0; car.Candidate && j < _cars.Count && !blocker.IsValid; j++)
                {
                    TrafficCar other = _cars[j];
                    if (j == i || other.WorkState == EquipmentWorkState.Parked
                        || !TrafficRules.IsAhead(car.Position.x, car.Position.z, car.Forward.x, car.Forward.z, other.Position.x, other.Position.z))
                    {
                        continue;
                    }
                    bool headOn = other.Candidate
                        && TrafficRules.IsAhead(other.Position.x, other.Position.z, other.Forward.x, other.Forward.z, car.Position.x, car.Position.z);
                    if (TrafficRules.MustWait(car.Id.Value, other.Id.Value, headOn))
                    {
                        blocker = other.Id;
                    }
                }
                bool held = blocker.IsValid;
                if (traffic.SetHeld(car.Id, held) && held)
                {
                    GameLog.Info(LogCategory, car.Id + " waits for " + blocker + " ahead.", car.View);
                }
                car.View.Mover.SetHeld(held);
            }

            // Long jams: 20 s without moving → find the way again and squeeze past; 20 s more → give up the drive and drive home.
            EquipmentOperators operators = workers.Operators;
            TruckDrives drives = workers.TruckDrives;
            foreach (TrafficCar car in _cars)
            {
                if (!car.Truck)
                {
                    continue;
                }
                GameId id = car.Id;
                bool driving = drives != null && drives.IsDriving(id);
                if (traffic.IsRecovering(id) && (car.WorkState == EquipmentWorkState.Parked || driving))
                {
                    traffic.SetRecovering(id, false); // home again (or on a new drive)
                }
                bool driven = operators == null || operators.IsDriven(id);
                bool standingInLine = _waitPlaces.ContainsKey(id) && car.View.Mover.State == MoveState.Arrived;
                bool counting = car.WorkState == EquipmentWorkState.Moving && driven && !standingInLine && !_nextWorkMinute.ContainsKey(id);
                JamStep step = traffic.Jams.Tick(id, car.Position.x, car.Position.z, delta, counting);
                if (step == JamStep.Retry)
                {
                    GameLog.Warning(LogCategory, car.View.name + " has not moved for " + JamWatch.JamSeconds
                        + " s; it finds its way again and squeezes past.", car.View);
                    traffic.StartSqueeze(id);
                    traffic.SetHeld(id, false);
                    car.View.Mover.Stop(); // Idle: the next frame sends it on its way again
                }
                else if (step == JamStep.GiveUp)
                {
                    traffic.SetRecovering(id, true);
                    traffic.StartSqueeze(id);
                    traffic.SetHeld(id, false);
                    car.View.Mover.Stop();
                    if (driving)
                    {
                        EndRoute(id);
                        drives.Fail(id, "stuck for " + (2f * JamWatch.JamSeconds) + " s"); // frees its spot; the haul request waits again
                    }
                    else
                    {
                        _goals.Remove(id); // already driving home: it starts again
                    }
                    GameLog.Warning(LogCategory, car.View.name + " is still stuck; it gives up and drives home (recovering).", car.View);
                }
            }
        }

        // Ground direction the machine drives along now: toward its next path corner, or where it faces.
        private static Vector3 WayAhead(EquipmentView view)
        {
            NavMeshAgent agent = view.Mover.Agent;
            Vector3 way = agent != null && agent.isOnNavMesh && agent.hasPath ? agent.steeringTarget - view.transform.position : Vector3.zero;
            way.y = 0f;
            if (way.sqrMagnitude < 0.01f)
            {
                way = view.transform.forward;
                way.y = 0f;
            }
            return way;
        }

        private static bool IsTruck(EquipmentState machine) =>
            machine != null && machine.Model != null && machine.Model.Category == EquipmentCategory.DumpTruck;

        // STEP 080: the truck's Auto haul switch is on.
        private static bool IsAutoHaul(GameId id) =>
            WorkerSystem.Current != null && WorkerSystem.Current.TruckHauling != null && WorkerSystem.Current.TruckHauling.IsAuto(id);

        private static long CurrentMinute() =>
            GameTimeSystem.Current != null && GameTimeSystem.Current.Clock != null ? GameTimeSystem.Current.Clock.TotalMinutes : 0;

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

        /// <summary>True while the excavator is on its way home to refuel or filling up there (STEP 089).</summary>
        public bool IsOnRefuelTrip(GameId equipmentId) => _refuelTrips.Contains(equipmentId);

        // STEP 089 (developer decision): an excavator digging with its operator at the wheel and its tank at or below
        // RefuelBelowPercent drives home by itself, fills up at a parking spot from the fuel tank building (EquipmentService refuels a
        // machine parked at its spot every minute) and drives back to its vein when the tank is full or the building is empty. It keeps
        // its job and its operator. Without fuel in the building or a free parking spot it keeps digging (as before: it runs dry at the
        // vein). True when this step handled the machine.
        private bool StepRefuelTrip(EquipmentView view, EquipmentState machine, VehicleSystem vehicles, bool driven, Goal goal)
        {
            GameId id = view.EquipmentId;
            EquipmentFleet fleet = vehicles.Fleet;
            EquipmentService service = vehicles.Service;
            EquipmentPurchase purchase = vehicles.Purchase;
            if (!_refuelTrips.Contains(id))
            {
                if (service == null || purchase == null || !driven || machine.WorkState != EquipmentWorkState.Working
                    || machine.Model == null || machine.Model.Category != EquipmentCategory.Excavator || !IsLowOnFuel(fleet, id)
                    || service.FuelInStock() <= 0 || purchase.FindFreeSpot() < 0
                    || (_noRefuelTripUntil.TryGetValue(id, out long until) && CurrentMinute() < until))
                {
                    return false;
                }
                if (fleet.TryChangeState(id, EquipmentWorkState.Moving) != EquipmentResult.Success)
                {
                    return false;
                }
                _refuelTrips.Add(id);
                GameLog.Info(LogCategory, machine.Model.DisplayName + " (" + id + ") is low on fuel and drives home to refuel.");
                DriveToParking(view, machine, vehicles);
                if (_goals.TryGetValue(id, out Goal started) && started == Goal.Stranded)
                {
                    EndRefuelTrip(id, true); // could not set off: back to work, try again later
                    return false;
                }
                return true;
            }

            CharacterMover mover = view.Mover;
            switch (machine.WorkState)
            {
                case EquipmentWorkState.Moving:
                    if (goal == Goal.ToParking && mover.State == MoveState.Arrived)
                    {
                        _goals.Remove(id);
                        FaceAndRecord(view, fleet, new Vector3(machine.X, view.transform.position.y, machine.Z), machine.Heading);
                        fleet.TryChangeState(id, EquipmentWorkState.Parked); // refuels there every minute
                    }
                    else if (goal == Goal.ToParking && mover.State == MoveState.Failed)
                    {
                        EndRefuelTrip(id, true); // cannot get home: back to the vein (the vein branch drives it there)
                        return false;
                    }
                    else if (goal != Goal.ToParking || mover.State == MoveState.Idle)
                    {
                        DriveToParking(view, machine, vehicles);
                        if (_goals.TryGetValue(id, out Goal again) && again == Goal.Stranded)
                        {
                            EndRefuelTrip(id, true);
                            return false;
                        }
                    }
                    return true;
                case EquipmentWorkState.Parked:
                    if (SpotAt(purchase, machine.X, machine.Z) < 0)
                    {
                        // Stopped on the way (its operator got out or fell asleep): on home once someone is at the wheel.
                        if (driven && fleet.TryChangeState(id, EquipmentWorkState.Moving) == EquipmentResult.Success)
                        {
                            DriveToParking(view, machine, vehicles);
                        }
                        return true;
                    }
                    if (fleet.FuelMilliliters(id) < fleet.FuelCapacityMilliliters(id) && service != null && service.FuelInStock() > 0)
                    {
                        return true; // filling up
                    }
                    GameLog.Info(LogCategory, machine.Model.DisplayName + " (" + id + ") refuelled at home ("
                        + ResourceUnits.Format(ResourceType.Fuel, fleet.FuelMilliliters(id)) + ") and drives back to work.");
                    EndRefuelTrip(id, false);
                    return false; // the vein branch drives it back
                default:
                    EndRefuelTrip(id, false);
                    return false;
            }
        }

        private static bool IsLowOnFuel(EquipmentFleet fleet, GameId id)
        {
            long capacity = fleet.FuelCapacityMilliliters(id);
            return capacity > 0 && fleet.FuelMilliliters(id) * 100 <= capacity * RefuelBelowPercent;
        }

        private void EndRefuelTrip(GameId id, bool failed)
        {
            _refuelTrips.Remove(id);
            if (failed)
            {
                _noRefuelTripUntil[id] = CurrentMinute() + RefuelRetryMinutes;
                GameLog.Warning(LogCategory, id + " could not drive home to refuel; it goes on working and tries again later.");
            }
            else
            {
                _noRefuelTripUntil.Remove(id);
            }
        }

        // No driver: stop where it is and count as parked there (it drives on when its operator is back at the wheel).
        private void Halt(EquipmentView view, EquipmentFleet fleet)
        {
            view.Mover.Stop();
            _goals.Remove(view.EquipmentId);
            Record(fleet, view.EquipmentId, view.transform.position, view.transform.eulerAngles.y);
            fleet.TryChangeState(view.EquipmentId, EquipmentWorkState.Parked);
        }

        // STEP 075 (developer decision): out of fuel or broken — it stops where it is, a test drive ends and the operator gets out
        // (the vein job is dropped by EquipmentJobs). Refuelling / repair makes it Parked there; it drives again when given work.
        private void StopForService(EquipmentView view, EquipmentState machine, EquipmentFleet fleet, EquipmentOperators operators, TruckDrives drives)
        {
            GameId id = view.EquipmentId;
            _refuelTrips.Remove(id);
            if (_goals.ContainsKey(id) || view.Mover.State == MoveState.Moving)
            {
                view.Mover.Stop();
                EndRoute(id);
                Record(fleet, id, view.transform.position, view.transform.eulerAngles.y);
            }
            if (drives != null && drives.IsDriving(id))
            {
                drives.Fail(id, machine.WorkState == EquipmentWorkState.Broken ? "the truck broke down" : "the truck ran out of fuel");
            }
            if (operators != null && machine.OperatorId.IsValid)
            {
                operators.TryRelease(id);
            }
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
