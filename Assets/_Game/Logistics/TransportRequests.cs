using System;
using System.Collections.Generic;
using GoldMineFrontier.Core;
using GoldMineFrontier.Economy;
using UnityEngine;

namespace GoldMineFrontier.Logistics
{
    /// <summary>
    /// The transport request list and the only place that makes, cancels and reorders requests (STEP 076, ISaveable "logistics.requests").
    /// Developer decisions: requests are made automatically (<see cref="TransportPlanner"/>, switchable with <see cref="IsAutoEnabled"/>),
    /// one request = one truck load, three priorities and inside a priority the oldest first. A request only describes the job — nothing
    /// moves until trucks carry it (STEP 078–080). A refused command changes nothing.
    /// (운송 요청 목록: 만들기·취소·우선순위 변경과 저장 — 요청은 일의 설명일 뿐 광석은 아직 옮기지 않음)
    /// </summary>
    public sealed class TransportRequests : ISaveable
    {
        private const string LogCategory = "Logistics";

        /// <summary>Most requests waiting at once.</summary>
        public const int MaxRequests = 50;

        private readonly EventBus _events;
        private readonly Inventory _inventory;
        private readonly Func<GameId> _newRequestId;
        private readonly Action _afterLoad;
        private readonly List<TransportRequest> _requests = new List<TransportRequest>();
        private long _nextOrder;

        /// <param name="afterLoad">Called after loading or a reset (the logistics system adds the crusher hopper an old save lacks).</param>
        public TransportRequests(EventBus events, Inventory inventory, Func<GameId> newRequestId, Action afterLoad = null)
        {
            _events = events;
            _inventory = inventory ?? throw new ArgumentNullException(nameof(inventory));
            _newRequestId = newRequestId ?? throw new ArgumentNullException(nameof(newRequestId));
            _afterLoad = afterLoad;
        }

        public string SaveKey => "logistics.requests";

        public int SaveDataVersion => 1;

        /// <summary>True when the planner may make requests by itself (developer decision: on; the crusher window switches it).</summary>
        public bool IsAutoEnabled { get; private set; } = true;

        public int Count => _requests.Count;

        /// <summary>Waiting requests in serving order: higher priority first, then the oldest.</summary>
        public IReadOnlyList<TransportRequest> Requests => _requests;

        public bool TryGet(GameId requestId, out TransportRequest request)
        {
            request = Find(requestId);
            return request != null;
        }

        /// <summary>The waiting request a truck should take next (STEP 080: requests already taken are skipped), or null.</summary>
        public TransportRequest Next
        {
            get
            {
                foreach (TransportRequest r in _requests)
                {
                    if (r.State == TransportRequestState.Waiting)
                    {
                        return r;
                    }
                }
                return null;
            }
        }

        /// <summary>STEP 080: the request this truck carries, or null.</summary>
        public TransportRequest TakenBy(GameId truckId)
        {
            if (!truckId.IsValid)
            {
                return null;
            }
            foreach (TransportRequest r in _requests)
            {
                if (r.State == TransportRequestState.InProgress && r.TruckId == truckId)
                {
                    return r;
                }
            }
            return null;
        }

        /// <summary>Waiting amount of <paramref name="type"/> going into <paramref name="storageId"/>.</summary>
        public long WaitingAmountTo(GameId storageId, ResourceType type)
        {
            long sum = 0;
            foreach (TransportRequest r in _requests)
            {
                if (r.ToStorageId == storageId && r.Resource == type)
                {
                    sum += r.Amount;
                }
            }
            return sum;
        }

        /// <summary>Waiting amount of <paramref name="type"/> to be taken out of <paramref name="storageId"/>.</summary>
        public long WaitingAmountFrom(GameId storageId, ResourceType type)
        {
            long sum = 0;
            foreach (TransportRequest r in _requests)
            {
                if (r.FromStorageId == storageId && r.Resource == type)
                {
                    sum += r.Amount;
                }
            }
            return sum;
        }

        /// <summary>Number of waiting requests between the two storages.</summary>
        public int CountBetween(GameId fromStorageId, GameId toStorageId)
        {
            int count = 0;
            foreach (TransportRequest r in _requests)
            {
                if (r.FromStorageId == fromStorageId && r.ToStorageId == toStorageId)
                {
                    count++;
                }
            }
            return count;
        }

