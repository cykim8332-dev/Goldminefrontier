using GoldMineFrontier.Core;
using UnityEngine;

namespace GoldMineFrontier.Vehicles
{
    /// <summary>
    /// Work spots on the test route (STEP 077, developer decisions: one loading and one unloading spot, later trucks line up nearby in
    /// order). Set on <see cref="VehicleSystem.RouteSpots"/> by the logistics system and read by the workers' test drives — both may use
    /// Vehicles, but not each other (PROJECT_STRUCTURE 4.2). Without a gate every point is a plain route point.
    /// (시험 경로의 작업 자리 연결: 물류 시스템이 끼워 넣음 — 예약·줄 서기·풀기)
    /// </summary>
    public interface IRouteSpotGate
    {
        /// <summary>Name of the work spot at route point <paramref name="pointIndex"/> ("Loading spot"), or null for a plain point.</summary>
        string SpotName(int pointIndex);

        /// <summary>
        /// Asks to enter the spot at <paramref name="pointIndex"/>: Granted when reserved for this truck (asking again is fine), Waiting with
        /// the place in line (1 = next) and where to wait, NoSpot for a plain point.
        /// </summary>
        SpotAccess TryEnter(GameId truckId, int pointIndex, out Vector3 waitAt, out int place);

        /// <summary>Frees every spot the truck holds and takes it out of every line.</summary>
        void Leave(GameId truckId);

        /// <summary>Frees every spot and empties every line (new game).</summary>
        void Clear();

        /// <summary>True when route point <paramref name="pointIndex"/> is a loading spot (STEP 078: the window shows the load going in).</summary>
        bool IsLoadingSpot(int pointIndex);

        /// <summary>True when route point <paramref name="pointIndex"/> is an unloading spot (STEP 079: the window shows the load going out).</summary>
        bool IsUnloadingSpot(int pointIndex);

        /// <summary>
        /// One game minute of work for a truck standing at its reserved spot: a loading spot moves ore from the ore storage into the truck
        /// (STEP 078), an unloading spot moves it from the truck into the crusher hopper (STEP 079). Finished = the truck may drive on;
        /// Blocked = it cannot go on now (the hopper is full) and waits at the spot, asking again the next minute.
        /// </summary>
        SpotWork WorkMinute(GameId truckId, int pointIndex);
    }
}
