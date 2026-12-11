using System;
using GoldMineFrontier.Core;
using GoldMineFrontier.Vehicles;
using UnityEngine;

namespace GoldMineFrontier.Logistics
{
    /// <summary>
    /// Connects the test route's work spots to the reservations (STEP 077): a route point with a <see cref="TransportSpot"/> is entered
    /// only with a reservation, otherwise the truck waits at its place in line. STEP 078: at a loading spot the truck is loaded a little
    /// every game minute (<see cref="TruckLoading"/>) until it is full or the ore storage is empty. STEP 079: at an unloading spot it is
    /// unloaded into the crusher hopper (<see cref="TruckUnloading"/>) until it is empty, waiting at the spot while the hopper is full.
    /// Plugged into <see cref="VehicleSystem.RouteSpots"/> by <see cref="LogisticsSystem"/>.
    /// (시험 경로 작업 자리 ↔ 예약 연결, 적재 자리에서 적재, 하역 자리에서 하역)
    /// </summary>
    public sealed class RouteSpotGate : IRouteSpotGate
    {
        private readonly SpotReservations _reservations;
        private readonly Func<int, TransportSpot> _spotAt;
        private readonly TruckLoading _loading;
        private readonly TruckUnloading _unloading;

        /// <param name="loading">Loads trucks at a loading spot; null = nothing to do there.</param>
        /// <param name="unloading">Unloads trucks at an unloading spot; null = nothing to do there.</param>
        public RouteSpotGate(SpotReservations reservations, Func<int, TransportSpot> spotAtPoint, TruckLoading loading, TruckUnloading unloading)
        {
            _reservations = reservations ?? throw new ArgumentNullException(nameof(reservations));
            _spotAt = spotAtPoint ?? throw new ArgumentNullException(nameof(spotAtPoint));
            _loading = loading;
            _unloading = unloading;
        }

        public string SpotName(int pointIndex)
        {
            TransportSpot spot = _spotAt(pointIndex);
            return spot != null ? spot.DisplayName : null;
        }

        public bool IsLoadingSpot(int pointIndex)
        {
            TransportSpot spot = _spotAt(pointIndex);
            return spot != null && spot.Kind == SpotKind.Loading && _loading != null;
        }

        public bool IsUnloadingSpot(int pointIndex)
        {
            TransportSpot spot = _spotAt(pointIndex);
            return spot != null && spot.Kind == SpotKind.Unloading && _unloading != null;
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

        public SpotWork WorkMinute(GameId truckId, int pointIndex)
        {
            TransportSpot spot = _spotAt(pointIndex);
            if (spot == null || _reservations.HolderOf(spot.Key) != truckId)
            {
                return SpotWork.Finished; // not its spot: nothing to do here
            }
            if (IsLoadingSpot(pointIndex))
            {
                return _loading.LoadMinute(truckId, out _) ? SpotWork.Finished : SpotWork.Working;
            }
            if (IsUnloadingSpot(pointIndex))
            {
                return _unloading.UnloadMinute(truckId, out _);
            }
            return SpotWork.Finished;
        }

        public void Leave(GameId truckId) => _reservations.Release(truckId);

        public void Clear() => _reservations.Clear();
    }
}
