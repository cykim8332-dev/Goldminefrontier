using System;
using System.Collections.Generic;
using GoldMineFrontier.AI;
using GoldMineFrontier.Core;
using GoldMineFrontier.Data;
using GoldMineFrontier.Vehicles;

namespace GoldMineFrontier.Workers
{
    /// <summary>
    /// The auto haul state machine of the trucks (STEP 080). Developer decisions: a truck with its Auto haul switch on and its operator
    /// at the wheel takes the top transport request, drives the route (loading spot → unloading spot → back) and repeats; with nothing
    /// to do it waits where it is parked; a request cancelled before loading sends it home, after loading it still delivers; broken,
    /// out of fuel or operator out gives the request back to the list and a truck that still carries ore first drives it to the
    /// unloading spot when it can move again; switching off lets the current trip finish. Trips are route drives of
    /// <see cref="TruckDrives"/> (the scene drives them); jobs and switches live in the logistics system behind
    /// <see cref="IHaulDispatch"/>. <see cref="Step"/> runs every frame before the machines move. Not saved (only the switches are).
    /// (자동 운송 상태 머신: 요청 맡기 → 적재 → 하역 → 복귀 반복, 취소·고장·하차 처리)
    /// </summary>
    public sealed class TruckHauling
    {
        private const string LogCategory = "Vehicles";

        private static readonly HaulState[] Idle = { HaulState.Off, HaulState.WaitingForWork, HaulState.Broken, HaulState.OutOfFuel };

        private readonly EquipmentFleet _fleet;
        private readonly TruckDrives _drives;
        private readonly Func<GameId, bool> _isDriven;
        private readonly Dictionary<GameId, StateMachine<HaulState>> _states = new Dictionary<GameId, StateMachine<HaulState>>();
        private readonly HashSet<GameId> _trips = new HashSet<GameId>();
        private readonly List<GameId> _ids = new List<GameId>();

        /// <param name="isDriven">True while the truck's operator is aboard and driving.</param>
        public TruckHauling(EquipmentFleet fleet, TruckDrives drives, Func<GameId, bool> isDriven)
        {
            _fleet = fleet ?? throw new ArgumentNullException(nameof(fleet));
            _drives = drives ?? throw new ArgumentNullException(nameof(drives));
            _isDriven = isDriven ?? throw new ArgumentNullException(nameof(isDriven));
        }

        /// <summary>Where to find the haul jobs (set by the WorkerSystem: VehicleSystem.Hauls, plugged in by logistics).</summary>
        public Func<IHaulDispatch> DispatchSource { get; set; }

        public IHaulDispatch Dispatch => DispatchSource?.Invoke();

        /// <summary>The truck's haul state (Off for unknown trucks).</summary>
        public HaulState StateOf(GameId truckId) => _states.TryGetValue(truckId, out StateMachine<HaulState> m) ? m.Current : HaulState.Off;

        /// <summary>True when the truck's Auto haul switch is on.</summary>
        public bool IsAuto(GameId truckId)
        {
            IHaulDispatch d = Dispatch;
            return d != null && d.IsAutoHaul(truckId);
        }

        /// <summary>True while the truck's current route drive is a haul trip.</summary>
        public bool IsOnTrip(GameId truckId) => _trips.Contains(truckId) && _drives.IsDriving(truckId);

        /// <summary>Switches Auto haul (switching off lets the current trip finish). False when there is no dispatch or it is no truck.</summary>
        public bool TrySetAuto(GameId truckId, bool on)
        {
            IHaulDispatch d = Dispatch;
            return d != null && d.SetAutoHaul(truckId, on);
        }

        /// <summary>True when the state machine allows going from <paramref name="from"/> to <paramref name="to"/>.</summary>
        public static bool IsAllowed(HaulState from, HaulState to) => NewMachine(from).IsAllowed(from, to);

        /// <summary>One step for every truck: takes jobs, starts trips, follows them and handles cancel / breakdown (every frame).</summary>
        public void Step()
        {
            IHaulDispatch dispatch = Dispatch;
            if (dispatch == null)
            {
                return;
            }
            _ids.Clear();
            _ids.AddRange(_fleet.EquipmentIds);
            foreach (GameId id in _ids)
            {
                if (_fleet.TryGet(id, out EquipmentState truck) && truck.Model != null && truck.Model.Category == EquipmentCategory.DumpTruck)
                {
                    StepTruck(id, truck, dispatch);
                }
            }
        }

