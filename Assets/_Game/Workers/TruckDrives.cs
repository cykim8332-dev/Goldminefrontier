using System;
using System.Collections.Generic;
using GoldMineFrontier.Core;
using GoldMineFrontier.Data;
using GoldMineFrontier.Vehicles;

namespace GoldMineFrontier.Workers
{
    /// <summary>
    /// Truck test drives (STEP 074, developer decisions: a Test Drive button in the truck window, the truck drives the fixed test
    /// route with its operator aboard — the same rule as excavators — and parks again at the end). The only place a drive starts
    /// or stops; it keeps each truck's <see cref="RouteProgress"/>, the scene (<see cref="EquipmentWorkController"/>) drives the
    /// truck along the route and reports the end or a failure. Not saved: after loading every truck is parked (STEP 069).
    /// STEP 077: work spots on the route (<see cref="SpotGate"/>) — the drive's spot and place in line are freed whenever it ends.
    /// (트럭 시험 주행: 시작·중지의 유일한 곳, 트럭마다 경로 진행을 들고 있음, 실제 주행은 장면 쪽)
    /// </summary>
    public sealed class TruckDrives
    {
        private const string LogCategory = "Vehicles";

        private readonly EquipmentFleet _fleet;
        private readonly Dictionary<GameId, RouteProgress> _drives = new Dictionary<GameId, RouteProgress>();
        private readonly Dictionary<GameId, string> _problems = new Dictionary<GameId, string>();
        private readonly Dictionary<GameId, SpotStatus> _spots = new Dictionary<GameId, SpotStatus>();

        public TruckDrives(EquipmentFleet fleet)
        {
            _fleet = fleet ?? throw new ArgumentNullException(nameof(fleet));
        }

        /// <summary>Number of points of the scene's test route (set by the scene; null or below 1 = no route).</summary>
        public Func<int> RoutePointCount { get; set; }

        /// <summary>STEP 077: where to find the work spots on the route (set by the WorkerSystem: VehicleSystem.RouteSpots).</summary>
        public Func<IRouteSpotGate> SpotGateSource { get; set; }

        /// <summary>STEP 077: the work spots on the route (null = plain route points).</summary>
        public IRouteSpotGate SpotGate => SpotGateSource?.Invoke();

        public bool IsDriving(GameId equipmentId) => _drives.ContainsKey(equipmentId) && _fleet.Contains(equipmentId);

        public bool TryGetProgress(GameId equipmentId, out RouteProgress progress) =>
            _drives.TryGetValue(equipmentId, out progress) && _fleet.Contains(equipmentId);

        /// <summary>Why the last drive of this truck stopped early, or null.</summary>
        public string LastProblem(GameId equipmentId) => _problems.TryGetValue(equipmentId, out string p) ? p : null;

        /// <summary>What <see cref="TryStart"/> would answer now, without changing anything (for the button).</summary>
        public TestDriveResult Check(GameId equipmentId)
        {
            if (!_fleet.TryGet(equipmentId, out EquipmentState truck) || truck.Model == null)
            {
                return TestDriveResult.UnknownEquipment;
            }
            if (truck.Model.Category != EquipmentCategory.DumpTruck)
            {
                return TestDriveResult.NotTruck;
            }
            if (_drives.ContainsKey(equipmentId))
            {
                return TestDriveResult.AlreadyDriving;
            }
            if (truck.WorkState == EquipmentWorkState.Broken || truck.WorkState == EquipmentWorkState.OutOfFuel)
            {
                return TestDriveResult.Unavailable;
            }
            int points = RoutePointCount != null ? RoutePointCount() : 0;
            return points < 1 ? TestDriveResult.NoRoute : TestDriveResult.Success;
        }

        /// <summary>Starts a test drive at the route's first point (it leaves once its operator is at the wheel).</summary>
        public TestDriveResult TryStart(GameId equipmentId) => TryStart(equipmentId, 0);

        /// <summary>
        /// STEP 080: starts a drive at route point <paramref name="startIndex"/> (auto haul: a truck still carrying ore goes straight to the
        /// unloading spot). Refused with NoRoute when the route has no such point.
        /// </summary>
        public TestDriveResult TryStart(GameId equipmentId, int startIndex)
        {
            TestDriveResult check = Check(equipmentId);
            if (check != TestDriveResult.Success)
            {
                return check;
            }
            int points = RoutePointCount();
            if (startIndex < 0 || startIndex >= points)
            {
                return TestDriveResult.NoRoute;
            }
            _drives[equipmentId] = new RouteProgress(points, startIndex, RouteProgress.DefaultMaxRetries);
            _problems.Remove(equipmentId);
            GameLog.Info(LogCategory, equipmentId + " starts a drive" + (startIndex > 0 ? " at route point " + (startIndex + 1) : "") + ".");
            return TestDriveResult.Success;
        }

