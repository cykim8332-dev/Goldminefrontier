using System;
using System.Collections.Generic;
using GoldMineFrontier.Core;
using GoldMineFrontier.Data;
using GoldMineFrontier.Economy;
using UnityEngine;

namespace GoldMineFrontier.Mining
{
    /// <summary>
    /// All ore veins in the game and the only place their state changes (STEP 046).
    /// Each vein keeps its own ore left, ore taken, workers and stop flag, independent of the others.
    /// Every request is checked first; a refused request changes nothing. Events are published after the change.
    /// Saved as section "mining.veins". A depleted vein stays in the list (developer decision).
    /// (광맥 목록과 상태 변경의 유일한 곳: 요청 검사 → 변경 → 알림, 저장 구역 mining.veins)
    /// </summary>
    public sealed class OreVeins : ISaveable
    {
        private const string LogCategory = "Mining";

        private readonly EventBus _events;
        private readonly Func<GameId> _newVeinId;
        private readonly Func<string, OreVeinDefinition> _findDefinition;
        private readonly List<VeinSite> _newGameVeins;
        private EntityRegistry<OreVeinState> _veins = new EntityRegistry<OreVeinState>(EntityKind.OreVein);
        private readonly List<GameId> _ids = new List<GameId>();

        /// <param name="events">Bus for <see cref="VeinChangedEvent"/> (may be null in tests).</param>
        /// <param name="newGameVeins">Vein sites a new game starts with, in order (the same card may appear at two sites).</param>
        /// <param name="newVeinId">Issues new OreVein ids.</param>
        /// <param name="findDefinition">Finds a vein card by its key when loading a save (null if unknown).</param>
        public OreVeins(EventBus events, IEnumerable<VeinSite> newGameVeins, Func<GameId> newVeinId,
            Func<string, OreVeinDefinition> findDefinition)
        {
            _events = events;
            _newVeinId = newVeinId ?? throw new ArgumentNullException(nameof(newVeinId));
            _findDefinition = findDefinition ?? throw new ArgumentNullException(nameof(findDefinition));
            _newGameVeins = new List<VeinSite>(newGameVeins ?? throw new ArgumentNullException(nameof(newGameVeins)));
            ResetToNewGame();
        }

        public string SaveKey => "mining.veins";

        /// <summary>Version 2 (STEP 071) adds each vein's excavator; version 1 saves still load (no excavators).</summary>
        public int SaveDataVersion => 2;

        // ---------- Queries ----------

        public int Count => _ids.Count;

        /// <summary>Vein ids in creation order.</summary>
        public IReadOnlyList<GameId> VeinIds => _ids;

        public bool Contains(GameId veinId) => _veins.Contains(veinId);

        public bool TryGet(GameId veinId, out OreVeinState vein) => _veins.TryGet(veinId, out vein);

        /// <summary>The vein at a map place (STEP 047), or None.</summary>
        public GameId FindBySite(string siteKey)
        {
            for (int k = 0; k < _veins.Count; k++)
            {
                OreVeinState vein = _veins.At(k);
                if (string.Equals(vein.SiteKey, siteKey, StringComparison.Ordinal))
                {
                    return vein.Id;
                }
            }
            return GameId.None;
        }

        /// <summary>The vein a worker is assigned to, or None.</summary>
        public GameId FindVeinOf(GameId workerId)
        {
            for (int k = 0; k < _veins.Count; k++)
            {
                OreVeinState vein = _veins.At(k);
                if (vein.HasWorker(workerId))
                {
                    return vein.Id;
                }
            }
            return GameId.None;
        }

        /// <summary>The vein an excavator works (STEP 071), or None.</summary>
        public GameId FindVeinOfEquipment(GameId equipmentId)
        {
            if (!equipmentId.IsValid)
            {
                return GameId.None;
            }
            for (int k = 0; k < _veins.Count; k++)
            {
                OreVeinState vein = _veins.At(k);
                if (vein.EquipmentId == equipmentId)
                {
                    return vein.Id;
                }
            }
            return GameId.None;
        }

