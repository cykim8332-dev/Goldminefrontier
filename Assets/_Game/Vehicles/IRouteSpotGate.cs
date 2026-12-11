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

        /// <summary>Game minutes a truck stays at a spot on a test drive (real loading comes in STEP 078–079).</summary>
        long DwellMinutes { get; }
    }
}