        /// <summary>No trips and no jobs (new game, after loading — every truck is parked).</summary>
        public void Reset()
        {
            _states.Clear();
            _trips.Clear();
            Dispatch?.ClearJobs();
        }

        private void StepTruck(GameId id, EquipmentState truck, IHaulDispatch dispatch)
        {
            bool auto = dispatch.IsAutoHaul(id);
            bool trip = _trips.Contains(id);
            bool driving = _drives.IsDriving(id);
            long load = _fleet.LoadKilograms(id);
            EquipmentWorkState work = truck.WorkState;

            if (work == EquipmentWorkState.Broken || work == EquipmentWorkState.OutOfFuel)
            {
                // Developer decision: it stops where it is (the scene ends the drive), the request waits in the list again.
                bool hadJob = dispatch.HasJob(id);
                dispatch.ReleaseJob(id);
                if (trip && driving)
                {
                    _drives.Fail(id, work == EquipmentWorkState.Broken ? "the truck broke down" : "the truck ran out of fuel");
                }
                _trips.Remove(id);
                if (hadJob)
                {
                    GameLog.Warning(LogCategory, id + " " + (work == EquipmentWorkState.Broken ? "broke down" : "ran out of fuel")
                        + " on a haul; its request waits again.");
                }
                Set(id, auto || trip || hadJob ? (work == EquipmentWorkState.Broken ? HaulState.Broken : HaulState.OutOfFuel) : HaulState.Off);
                return;
            }

            if (trip && driving)
            {
                FindSpots(out int loadIndex, out int unloadIndex);
                HaulState phase = Phase(id, loadIndex, unloadIndex);
                if (!_isDriven(id))
                {
                    // Operator out (resting, unpaid, dismissed): the request waits again; the truck stops where it is.
                    dispatch.ReleaseJob(id);
                    _drives.TryStop(id);
                    _trips.Remove(id);
                    GameLog.Info(LogCategory, id + " has nobody at the wheel; its haul request waits again.");
                    Set(id, auto ? HaulState.WaitingForWork : HaulState.Off);
                    return;
                }
                if (dispatch.IsJobCancelled(id) && load <= 0 && (phase == HaulState.ToLoading || phase == HaulState.Loading))
                {
                    // Developer decision: cancelled before loading — the trip ends and the truck drives back.
                    dispatch.ReleaseJob(id);
                    _drives.TryStop(id);
                    _trips.Remove(id);
                    GameLog.Info(LogCategory, id + " drops its cancelled haul request and drives back.");
                    Set(id, HaulState.Cancelled);
                    return;
                }
                if (phase == HaulState.Returning && dispatch.HasJob(id))
                {
                    dispatch.CompleteJob(id); // unloaded: the request is delivered (a cancelled one is just forgotten)
                }
                Set(id, phase);
                return;
            }

            if (trip)
            {
                // The trip ended (route finished, given up or stopped): a request not yet delivered waits again.
                _trips.Remove(id);
                dispatch.ReleaseJob(id);
            }
            if (driving)
            {
                return; // a plain test drive (not a haul trip)
            }
            if (!auto)
            {
                Set(id, work == EquipmentWorkState.Moving && StateOf(id) != HaulState.Off ? KeepOrReturning(id) : HaulState.Off);
                return;
            }
            if (work == EquipmentWorkState.Moving)
            {
                Set(id, KeepOrReturning(id)); // driving back to the parking area
                return;
            }
            if (work != EquipmentWorkState.Parked || !_isDriven(id))
            {
                Set(id, HaulState.WaitingForWork); // waits for its operator
                return;
            }
            if (!FindSpots(out int loadSpot, out int unloadSpot))
            {
                Set(id, HaulState.WaitingForWork); // no loading / unloading spot on the route
                return;
            }
            if (load > 0)
            {
                // Still carrying ore (stopped on an earlier trip): it drives it to the unloading spot first, without a request.
                if (_drives.TryStart(id, unloadSpot) == TestDriveResult.Success)
                {
                    _trips.Add(id);
                    GameLog.Info(LogCategory, id + " drives the ore it still carries to the unloading spot.");
                    Set(id, HaulState.ToUnloading);
                }
                return;
            }
            if (dispatch.TryTakeJob(id))
            {
                if (_drives.TryStart(id, 0) == TestDriveResult.Success)
                {
                    _trips.Add(id);
                    Set(id, HaulState.ToLoading);
                }
                else
                {
                    dispatch.ReleaseJob(id);
                }
                return;
            }
            Set(id, HaulState.WaitingForWork);
        }

