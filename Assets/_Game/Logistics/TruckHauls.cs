using System;
using System.Collections.Generic;
using GoldMineFrontier.Core;
using GoldMineFrontier.Vehicles;
using UnityEngine;

namespace GoldMineFrontier.Logistics
{
    /// <summary>
    /// Haul jobs and the Auto haul switches (STEP 080, ISaveable "logistics.hauls"). The only place a truck takes, delivers or gives back
    /// a transport request (through <see cref="TransportRequests"/>). Developer decisions: a truck on auto haul takes the top waiting
    /// request; a request cancelled before loading ends the trip, after loading the truck still delivers; broken, out of fuel or
    /// operator out gives the request back to the list. Only the switches are saved — after loading every truck is parked and its
    /// request waits again. Plugged into <see cref="VehicleSystem.Hauls"/> by <see cref="LogisticsSystem"/>.
    /// (트럭 운송 일: 자동 운송 켜기/끄기와 요청 맡기·완료·되돌리기의 유일한 곳, 켜짐 상태만 저장)
    /// </summary>
    public sealed class TruckHauls : IHaulDispatch, ISaveable
    {
        private const string LogCategory = "Logistics";

        /// <summary>Most trucks a save may switch on (far above the owned limit; guards against broken files).</summary>
        public const int MaxSavedTrucks = 1000;

        private readonly TransportRequests _requests;
        private readonly Func<GameId, bool> _isTruck;
        private readonly HashSet<GameId> _auto = new HashSet<GameId>();
        private readonly Dictionary<GameId, GameId> _jobs = new Dictionary<GameId, GameId>();

        /// <param name="isTruck">True for an owned dump truck.</param>
        public TruckHauls(TransportRequests requests, Func<GameId, bool> isTruck)
        {
            _requests = requests ?? throw new ArgumentNullException(nameof(requests));
            _isTruck = isTruck ?? throw new ArgumentNullException(nameof(isTruck));
        }

        public string SaveKey => "logistics.hauls";

        public int SaveDataVersion => 1;

        public bool IsAutoHaul(GameId truckId) => _auto.Contains(truckId) && _isTruck(truckId);

        public bool SetAutoHaul(GameId truckId, bool on)
        {
            if (!_isTruck(truckId))
            {
                GameLog.Warning(LogCategory, "Refused to switch Auto haul for " + truckId + ": not a dump truck.");
                return false;
            }
            if (on ? _auto.Add(truckId) : _auto.Remove(truckId))
            {
                GameLog.Info(LogCategory, truckId + " Auto haul " + (on ? "on" : "off") + ".");
            }
            return true;
        }

        /// <summary>The request this truck carries, or None.</summary>
        public GameId JobOf(GameId truckId) => _jobs.TryGetValue(truckId, out GameId request) ? request : GameId.None;

        public bool TryTakeJob(GameId truckId)
        {
            if (_jobs.ContainsKey(truckId) || !_isTruck(truckId))
            {
                return false;
            }
            TransportRequest next = _requests.Next;
            if (next == null || _requests.TryTake(next.Id, truckId) != TransportResult.Success)
            {
                return false;
            }
            _jobs[truckId] = next.Id;
            return true;
        }

        public bool HasJob(GameId truckId) => _jobs.ContainsKey(truckId);

        public bool IsJobCancelled(GameId truckId) =>
            _jobs.TryGetValue(truckId, out GameId requestId) && !IsCarrying(truckId, requestId);

        public void CompleteJob(GameId truckId)
        {
            if (_jobs.TryGetValue(truckId, out GameId requestId))
            {
                _jobs.Remove(truckId);
                if (IsCarrying(truckId, requestId))
                {
                    _requests.TryComplete(requestId);
                }
            }
        }

        public void ReleaseJob(GameId truckId)
        {
            if (_jobs.TryGetValue(truckId, out GameId requestId))
            {
                _jobs.Remove(truckId);
                if (IsCarrying(truckId, requestId))
                {
                    _requests.TryRelease(requestId);
                }
            }
        }

        public void ClearJobs() => _jobs.Clear();

        private bool IsCarrying(GameId truckId, GameId requestId) =>
            _requests.TryGet(requestId, out TransportRequest r) && r.State == TransportRequestState.InProgress && r.TruckId == truckId;

        // ---------- Saving (ISaveable) ----------

        public string CaptureJson()
        {
            var data = new TruckHaulsSaveData();
            foreach (GameId id in _auto)
            {
                if (_isTruck(id))
                {
                    data.autoTrucks.Add(id.Value);
                }
            }
            data.autoTrucks.Sort();
            return JsonUtility.ToJson(data);
        }

        public bool TryValidateJson(string json, int version, out string error) => TryParse(json, version, out _, out error);

        /// <summary>Restores the switches (the fleet is restored after this section; a switch of a truck that is gone is ignored).</summary>
        public void RestoreJson(string json, int version)
        {
            if (!TryParse(json, version, out TruckHaulsSaveData data, out string error))
            {
                throw new InvalidOperationException("RestoreJson called with invalid data: " + error);
            }
            _auto.Clear();
            _jobs.Clear();
            foreach (long id in data.autoTrucks)
            {
                _auto.Add(new GameId(EntityKind.Equipment, id));
            }
        }

        /// <summary>Every switch off, no jobs (also used when a save has no hauls section).</summary>
        public void ResetToNewGame()
        {
            _auto.Clear();
            _jobs.Clear();
        }

        private static bool TryParse(string json, int version, out TruckHaulsSaveData data, out string error)
        {
            data = null;
            if (version != 1)
            {
                error = "Unsupported haul data version " + version + " (this game reads 1).";
                return false;
            }
            if (string.IsNullOrWhiteSpace(json))
            {
                error = "Haul data is empty.";
                return false;
            }
            try
            {
                data = JsonUtility.FromJson<TruckHaulsSaveData>(json);
            }
            catch (ArgumentException e)
            {
                error = "Haul data is not valid JSON: " + e.Message;
                return false;
            }
            if (data == null)
            {
                error = "Haul data is missing.";
                return false;
            }
            data.autoTrucks = data.autoTrucks ?? new List<long>();
            if (data.autoTrucks.Count > MaxSavedTrucks)
            {
                error = "Too many Auto haul trucks (" + data.autoTrucks.Count + ").";
                return false;
            }
            var seen = new HashSet<long>();
            foreach (long id in data.autoTrucks)
            {
                if (id <= 0 || !seen.Add(id))
                {
                    error = "Auto haul truck id " + id + " is invalid or used twice.";
                    return false;
                }
            }
            error = null;
            return true;
        }
    }
}