        // ---------- Commands ----------

        /// <summary>Checks a new request without making it.</summary>
        public TransportResult CheckCreate(GameId fromStorageId, GameId toStorageId, ResourceType type, long amount, TransportPriority priority)
        {
            if (!_inventory.HasStorage(fromStorageId) || !_inventory.HasStorage(toStorageId))
            {
                return TransportResult.UnknownStorage;
            }
            if (fromStorageId == toStorageId)
            {
                return TransportResult.SameStorage;
            }
            if (!_inventory.Holds(fromStorageId, type) || !_inventory.Holds(toStorageId, type))
            {
                return TransportResult.StorageCannotHold;
            }
            if (amount <= 0 || amount > _inventory.GetCapacity(toStorageId, type))
            {
                return TransportResult.InvalidAmount;
            }
            if (!IsValidPriority(priority))
            {
                return TransportResult.InvalidPriority;
            }
            if (_requests.Count >= MaxRequests)
            {
                return TransportResult.TooManyRequests;
            }
            return TransportResult.Success;
        }

        /// <summary>Makes a waiting request at game minute <paramref name="minute"/>. Refused (nothing made) with the reason.</summary>
        public TransportResult TryCreate(GameId fromStorageId, GameId toStorageId, ResourceType type, long amount, TransportPriority priority,
            long minute, out GameId requestId)
        {
            requestId = GameId.None;
            TransportResult check = CheckCreate(fromStorageId, toStorageId, type, amount, priority);
            if (check != TransportResult.Success)
            {
                return Refuse(check, "make a transport request");
            }
            GameId id = _newRequestId();
            if (!id.IsValid || id.Kind != EntityKind.TransportRequest || Find(id) != null)
            {
                return Refuse(TransportResult.Failed, "make a transport request (bad id " + id + ")");
            }
            var request = new TransportRequest(id, fromStorageId, toStorageId, type, amount, priority, minute, _nextOrder++);
            _requests.Add(request);
            Sort();
            requestId = id;
            GameLog.Info(LogCategory, "Transport request " + id + ": " + ResourceUnits.Format(type, amount) + " of " + type + " from "
                + _inventory.GetName(fromStorageId) + " to " + _inventory.GetName(toStorageId) + " (" + priority + ").");
            _events?.Publish(new TransportRequestChangedEvent(id, TransportChange.Created));
            return TransportResult.Success;
        }

        /// <summary>Cancels a request (waiting or taken — STEP 080: the truck notices) and takes it out of the list.</summary>
        public TransportResult TryCancel(GameId requestId)
        {
            TransportRequest request = Find(requestId);
            if (request == null)
            {
                return Refuse(TransportResult.UnknownRequest, "cancel " + requestId);
            }
            _requests.Remove(request);
            request.State = TransportRequestState.Cancelled;
            GameLog.Info(LogCategory, "Transport request " + requestId + " cancelled.");
            _events?.Publish(new TransportRequestChangedEvent(requestId, TransportChange.Cancelled));
            return TransportResult.Success;
        }

        // ---------- STEP 080: trucks take, deliver and give back requests ----------

        /// <summary>
        /// A truck takes a waiting request (developer decision STEP 080: one truck per request, one request per truck). Refused when the
        /// request is unknown or already taken, or the truck already carries one.
        /// </summary>
        public TransportResult TryTake(GameId requestId, GameId truckId)
        {
            TransportRequest request = Find(requestId);
            if (request == null || request.State != TransportRequestState.Waiting)
            {
                return Refuse(TransportResult.UnknownRequest, "take " + requestId);
            }
            if (!truckId.IsValid || TakenBy(truckId) != null)
            {
                return Refuse(TransportResult.Failed, "give " + requestId + " to " + truckId);
            }
            request.State = TransportRequestState.InProgress;
            request.TruckId = truckId;
            GameLog.Info(LogCategory, "Transport request " + requestId + " taken by " + truckId + ".");
            _events?.Publish(new TransportRequestChangedEvent(requestId, TransportChange.Taken));
            return TransportResult.Success;
        }