        /// <summary>Ore left in all veins, kg.</summary>
        public long TotalRemainingKilograms
        {
            get
            {
                long total = 0;
                for (int k = 0; k < _veins.Count; k++)
                {
                    OreVeinState vein = _veins.At(k);
                    total += vein.RemainingKilograms;
                }
                return total;
            }
        }

        // ---------- Changes ----------

        /// <summary>Creates a new vein from a valid card with its full reserve at a free map place.</summary>
        public bool TryCreateVein(OreVeinDefinition definition, string siteKey, out GameId veinId)
        {
            veinId = GameId.None;
            if (!VeinSite.IsValidKey(siteKey))
            {
                GameLog.Warning(LogCategory, "Vein not created: site key '" + siteKey + "' is invalid.");
                return false;
            }
            if (FindBySite(siteKey).IsValid)
            {
                GameLog.Warning(LogCategory, "Vein not created: site '" + siteKey + "' already has a vein.");
                return false;
            }
            if (definition == null)
            {
                GameLog.Warning(LogCategory, "Vein not created: no vein card.");
                return false;
            }
            List<string> errors = definition.Validate();
            if (errors.Count > 0)
            {
                GameLog.Warning(LogCategory, "Vein not created from '" + definition.name + "': " + string.Join(" ", errors));
                return false;
            }
            GameId id = _newVeinId();
            if (!id.IsValid || id.Kind != EntityKind.OreVein)
            {
                GameLog.Warning(LogCategory, "Vein not created: " + id + " is not an OreVein id.");
                return false;
            }
            long reserve = definition.TotalReserveKilograms;
            var vein = new OreVeinState(id, siteKey, definition, reserve, reserve, 0, false);
            if (!_veins.TryAdd(vein, out string error))
            {
                GameLog.Warning(LogCategory, "Vein not created: " + error);
                return false;
            }
            _ids.Add(id);
            veinId = id;
            Publish(vein, VeinChange.Created, 0, GameId.None);
            return true;
        }

        /// <summary>
        /// Takes up to <paramref name="requestKilograms"/> of ore. Gives less only when the vein has less left;
        /// taking the last ore makes the vein depleted. Refused when stopped or depleted.
        /// </summary>
        public VeinResult TryTakeOre(GameId veinId, long requestKilograms, out long takenKilograms)
        {
            return Take(veinId, requestKilograms, GameId.None, out takenKilograms);
        }

        // Takes ore; equipmentId = the excavator that dug it (None = miners), carried on the OreTaken event (STEP 071).
        private VeinResult Take(GameId veinId, long requestKilograms, GameId equipmentId, out long takenKilograms)
        {
            takenKilograms = 0;
            if (!_veins.TryGet(veinId, out OreVeinState vein))
            {
                return Refuse(VeinResult.UnknownVein, "take ore from", veinId);
            }
            if (requestKilograms <= 0 || !ResourceUnits.IsValidAmount(requestKilograms))
            {
                return Refuse(VeinResult.InvalidAmount, "take " + requestKilograms + " kg from", veinId);
            }
            if (vein.IsDepleted)
            {
                return VeinResult.Depleted;
            }
            if (vein.IsStopped)
            {
                return VeinResult.Stopped;
            }
            long taken = Math.Min(requestKilograms, vein.RemainingKilograms);
            vein.Take(taken);
            takenKilograms = taken;
            Publish(vein, VeinChange.OreTaken, taken, GameId.None, equipmentId);
            if (vein.IsDepleted)
            {
                GameLog.Info(LogCategory, vein.DisplayName + " (" + vein.Id + ") is depleted.");
                Publish(vein, VeinChange.Depleted, 0, GameId.None);
            }
            return VeinResult.Success;
        }

