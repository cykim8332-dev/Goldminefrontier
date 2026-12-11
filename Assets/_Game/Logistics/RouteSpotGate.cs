using System;
using System.Collections.Generic;
using GoldMineFrontier.Core;
using GoldMineFrontier.Vehicles;
using UnityEngine;

namespace GoldMineFrontier.Logistics
{
    /// <summary>
    /// Connects the test route's work spots to the reservations (STEP 077): a route point with a <see cref="TransportSpot"/> is entered
    /// only with a reservation, otherwise the truck waits at its place in line. STEP 078: at a loading spot the truck is loaded a little
    /// every game minute (<see cref="TruckLoading"/>) until it is full or the ore storage is empty; at an unloading spot it only waits the
    /// dwell minutes until unloading comes in STEP 079. Plugged into <see cref="VehicleSystem.RouteSpots"/> by <see cref="LogisticsSystem"/>.
    /// (시험 경로 작업 자리 ↔ 예약 연결, 적재 자리에서 적재)
    /// </summary>
    public sealed class RouteSpotGate : IRouteSpotGate
    {
        private readonly SpotReservations _reservations;
        private readonly Func<int, TransportSpot> _spotAt;
        private readonly TruckLoading _loading;
        private readonly Dictionary<GameId, long> _waited = new Dictionary<GameId, long>(); // minutes at an unloading spot so far

        /// <param name="loading">Loads trucks at a loading spot; null = a loading spot only waits like an unloading spot.</param>
        public RouteSpotGate(SpotReservations reservations, Func<int, TransportSpot> spotAtPoint, long dwellMinutes, TruckLoading loading)
        {
            _reservations = reservations ?? throw new ArgumentNullException(nameof(reservations));
            _spotAt = spotAtPoint ?? throw new ArgumentNullException(nameof(spotAtPoint));
            DwellMinutes = Math.Max(0, dwellMinutes);
            _loading = loading;
        }

        /// <summary>Game minutes a truck waits at an unloading spot (until STEP 079 unloads).</summary>
        public long DwellMinutes { get; }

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

        public bool WorkMinute(GameId truckId, int pointIndex)
        {
            TransportSpot spot = _spotAt(pointIndex);
            if (spot == null || _reservations.HolderOf(spot.Key) != truckId)
            {
                return true; // not its spot: nothing to do here
            }
            if (IsLoadingSpot(pointIndex))
            {
                return _loading.LoadMinute(truckId, out _);
            }
            _waited.TryGetValue(truckId, out long waited);
            waited++;
            if (waited >= DwellMinutes)
            {
                _waited.Remove(truckId);
                return true;
            }
            _waited[truckId] = waited;
            return false;
        }

        public void Leave(GameId truckId)
        {
            _waited.Remove(truckId);
            _reservations.Release(truckId);
        }

        public void Clear()
        {
            _waited.Clear();
            _reservations.Clear();
        }
    }
}