        /// <summary>The truck gives the request back (broken, out of fuel, operator out): it waits in the list again.</summary>
        public TransportResult TryRelease(GameId requestId)
        {
            TransportRequest request = Find(requestId);
            if (request == null || request.State != TransportRequestState.InProgress)
            {
                return Refuse(TransportResult.UnknownRequest, "give back " + requestId);
            }
            GameId truck = request.TruckId;
            request.State = TransportRequestState.Waiting;
            request.TruckId = GameId.None;
            GameLog.Info(LogCategory, "Transport request " + requestId + " given back by " + truck + ".");
            _events?.Publish(new TransportRequestChangedEvent(requestId, TransportChange.Released));
            return TransportResult.Success;
        }

        /// <summary>The truck delivered the request: it leaves the list.</summary>
        public TransportResult TryComplete(GameId requestId)
        {
            TransportRequest request = Find(requestId);
            if (request == null || request.State != TransportRequestState.InProgress)
            {
                return Refuse(TransportResult.UnknownRequest, "complete " + requestId);
            }
            _requests.Remove(request);
            request.State = TransportRequestState.Completed;
            GameLog.Info(LogCategory, "Transport request " + requestId + " delivered by " + request.TruckId + ".");
            _events?.Publish(new TransportRequestChangedEvent(requestId, TransportChange.Completed));
            return TransportResult.Success;
        }

        /// <summary>Gives a waiting request a new priority (the list is reordered).</summary>
        public TransportResult TrySetPriority(GameId requestId, TransportPriority priority)
        {
            TransportRequest request = Find(requestId);
            if (request == null)
            {
                return Refuse(TransportResult.UnknownRequest, "change the priority of " + requestId);
            }
            if (!IsValidPriority(priority))
            {
                return Refuse(TransportResult.InvalidPriority, "change the priority of " + requestId);
            }
            if (request.Priority == priority)
            {
                return TransportResult.Success;
            }
            request.Priority = priority;
            Sort();
            GameLog.Info(LogCategory, "Transport request " + requestId + " priority " + priority + ".");
            _events?.Publish(new TransportRequestChangedEvent(requestId, TransportChange.PriorityChanged));
            return TransportResult.Success;
        }

        /// <summary>Switches automatic requests on or off (waiting requests stay).</summary>
        public void SetAutoEnabled(bool enabled)
        {
            if (IsAutoEnabled == enabled)
            {
                return;
            }
            IsAutoEnabled = enabled;
            GameLog.Info(LogCategory, "Automatic transport requests " + (enabled ? "on." : "off."));
            _events?.Publish(new TransportRequestChangedEvent(GameId.None, TransportChange.AutoChanged));
        }

        /// <summary>The next priority when the priority button is pressed: Normal → High → Low → Normal.</summary>
        public static TransportPriority NextPriority(TransportPriority priority)
        {
            switch (priority)
            {
                case TransportPriority.Normal: return TransportPriority.High;
                case TransportPriority.High: return TransportPriority.Low;
                default: return TransportPriority.Normal;
            }
        }

        public static bool IsValidPriority(TransportPriority priority) =>
            priority >= TransportPriority.Low && priority <= TransportPriority.High;

        private TransportRequest Find(GameId requestId)
        {
            foreach (TransportRequest r in _requests)
            {
                if (r.Id == requestId)
                {
                    return r;
                }
            }
            return null;
        }

        // Higher priority first, then the creation order (List.Sort is not stable, so the order number decides ties).
        private void Sort() => _requests.Sort((a, b) => a.Priority != b.Priority ? b.Priority.CompareTo(a.Priority) : a.Order.CompareTo(b.Order));

        private static TransportResult Refuse(TransportResult result, string what)
        {
            GameLog.Warning(LogCategory, "Refused to " + what + ": " + result + ".");
            return result;
        }

        // ---------- Saving (ISaveable) ----------