        /// <summary>
        /// Mines ore as a batch (STEP 050): takes up to <paramref name="requestKilograms"/> like <see cref="TryTakeOre"/> and returns
        /// it as an OreBatch with id <paramref name="batchId"/>, this vein as its source and its gold content
        /// (gold of produced-after minus produced-before, so all batches of a vein add up to its produced gold exactly).
        /// Refused (nothing taken) for an invalid batch id or the same reasons as TryTakeOre.
        /// </summary>
        public VeinResult TryMineOre(GameId veinId, long requestKilograms, GameId batchId, out OreBatch batch)
        {
            return TryMineOre(veinId, requestKilograms, batchId, GameId.None, out batch);
        }

        /// <summary>
        /// Mines a batch like <see cref="TryMineOre(GameId, long, GameId, out OreBatch)"/>, dug by <paramref name="equipmentId"/>
        /// (STEP 071): it must be the vein's excavator (None = miners). The OreTaken event names the excavator, so the ore is not
        /// credited to the miners.
        /// </summary>
        public VeinResult TryMineOre(GameId veinId, long requestKilograms, GameId batchId, GameId equipmentId, out OreBatch batch)
        {
            batch = default;
            if (!batchId.IsValid || batchId.Kind != EntityKind.OreBatch)
            {
                return Refuse(VeinResult.InvalidBatch, "mine a batch " + batchId + " from", veinId);
            }
            long goldBefore = _veins.TryGet(veinId, out OreVeinState vein) ? vein.ProducedGoldMilligrams : 0;
            if (equipmentId.IsValid && (vein == null || vein.EquipmentId != equipmentId))
            {
                return Refuse(vein == null ? VeinResult.UnknownVein : VeinResult.EquipmentNotAssigned, "mine with " + equipmentId + " at", veinId);
            }
            VeinResult result = Take(veinId, requestKilograms, equipmentId, out long taken);
            if (result != VeinResult.Success)
            {
                return result;
            }
            long gold = vein.ProducedGoldMilligrams - goldBefore;
            if (!OreBatch.TryCreate(batchId, taken, gold, veinId, out batch))
            {
                throw new InvalidOperationException("Mined ore from " + veinId + " could not become a batch (" + taken + " kg, " + gold + " mg).");
            }
            return VeinResult.Success;
        }

        /// <summary>Stops or resumes mining on a vein. Asking for the current state succeeds without an event.</summary>
        public VeinResult TrySetStopped(GameId veinId, bool stopped)
        {
            if (!_veins.TryGet(veinId, out OreVeinState vein))
            {
                return Refuse(VeinResult.UnknownVein, stopped ? "stop" : "resume", veinId);
            }
            if (vein.IsStopped == stopped)
            {
                return VeinResult.Success;
            }
            vein.SetStopped(stopped);
            Publish(vein, stopped ? VeinChange.Stopped : VeinChange.Resumed, 0, GameId.None);
            return VeinResult.Success;
        }

        /// <summary>
        /// Puts a worker on a vein. Refused when the vein is depleted or full, or the worker is already on any vein.
        /// (Full assignment with work spots comes in STEP 064.)
        /// </summary>
        public VeinResult TryAddWorker(GameId veinId, GameId workerId)
        {
            if (!_veins.TryGet(veinId, out OreVeinState vein))
            {
                return Refuse(VeinResult.UnknownVein, "add a worker to", veinId);
            }
            if (!workerId.IsValid || workerId.Kind != EntityKind.Worker)
            {
                return Refuse(VeinResult.InvalidWorker, "add " + workerId + " to", veinId);
            }
            if (FindVeinOf(workerId).IsValid)
            {
                return VeinResult.WorkerAlreadyAssigned;
            }
            if (vein.IsDepleted)
            {
                return VeinResult.Depleted;
            }
            if (!vein.HasFreeWorkerSlot)
            {
                return VeinResult.WorkersFull;
            }
            vein.AddWorker(workerId);
            Publish(vein, VeinChange.WorkerAdded, 0, workerId);
            return VeinResult.Success;
        }