        /// <summary>Stops the drive; the truck drives back to the parking area.</summary>
        public TestDriveResult TryStop(GameId equipmentId)
        {
            if (!_drives.Remove(equipmentId))
            {
                return TestDriveResult.NotDriving;
            }
            LeaveSpots(equipmentId);
            GameLog.Info(LogCategory, equipmentId + " stopped its test drive.");
            return TestDriveResult.Success;
        }

        /// <summary>The route is done (scene side): the truck drives back to the parking area.</summary>
        public void Complete(GameId equipmentId)
        {
            if (_drives.Remove(equipmentId))
            {
                GameLog.Info(LogCategory, equipmentId + " finished its test drive.");
                LeaveSpots(equipmentId);
            }
        }

        /// <summary>The truck could not go on (scene side): the drive ends with a reason; the truck drives back to the parking area.</summary>
        public void Fail(GameId equipmentId, string reason)
        {
            if (_drives.Remove(equipmentId))
            {
                _problems[equipmentId] = reason;
                LeaveSpots(equipmentId);
                GameLog.Warning(LogCategory, equipmentId + " gave up its test drive: " + reason + ".");
            }
        }

        /// <summary>No drives (new game, after loading).</summary>
        public void Reset()
        {
            _drives.Clear();
            _problems.Clear();
            _spots.Clear();
            SpotGate?.Clear();
        }

        // ---------- STEP 077: work spots ----------

        /// <summary>The truck waits in line for <paramref name="spotName"/> at <paramref name="place"/> (scene side, for the window).</summary>
        public void SetWaiting(GameId equipmentId, string spotName, int place) =>
            _spots[equipmentId] = new SpotStatus(spotName, place, false, false, false, false);

        /// <summary>
        /// The truck stands at <paramref name="spotName"/> (scene side, for the window); <paramref name="loading"/> = being loaded (STEP 078),
        /// <paramref name="unloading"/> = being unloaded (STEP 079).
        /// </summary>
        public void SetAtSpot(GameId equipmentId, string spotName, bool loading, bool unloading) =>
            _spots[equipmentId] = new SpotStatus(spotName, 0, true, loading, unloading, false);

        /// <summary>STEP 079: the truck at its spot cannot go on now (the crusher hopper is full) — or can again.</summary>
        public void SetBlocked(GameId equipmentId, bool blocked)
        {
            if (_spots.TryGetValue(equipmentId, out SpotStatus s) && s.AtSpot && s.Blocked != blocked)
            {
                _spots[equipmentId] = new SpotStatus(s.Name, 0, true, s.Loading, s.Unloading, blocked);
            }
        }

        /// <summary>True while the truck stands at an unloading spot being unloaded (STEP 079, only while driving).</summary>
        public bool IsUnloadingAtSpot(GameId equipmentId) =>
            _spots.TryGetValue(equipmentId, out SpotStatus s) && s.AtSpot && s.Unloading && IsDriving(equipmentId);

        /// <summary>True while the truck waits at its spot because it cannot go on (STEP 079: the crusher hopper is full).</summary>
        public bool IsBlockedAtSpot(GameId equipmentId) =>
            _spots.TryGetValue(equipmentId, out SpotStatus s) && s.AtSpot && s.Blocked && IsDriving(equipmentId);

        /// <summary>True while the truck stands at a loading spot being loaded (STEP 078, only while driving).</summary>
        public bool IsLoadingAtSpot(GameId equipmentId) =>
            _spots.TryGetValue(equipmentId, out SpotStatus s) && s.AtSpot && s.Loading && IsDriving(equipmentId);

        /// <summary>The truck is between spots again.</summary>
        public void ClearSpotStatus(GameId equipmentId) => _spots.Remove(equipmentId);

        /// <summary>Where the truck stands with the work spots: false when it is not waiting for or at a spot.</summary>
        public bool TryGetSpotStatus(GameId equipmentId, out string spotName, out int place, out bool atSpot)
        {
            bool found = _spots.TryGetValue(equipmentId, out SpotStatus s) && IsDriving(equipmentId);
            spotName = found ? s.Name : null;
            place = found ? s.Place : 0;
            atSpot = found && s.AtSpot;
            return found;
        }

        /// <summary>Frees the truck's spot and takes it out of every line (drive ended, operator out, broken).</summary>
        public void LeaveSpots(GameId equipmentId)
        {
            _spots.Remove(equipmentId);
            SpotGate?.Leave(equipmentId);
        }

        private readonly struct SpotStatus
        {
            public SpotStatus(string name, int place, bool atSpot, bool loading, bool unloading, bool blocked)
            {
                Loading = loading;
                Unloading = unloading;
                Blocked = blocked;
                Name = name;
                Place = place;
                AtSpot = atSpot;
            }

            public string Name { get; }
            public int Place { get; }
            public bool AtSpot { get; }
            public bool Loading { get; }
            public bool Unloading { get; }
            public bool Blocked { get; }
        }
    }
}
