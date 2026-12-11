using System;
using GoldMineFrontier.Core;
using GoldMineFrontier.Vehicles;
using UnityEngine;

namespace GoldMineFrontier.Logistics
{
    /// <summary>
    /// Connects the test route's work spots to the reservations (STEP 077): a route point with a <see cref="TransportSpot"/> is entered
    /// only with a reservation, otherwise the truck waits at its place in line. Plugged into <see cref="VehicleSystem.RouteSpots"/> by
    /// <see cref="LogisticsSystem"/>.
    /// (시험 경로 작업 자리 ↔ 예약 연결)
    /// </summary>
    public sealed class RouteSpotGate : IRouteSpotGate
    {
        private readonly SpotReservations _reservations;
        private readonly Func<int, TransportSpot> _spotAt;

        public RouteSpotGate(SpotReservations reservations, Func<int, TransportSpot> spotAtPoint, long dwellMinutes)
        {
            _reservations = reservations ?? throw new ArgumentNullException(nameof(reservations));
            _spotAt = spotAtPoint ?? throw new ArgumentNullException(nameof(spotAtPoint));
            DwellMinutes = Math.Max(0, dwellMinutes);
        }

        public long DwellMinutes { get; }

        public string SpotName(int pointIndex)
        {
            TransportSpot spot = _spotAt(pointIndex);
            return spot != null ? spot.DisplayName : null;
        }

        public SpotAccess TryEnter(GameId truckId, int pointIndex, out Vector3 waitAt, out int place)
        {
            waitAt = default;
            place = 0;
            TransportSpot spot = _spotAt(pointIndex);
            if (spot == null)
            {
                return SpotAccess.NoSpot;
            }
            switch (_reservations.TryReserve(spot.Key, truckId, out place))
            {
                case ReservationResult.Reserved:
                    return SpotAccess.Granted;
                case ReservationResult.Queued:
                    waitAt = spot.WaitPosition(place);
                    return SpotAccess.Waiting;
                default:
                    return SpotAccess.NoSpot;
            }
        }

        public void Leave(GameId truckId) => _reservations.Release(truckId);

        public void Clear() => _reservations.Clear();
    }
}