        /// <summary>Takes a worker off a vein (also allowed when the vein is stopped or depleted).</summary>
        public VeinResult TryRemoveWorker(GameId veinId, GameId workerId)
        {
            if (!_veins.TryGet(veinId, out OreVeinState vein))
            {
                return Refuse(VeinResult.UnknownVein, "remove a worker from", veinId);
            }
            if (!vein.RemoveWorker(workerId))
            {
                return VeinResult.WorkerNotAssigned;
            }
            Publish(vein, VeinChange.WorkerRemoved, 0, workerId);
            return VeinResult.Success;
        }

        /// <summary>
        /// Puts an excavator on a vein (STEP 071, developer decision: one per vein, beside the miners — it takes no miner spot).
        /// Refused when the vein is depleted or already has one, or the machine already works a vein.
        /// </summary>
        public VeinResult TryAddEquipment(GameId veinId, GameId equipmentId)
        {
            if (!_veins.TryGet(veinId, out OreVeinState vein))
            {
                return Refuse(VeinResult.UnknownVein, "add equipment to", veinId);
            }
            if (!equipmentId.IsValid || equipmentId.Kind != EntityKind.Equipment)
            {
                return Refuse(VeinResult.InvalidEquipment, "add " + equipmentId + " to", veinId);
            }
            if (FindVeinOfEquipment(equipmentId).IsValid)
            {
                return VeinResult.EquipmentAlreadyAssigned;
            }
            if (vein.IsDepleted)
            {
                return VeinResult.Depleted;
            }
            if (vein.HasEquipment)
            {
                return VeinResult.EquipmentFull;
            }
            vein.SetEquipment(equipmentId);
            Publish(vein, VeinChange.EquipmentAdded, 0, GameId.None, equipmentId);
            return VeinResult.Success;
        }

        /// <summary>Takes the excavator off a vein (also allowed when the vein is stopped or depleted).</summary>
        public VeinResult TryRemoveEquipment(GameId veinId, GameId equipmentId)
        {
            if (!_veins.TryGet(veinId, out OreVeinState vein))
            {
                return Refuse(VeinResult.UnknownVein, "remove equipment from", veinId);
            }
            if (!equipmentId.IsValid || vein.EquipmentId != equipmentId)
            {
                return VeinResult.EquipmentNotAssigned;
            }
            vein.SetEquipment(GameId.None);
            Publish(vein, VeinChange.EquipmentRemoved, 0, GameId.None, equipmentId);
            return VeinResult.Success;
        }

        private VeinResult Refuse(VeinResult result, string action, GameId veinId)
        {
            GameLog.Warning(LogCategory, "Refused to " + action + " " + veinId + ": " + result + ".");
            return result;
        }

        private void Publish(OreVeinState vein, VeinChange change, long amount, GameId workerId, GameId equipmentId = default)
        {
            _events?.Publish(new VeinChangedEvent(vein.Id, change, amount, vein.RemainingKilograms, vein.ProducedKilograms,
                vein.WorkerCount, workerId, equipmentId));
        }

        // ---------- Saving (ISaveable) ----------

        public string CaptureJson()
        {
            var data = new OreVeinsSaveData();
            foreach (GameId id in _ids)
            {
                _veins.TryGet(id, out OreVeinState vein);
                var saved = new VeinSaveData
                {
                    id = id.Value,
                    site = vein.SiteKey,
                    definitionId = vein.DefinitionId,
                    initialReserve = vein.InitialReserveKilograms,
                    remaining = vein.RemainingKilograms,
                    produced = vein.ProducedKilograms,
                    stopped = vein.IsStopped,
                    equipment = vein.EquipmentId.Value,
                };
                foreach (GameId worker in vein.WorkerIds)
                {
                    saved.workers.Add(worker.Value);
                }
                data.veins.Add(saved);
            }
            return JsonUtility.ToJson(data);
        }

        public bool TryValidateJson(string json, int version, out string error)
        {
            return TryParse(json, version, out _, out error);
        }