        public string CaptureJson()
        {
            var data = new TransportRequestsSaveData { autoEnabled = IsAutoEnabled, nextOrder = _nextOrder };
            foreach (TransportRequest r in _requests)
            {
                data.requests.Add(new TransportRequestSaveData
                {
                    id = r.Id.Value,
                    fromStorageId = r.FromStorageId.Value,
                    toStorageId = r.ToStorageId.Value,
                    resource = (int)r.Resource,
                    amount = r.Amount,
                    priority = (int)r.Priority,
                    createdMinute = r.CreatedMinute,
                    order = r.Order,
                });
            }
            return JsonUtility.ToJson(data);
        }

        public bool TryValidateJson(string json, int version, out string error) => TryParse(json, version, out _, out error);

        /// <summary>
        /// Restores the list (no events). The inventory is restored before this section ("economy." sorts first); a request whose storages
        /// no longer exist or cannot hold its resource is dropped with a warning.
        /// </summary>
        public void RestoreJson(string json, int version)
        {
            if (!TryParse(json, version, out TransportRequestsSaveData data, out string error))
            {
                throw new InvalidOperationException("RestoreJson called with invalid data: " + error);
            }
            _requests.Clear();
            IsAutoEnabled = data.autoEnabled;
            _nextOrder = data.nextOrder;
            foreach (TransportRequestSaveData s in data.requests)
            {
                var from = new GameId(EntityKind.Storage, s.fromStorageId);
                var to = new GameId(EntityKind.Storage, s.toStorageId);
                var type = (ResourceType)s.resource;
                if (!_inventory.Holds(from, type) || !_inventory.Holds(to, type))
                {
                    GameLog.Warning(LogCategory, "Dropped saved transport request " + s.id + ": its storages are gone.");
                    continue;
                }
                _requests.Add(new TransportRequest(new GameId(EntityKind.TransportRequest, s.id), from, to, type, s.amount,
                    (TransportPriority)s.priority, s.createdMinute, s.order));
            }
            Sort();
            _afterLoad?.Invoke();
        }

        /// <summary>Empty list, automatic requests on (also used when a save has no logistics section).</summary>
        public void ResetToNewGame()
        {
            _requests.Clear();
            _nextOrder = 0;
            IsAutoEnabled = true;
            _afterLoad?.Invoke();
        }

        private static bool TryParse(string json, int version, out TransportRequestsSaveData data, out string error)
        {
            data = null;
            if (version != 1)
            {
                error = "Unsupported transport request data version " + version + " (this game reads 1).";
                return false;
            }
            if (string.IsNullOrWhiteSpace(json))
            {
                error = "Transport request data is empty.";
                return false;
            }
            try
            {
                data = JsonUtility.FromJson<TransportRequestsSaveData>(json);
            }
            catch (ArgumentException e)
            {
                error = "Transport request data is not valid JSON: " + e.Message;
                return false;
            }
            if (data == null)
            {
                error = "Transport request data is missing.";
                return false;
            }
            data.requests = data.requests ?? new List<TransportRequestSaveData>();
            if (data.requests.Count > MaxRequests)
            {
                error = "Too many transport requests (" + data.requests.Count + ").";
                return false;
            }
            var ids = new HashSet<long>();
            var orders = new HashSet<long>();
            foreach (TransportRequestSaveData s in data.requests)
            {
                if (s == null)
                {
                    error = "A transport request entry is empty.";
                    return false;
                }
                if (s.id <= 0 || !ids.Add(s.id))
                {
                    error = "Transport request id " + s.id + " is invalid or used twice.";
                    return false;
                }
                if (s.fromStorageId <= 0 || s.toStorageId <= 0 || s.fromStorageId == s.toStorageId)
                {
                    error = "Transport request " + s.id + " storages are invalid.";
                    return false;
                }
                if (!Inventory.IsKnownResource((ResourceType)s.resource) || s.amount <= 0 || s.amount > ResourceUnits.MaxAmount)
                {
                    error = "Transport request " + s.id + " resource or amount is invalid.";
                    return false;
                }
                if (!IsValidPriority((TransportPriority)s.priority) || s.createdMinute < 0)
                {
                    error = "Transport request " + s.id + " priority or time is invalid.";
                    return false;
                }
                if (s.order < 0 || s.order >= data.nextOrder || !orders.Add(s.order))
                {
                    error = "Transport request " + s.id + " order " + s.order + " is invalid.";
                    return false;
                }
            }
            error = null;
            return true;
        }
    }
}