        // Back from a trip: "Cancelled" stays until it is home, anything else shows Returning.
        private HaulState KeepOrReturning(GameId id) => StateOf(id) == HaulState.Cancelled ? HaulState.Cancelled : HaulState.Returning;

        private HaulState Phase(GameId id, int loadIndex, int unloadIndex)
        {
            if (_drives.IsUnloadingAtSpot(id))
            {
                return HaulState.Unloading;
            }
            if (_drives.IsLoadingAtSpot(id))
            {
                return HaulState.Loading;
            }
            if (!_drives.TryGetProgress(id, out RouteProgress route))
            {
                return HaulState.Returning;
            }
            if (route.Index <= loadIndex)
            {
                return HaulState.ToLoading;
            }
            return route.Index <= unloadIndex ? HaulState.ToUnloading : HaulState.Returning;
        }

        // The route points of the loading and the unloading spot (the first of each); false when one is missing or out of order.
        private bool FindSpots(out int loadIndex, out int unloadIndex)
        {
            loadIndex = -1;
            unloadIndex = -1;
            IRouteSpotGate gate = _drives.SpotGate;
            int count = _drives.RoutePointCount != null ? _drives.RoutePointCount() : 0;
            if (gate == null)
            {
                return false;
            }
            for (int i = 0; i < count; i++)
            {
                if (loadIndex < 0 && gate.IsLoadingSpot(i))
                {
                    loadIndex = i;
                }
                else if (unloadIndex < 0 && loadIndex >= 0 && gate.IsUnloadingSpot(i))
                {
                    unloadIndex = i;
                }
            }
            return loadIndex >= 0 && unloadIndex > loadIndex;
        }

        private void Set(GameId id, HaulState to)
        {
            if (!_states.TryGetValue(id, out StateMachine<HaulState> machine))
            {
                if (to == HaulState.Off)
                {
                    return;
                }
                machine = NewMachine(HaulState.Off);
                _states[id] = machine;
            }
            if (machine.Current == to)
            {
                return;
            }
            HaulState from = machine.Current;
            if (!machine.TryChange(to))
            {
                GameLog.Warning(LogCategory, id + " haul state " + from + " -> " + to + " is not in the allowed list; forced.");
                machine.Force(to);
            }
        }

        // The allowed changes (developer plan STEP 080): idle states and Returning can be reached from anywhere; a trip starts from an idle
        // state or on the way back; the trip goes forward loading → unloading; a cancel happens only before loading.
        private static StateMachine<HaulState> NewMachine(HaulState start)
        {
            var machine = new StateMachine<HaulState>(start);
            foreach (HaulState from in (HaulState[])Enum.GetValues(typeof(HaulState)))
            {
                foreach (HaulState idle in Idle)
                {
                    if (idle != from)
                    {
                        machine.Allow(from, idle);
                    }
                }
                if (from != HaulState.Returning)
                {
                    machine.Allow(from, HaulState.Returning);
                }
            }
            HaulState[] starts = { HaulState.Off, HaulState.WaitingForWork, HaulState.Broken, HaulState.OutOfFuel, HaulState.Returning, HaulState.Cancelled };
            foreach (HaulState from in starts)
            {
                machine.Allow(from, HaulState.ToLoading, HaulState.ToUnloading);
            }
            machine.Allow(HaulState.ToLoading, HaulState.Loading, HaulState.ToUnloading, HaulState.Cancelled);
            machine.Allow(HaulState.Loading, HaulState.ToUnloading, HaulState.Cancelled);
            machine.Allow(HaulState.ToUnloading, HaulState.Unloading);
            machine.Allow(HaulState.Unloading, HaulState.ToUnloading); // moved on while still in line
            return machine;
        }
    }
}