        public void RestoreJson(string json, int version)
        {
            if (!TryParse(json, version, out OreVeinsSaveData data, out string error))
            {
                throw new InvalidOperationException("RestoreJson called with invalid data: " + error);
            }
            Clear();
            foreach (VeinSaveData saved in data.veins)
            {
                var vein = new OreVeinState(new GameId(EntityKind.OreVein, saved.id), saved.site, _findDefinition(saved.definitionId),
                    saved.initialReserve, saved.remaining, saved.produced, saved.stopped);
                foreach (long worker in saved.workers)
                {
                    vein.AddWorker(new GameId(EntityKind.Worker, worker));
                }
                if (saved.equipment > 0)
                {
                    vein.SetEquipment(new GameId(EntityKind.Equipment, saved.equipment));
                }
                _veins.TryAdd(vein, out _);
                _ids.Add(vein.Id);
            }
        }

        public void ResetToNewGame()
        {
            Clear();
            foreach (VeinSite site in _newGameVeins)
            {
                if (site == null || !TryCreateVein(site.Definition, site.SiteKey, out _))
                {
                    throw new InvalidOperationException("Could not create new-game vein at site '" + (site != null ? site.SiteKey : "null") + "'.");
                }
            }
        }

        // The registry never reuses removed ids, so start a fresh one instead of removing.
        private void Clear()
        {
            _ids.Clear();
            _veins = new EntityRegistry<OreVeinState>(EntityKind.OreVein);
        }

        private bool TryParse(string json, int version, out OreVeinsSaveData data, out string error)
        {
            data = null;
            if (version != 1 && version != SaveDataVersion)
            {
                error = "Unsupported vein data version " + version + " (this game reads 1 and " + SaveDataVersion + ").";
                return false;
            }
            if (string.IsNullOrWhiteSpace(json))
            {
                error = "Vein data is empty.";
                return false;
            }
            try
            {
                data = JsonUtility.FromJson<OreVeinsSaveData>(json);
            }
            catch (ArgumentException e)
            {
                error = "Vein data is not valid JSON: " + e.Message;
                return false;
            }
            if (data == null)
            {
                error = "Vein data is missing.";
                return false;
            }
            data.veins = data.veins ?? new List<VeinSaveData>();
            var veinIds = new HashSet<long>();
            var workerIds = new HashSet<long>();
            var equipmentIds = new HashSet<long>();
            var sites = new HashSet<string>(StringComparer.Ordinal);
            foreach (VeinSaveData v in data.veins)
            {
                if (v == null)
                {
                    error = "A vein entry is empty.";
                    return false;
                }
                if (v.id <= 0 || !veinIds.Add(v.id))
                {
                    error = "Vein id " + v.id + " is invalid or used twice.";
                    return false;
                }
                if (!VeinSite.IsValidKey(v.site) || !sites.Add(v.site))
                {
                    error = "Vein " + v.id + " site '" + v.site + "' is invalid or used twice.";
                    return false;
                }
                if (_findDefinition(v.definitionId) == null)
                {
                    error = "Vein " + v.id + " uses an unknown vein card '" + v.definitionId + "'.";
                    return false;
                }
                if (!ResourceUnits.IsValidAmount(v.initialReserve) || !ResourceUnits.IsValidAmount(v.remaining)
                    || !ResourceUnits.IsValidAmount(v.produced) || v.remaining + v.produced != v.initialReserve)
                {
                    error = "Vein " + v.id + " amounts do not add up (remaining " + v.remaining + " + produced " + v.produced
                        + " must equal " + v.initialReserve + ", none negative).";
                    return false;
                }
                if (version == 1)
                {
                    v.equipment = 0; // version 1 had no excavators
                }
                if (v.equipment < 0 || (v.equipment > 0 && !equipmentIds.Add(v.equipment)))
                {
                    error = "Equipment id " + v.equipment + " on vein " + v.id + " is invalid or on two veins.";
                    return false;
                }
                v.workers = v.workers ?? new List<long>();
                foreach (long w in v.workers)
                {
                    if (w <= 0 || !workerIds.Add(w))
                    {
                        error = "Worker id " + w + " on vein " + v.id + " is invalid or on two veins.";
                        return false;
                    }
                }
            }
            error = null;
            return true;
        }
    }
}
