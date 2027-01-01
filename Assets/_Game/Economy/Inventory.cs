using System;
using System.Collections.Generic;
using GoldMineFrontier.Core;
using UnityEngine;

namespace GoldMineFrontier.Economy
{
    /// <summary>
    /// All resource stock in the mine — the ONLY place stock changes (STEP 042, rule 33). Pure C#, fully testable.
    /// Stock lives in storages (gold vault, ore storage, fuel tank ...), each with a capacity PER resource
    /// (developer decision: not shared). Amounts are whole base units (kg, mg, mL; STEP 041).
    /// Every change needs a Transaction id, a positive amount and a reason; a transaction id is applied at most once.
    /// Adding more than the free space is refused as a whole (developer decision "all or nothing"): callers ask
    /// <see cref="GetFreeSpace"/> and add only what fits. Stock never goes below 0 or above capacity.
    /// A failed change leaves everything as it was. After every successful change an InventoryChangedEvent is published.
    /// Moving stock between storages is one all-or-nothing transaction (<see cref="TryTransfer"/>, STEP 043).
    /// STEP 050: ore (raw and crushed) also has a gold content per storage — one mixed pile (developer decision).
    /// Mined ore enters with <see cref="TryAddOre"/> (an OreBatch); any ore leaving takes its weight share of the gold
    /// (rounded down, the rest stays), so moving and mixing never create or lose gold.
    /// Saves as section "economy.inventory".
    /// (중앙 재고:재고가 바뀌는 유일한 곳. 저장소별·자원별 용량, 거래 번호 필수, 넘치면 전부 거절, 음수·초과 없음)
    /// </summary>
    public sealed class Inventory : ISaveable
    {
        /// <summary>How many processed transaction ids are remembered (same rule as the wallet).</summary>
        public const int RememberedTransactions = 4096;

        private const string LogCategory = "Inventory";

        private readonly EventBus _events;
        private readonly List<StorageSetup> _newGameStorages;
        private readonly Func<GameId> _newStorageId;
        private readonly List<Storage> _storages = new List<Storage>();
        private readonly Dictionary<GameId, Storage> _byId = new Dictionary<GameId, Storage>();
        private readonly TransactionLog _transactions = new TransactionLog(RememberedTransactions);

        /// <param name="events">Bus for InventoryChangedEvent (null = no events).</param>
        /// <param name="newGameStorages">Storages a new game starts with (validated here).</param>
        /// <param name="newStorageId">Issues a new Storage id (IdGenerator in the game, a counter in tests).</param>
        public Inventory(EventBus events, IEnumerable<StorageSetup> newGameStorages, Func<GameId> newStorageId)
        {
            _events = events;
            _newStorageId = newStorageId ?? throw new ArgumentNullException(nameof(newStorageId));
            _newGameStorages = new List<StorageSetup>(newGameStorages ?? new StorageSetup[0]);
            foreach (StorageSetup setup in _newGameStorages)
            {
                if (setup == null)
                {
                    throw new ArgumentException("A new-game storage setup is missing.", nameof(newGameStorages));
                }
                List<string> errors = setup.Validate();
                if (errors.Count > 0)
                {
                    throw new ArgumentException(string.Join(" ", errors), nameof(newGameStorages));
                }
            }
            ResetToNewGame();
        }

        public string SaveKey => "economy.inventory";

        /// <summary>Version 2 (STEP 050) adds the gold content of ore; version 1 data loads with no gold.</summary>
        public int SaveDataVersion => 2;

        /// <summary>Storage ids in creation order.</summary>
        public IReadOnlyList<GameId> StorageIds
        {
            get
            {
                var ids = new List<GameId>(_storages.Count);
                foreach (Storage s in _storages)
                {
                    ids.Add(s.Id);
                }
                return ids;
            }
        }

        public int StorageCount => _storages.Count;

        /// <summary>The storage id at <paramref name="index"/> (0..<see cref="StorageCount"/>-1, creation order) — STEP 130: for the
        /// lookups done every frame, which should not copy <see cref="StorageIds"/>.</summary>
        public GameId StorageIdAt(int index) => _storages[index].Id;

        /// <summary>Number of processed transaction ids currently remembered.</summary>
        public int RememberedCount => _transactions.Count;

        /// <summary>True for the resource kinds the inventory can hold (RawOre, CrushedOre, Gold, Fuel).</summary>
        public static bool IsKnownResource(ResourceType type) => type >= ResourceType.RawOre && type <= ResourceType.Fuel;

        /// <summary>True for ore (raw and crushed): these stocks also track gold content (STEP 050).</summary>
        public static bool IsOre(ResourceType type) => type == ResourceType.RawOre || type == ResourceType.CrushedOre;

        public bool HasStorage(GameId storageId) => _byId.ContainsKey(storageId);

        /// <summary>Storage name, or null if there is no such storage.</summary>
        public string GetName(GameId storageId) => _byId.TryGetValue(storageId, out Storage s) ? s.Name : null;

        /// <summary>True if that storage can hold this resource.</summary>
        public bool Holds(GameId storageId, ResourceType type) => _byId.TryGetValue(storageId, out Storage s) && s.Capacity.ContainsKey(type);

        /// <summary>Resources that storage holds (empty if unknown).</summary>
        public IReadOnlyList<ResourceType> ResourcesOf(GameId storageId) =>
            _byId.TryGetValue(storageId, out Storage s) ? s.Order : (IReadOnlyList<ResourceType>)new ResourceType[0];

        /// <summary>Amount in base units (0 if the storage or resource is unknown).</summary>
        public long GetAmount(GameId storageId, ResourceType type) =>
            _byId.TryGetValue(storageId, out Storage s) && s.Amount.TryGetValue(type, out long a) ? a : 0;

        /// <summary>Capacity in base units (0 if the storage does not hold it).</summary>
        public long GetCapacity(GameId storageId, ResourceType type) =>
            _byId.TryGetValue(storageId, out Storage s) && s.Capacity.TryGetValue(type, out long c) ? c : 0;

        /// <summary>How much more fits (capacity − amount). Add at most this much.</summary>
        public long GetFreeSpace(GameId storageId, ResourceType type) => GetCapacity(storageId, type) - GetAmount(storageId, type);

        /// <summary>Gold content (mg) of the ore of this type in a storage (0 if unknown or not ore).</summary>
        public long GetOreGold(GameId storageId, ResourceType type) =>
            _byId.TryGetValue(storageId, out Storage s) && s.Gold.TryGetValue(type, out long g) ? g : 0;

        /// <summary>Average grade of the ore pile in a storage (from its content, rounded down; Zero when empty).</summary>
        public OreGrade GetOreGrade(GameId storageId, ResourceType type) =>
            OreGrade.TryFromContent(GetAmount(storageId, type), GetOreGold(storageId, type), out OreGrade grade) ? grade : OreGrade.Zero;

        /// <summary>Gold content (mg) of all ore of this type in all storages.</summary>
        public long TotalOreGold(ResourceType type)
        {
            long total = 0;
            foreach (Storage s in _storages)
            {
                if (s.Gold.TryGetValue(type, out long g))
                {
                    total += g;
                }
            }
            return total;
        }

        /// <summary>Total of one resource in all storages (e.g. gold for the HUD).</summary>
        public long TotalAmount(ResourceType type)
        {
            long total = 0;
            foreach (Storage s in _storages)
            {
                if (s.Amount.TryGetValue(type, out long a))
                {
                    total += a; // each ≤ 10^15; thousands of storages still fit in a long
                }
            }
            return total;
        }

        /// <summary>Total capacity of one resource in all storages.</summary>
        public long TotalCapacity(ResourceType type)
        {
            long total = 0;
            foreach (Storage s in _storages)
            {
                if (s.Capacity.TryGetValue(type, out long c))
                {
                    total += c;
                }
            }
            return total;
        }

        /// <summary>
        /// STEP 073: total of one resource, leaving out the storages <paramref name="skip"/> names (the top bar leaves out machine
        /// tanks and truck beds — developer decision).
        /// </summary>
        public long TotalAmount(ResourceType type, Func<GameId, bool> skip)
        {
            long total = 0;
            foreach (Storage s in _storages)
            {
                if ((skip == null || !skip(s.Id)) && s.Amount.TryGetValue(type, out long a))
                {
                    total += a;
                }
            }
            return total;
        }

        /// <summary>STEP 073: total capacity of one resource, leaving out the storages <paramref name="skip"/> names.</summary>
        public long TotalCapacity(ResourceType type, Func<GameId, bool> skip)
        {
            long total = 0;
            foreach (Storage s in _storages)
            {
                if ((skip == null || !skip(s.Id)) && s.Capacity.TryGetValue(type, out long c))
                {
                    total += c;
                }
            }
            return total;
        }

        /// <summary>True if this transaction was already applied (or is too old to accept).</summary>
        public bool IsProcessed(GameId transactionId) => _transactions.Contains(transactionId.Value);

        /// <summary>
        /// Creates a storage from a setup (new game, or a newly built storage building later).
        /// False (nothing created) if the setup is invalid.
        /// </summary>
        public bool TryCreateStorage(StorageSetup setup, out GameId storageId)
        {
            storageId = GameId.None;
            if (setup == null)
            {
                return false;
            }
            List<string> errors = setup.Validate();
            if (errors.Count > 0)
            {
                GameLog.Warning(LogCategory, "Storage not created: " + string.Join(" ", errors));
                return false;
            }
            GameId id = _newStorageId();
            if (!id.IsValid || id.Kind != EntityKind.Storage || _byId.ContainsKey(id))
            {
                GameLog.Warning(LogCategory, "Storage not created: id " + id + " is not a new Storage id.");
                return false;
            }
            var storage = new Storage(id, setup.Name);
            foreach (ResourceType type in setup.Resources)
            {
                storage.Add(type, setup.CapacityOf(type), setup.StartingAmountOf(type));
            }
            _storages.Add(storage);
            _byId.Add(id, storage);
            storageId = id;
            return true;
        }

        /// <summary>
        /// Adds stock. Refused as a whole (nothing added) if it does not all fit.
        /// For ore this adds ore WITHOUT gold — mined ore must use <see cref="TryAddOre"/>.
        /// </summary>
        public InventoryResult TryAdd(GameId transactionId, GameId storageId, ResourceType type, long amount, string reason)
        {
            InventoryResult check = Check(transactionId, storageId, type, amount, reason, out Storage storage);
            if (check != InventoryResult.Success)
            {
                return Report(check, "add", transactionId, storageId, type, amount, reason);
            }
            long old = storage.Amount[type];
            if (!ResourceUnits.TryAdd(old, amount, out long updated) || updated > storage.Capacity[type])
            {
                return Report(InventoryResult.NotEnoughSpace, "add", transactionId, storageId, type, amount, reason);
            }
            Apply(transactionId, storage, type, old, updated, GetGold(storage, type), reason);
            return InventoryResult.Success;
        }

        /// <summary>Takes stock. Refused (nothing taken) if there is not enough. Ore takes its weight share of the gold with it.</summary>
        public InventoryResult TryRemove(GameId transactionId, GameId storageId, ResourceType type, long amount, string reason)
        {
            InventoryResult check = Check(transactionId, storageId, type, amount, reason, out Storage storage);
            if (check != InventoryResult.Success)
            {
                return Report(check, "remove", transactionId, storageId, type, amount, reason);
            }
            long old = storage.Amount[type];
            if (!ResourceUnits.TrySubtract(old, amount, out long updated))
            {
                return Report(InventoryResult.NotEnoughStock, "remove", transactionId, storageId, type, amount, reason);
            }
            long gold = GetGold(storage, type);
            Apply(transactionId, storage, type, old, updated, gold - OreBatch.GoldShare(old, gold, amount), reason);
            return InventoryResult.Success;
        }

        /// <summary>
        /// How much of <paramref name="requested"/> can move right now from one storage to another (STEP 043):
        /// the smallest of the request, the source stock and the destination's free space. 0 if the move is impossible
        /// (unknown storage, same storage, resource not held, invalid request). Callers move exactly this much.
        /// </summary>
        public long GetMovableAmount(GameId fromStorageId, GameId toStorageId, ResourceType type, long requested)
        {
            if (requested <= 0 || fromStorageId == toStorageId
                || !_byId.TryGetValue(fromStorageId, out Storage from) || !_byId.TryGetValue(toStorageId, out Storage to)
                || !from.Capacity.ContainsKey(type) || !to.Capacity.ContainsKey(type))
            {
                return 0;
            }
            long free = to.Capacity[type] - to.Amount[type];
            return Math.Min(requested, Math.Min(from.Amount[type], free));
        }

        /// <summary>
        /// Moves stock between two storages as ONE transaction (STEP 043): both sides change together or neither does,
        /// so the total never changes. Refused as a whole if the source has too little (NotEnoughStock) or the
        /// destination has too little room (NotEnoughSpace) — use <see cref="GetMovableAmount"/> first.
        /// On success two InventoryChangedEvents (source, then destination) carry the same transaction id,
        /// published only after both amounts are final.
        /// </summary>
        public InventoryResult TryTransfer(GameId transactionId, GameId fromStorageId, GameId toStorageId, ResourceType type,
            long amount, string reason)
        {
            InventoryResult check = Check(transactionId, fromStorageId, type, amount, reason, out Storage from);
            if (check == InventoryResult.Success)
            {
                check = Check(transactionId, toStorageId, type, amount, reason, out _);
            }
            if (check == InventoryResult.Success && fromStorageId == toStorageId)
            {
                check = InventoryResult.SameStorage;
            }
            if (check != InventoryResult.Success)
            {
                return ReportTransfer(check, transactionId, fromStorageId, toStorageId, type, amount, reason);
            }
            Storage to = _byId[toStorageId];

            // Work out both new amounts first; change nothing unless both are allowed.
            long fromOld = from.Amount[type];
            long toOld = to.Amount[type];
            if (!ResourceUnits.TrySubtract(fromOld, amount, out long fromNew))
            {
                return ReportTransfer(InventoryResult.NotEnoughStock, transactionId, fromStorageId, toStorageId, type, amount, reason);
            }
            if (!ResourceUnits.TryAdd(toOld, amount, out long toNew) || toNew > to.Capacity[type])
            {
                return ReportTransfer(InventoryResult.NotEnoughSpace, transactionId, fromStorageId, toStorageId, type, amount, reason);
            }

            // Ore: the moved weight takes its share of the gold (rounded down; the rest stays) — gold total unchanged.
            long goldMoved = OreBatch.GoldShare(fromOld, GetGold(from, type), amount);

            _transactions.Remember(transactionId.Value);
            from.Amount[type] = fromNew;
            to.Amount[type] = toNew;
            if (IsOre(type))
            {
                from.Gold[type] -= goldMoved;
                to.Gold[type] += goldMoved;
            }
            if (_events != null)
            {
                string key = ResourceUnits.Key(type);
                _events.Publish(new InventoryChangedEvent(from.Id, key, fromOld, fromNew, transactionId, reason));
                _events.Publish(new InventoryChangedEvent(to.Id, key, toOld, toNew, transactionId, reason));
            }
            return InventoryResult.Success;
        }

        /// <summary>
        /// Adds a batch of ore with its gold content to a storage's ore pile (STEP 050, e.g. mined ore).
        /// Refused as a whole if it does not all fit (NotEnoughSpace), the batch is invalid (InvalidBatch)
        /// or the resource is not ore (NotOre). The batch id is not kept: inside a storage ore is one mixed pile.
        /// </summary>
        public InventoryResult TryAddOre(GameId transactionId, GameId storageId, ResourceType type, OreBatch batch, string reason)
        {
            long kg = batch.Kilograms;
            InventoryResult check = !IsOre(type) ? InventoryResult.NotOre
                : !batch.IsValid || !OreBatch.IsValidContent(batch.Kilograms, batch.GoldMilligrams) ? InventoryResult.InvalidBatch
                : Check(transactionId, storageId, type, kg, reason, out _);
            if (check != InventoryResult.Success)
            {
                return Report(check, "add ore batch " + batch.Id + " to", transactionId, storageId, type, kg, reason);
            }
            Storage storage = _byId[storageId];
            long old = storage.Amount[type];
            if (!ResourceUnits.TryAdd(old, kg, out long updated) || updated > storage.Capacity[type]
                || !ResourceUnits.TryAdd(storage.Gold[type], batch.GoldMilligrams, out long gold))
            {
                return Report(InventoryResult.NotEnoughSpace, "add ore batch " + batch.Id + " to", transactionId, storageId, type, kg, reason);
            }
            Apply(transactionId, storage, type, old, updated, gold, reason);
            return InventoryResult.Success;
        }

        /// <summary>
        /// Takes <paramref name="kilograms"/> of ore from a storage's pile as a new batch with <paramref name="batchId"/> (STEP 050):
        /// it carries its weight share of the pile's gold (rounded down, the rest stays). Its source is None (the pile is mixed).
        /// Refused (nothing taken) if there is not enough ore, the id is not an OreBatch id, or the resource is not ore.
        /// </summary>
        public InventoryResult TryRemoveOre(GameId transactionId, GameId storageId, ResourceType type, long kilograms, GameId batchId,
            string reason, out OreBatch removed)
        {
            removed = default;
            InventoryResult check = !IsOre(type) ? InventoryResult.NotOre
                : !batchId.IsValid || batchId.Kind != EntityKind.OreBatch ? InventoryResult.InvalidBatch
                : Check(transactionId, storageId, type, kilograms, reason, out _);
            if (check != InventoryResult.Success)
            {
                return Report(check, "take ore batch from", transactionId, storageId, type, kilograms, reason);
            }
            Storage storage = _byId[storageId];
            long old = storage.Amount[type];
            if (!ResourceUnits.TrySubtract(old, kilograms, out long updated))
            {
                return Report(InventoryResult.NotEnoughStock, "take ore batch from", transactionId, storageId, type, kilograms, reason);
            }
            long goldTaken = OreBatch.GoldShare(old, storage.Gold[type], kilograms);
            if (!OreBatch.TryCreate(batchId, kilograms, goldTaken, GameId.None, out removed))
            {
                return Report(InventoryResult.InvalidBatch, "take ore batch from", transactionId, storageId, type, kilograms, reason);
            }
            Apply(transactionId, storage, type, old, updated, storage.Gold[type] - goldTaken, reason);
            return InventoryResult.Success;
        }

        /// <summary>
        /// Turns <paramref name="kilograms"/> of one ore type into another inside ONE storage as one transaction (STEP 083, e.g. the
        /// crusher turning raw ore into crushed ore): the weight and its share of the gold leave the <paramref name="from"/> pile and join
        /// the <paramref name="to"/> pile together, or nothing changes. Refused if either type is not ore (NotOre), the types are the same
        /// (SameStorage), the storage lacks either pile, there is too little ore (NotEnoughStock) or too little room (NotEnoughSpace).
        /// Two InventoryChangedEvents (from, then to) carry the same transaction id.
        /// </summary>
        public InventoryResult TryConvertOre(GameId transactionId, GameId storageId, ResourceType from, ResourceType to, long kilograms,
            string reason)
        {
            InventoryResult check = !IsOre(from) || !IsOre(to) ? InventoryResult.NotOre
                : Check(transactionId, storageId, from, kilograms, reason, out _);
            if (check == InventoryResult.Success)
            {
                check = Check(transactionId, storageId, to, kilograms, reason, out _);
            }
            if (check == InventoryResult.Success && from == to)
            {
                check = InventoryResult.SameStorage;
            }
            if (check != InventoryResult.Success)
            {
                return Report(check, "convert " + ResourceUnits.Key(from) + " to " + ResourceUnits.Key(to) + " in", transactionId, storageId, from, kilograms, reason);
            }
            Storage storage = _byId[storageId];
            long fromOld = storage.Amount[from];
            long toOld = storage.Amount[to];
            if (!ResourceUnits.TrySubtract(fromOld, kilograms, out long fromNew))
            {
                return InventoryResult.NotEnoughStock;
            }
            if (!ResourceUnits.TryAdd(toOld, kilograms, out long toNew) || toNew > storage.Capacity[to])
            {
                return InventoryResult.NotEnoughSpace;
            }
            long goldMoved = OreBatch.GoldShare(fromOld, GetGold(storage, from), kilograms);
            _transactions.Remember(transactionId.Value);
            storage.Amount[from] = fromNew;
            storage.Amount[to] = toNew;
            storage.Gold[from] -= goldMoved; // emptying the pile moves all of its gold (GoldShare)
            storage.Gold[to] += goldMoved;
            if (_events != null)
            {
                _events.Publish(new InventoryChangedEvent(storage.Id, ResourceUnits.Key(from), fromOld, fromNew, transactionId, reason));
                _events.Publish(new InventoryChangedEvent(storage.Id, ResourceUnits.Key(to), toOld, toNew, transactionId, reason));
            }
            return InventoryResult.Success;
        }

        /// <summary>
        /// Gold extraction as ONE transaction (STEP 084): takes <paramref name="kilograms"/> of ore from <paramref name="oreStorageId"/>
        /// (with its weight share of the pile's gold) and puts <paramref name="goldMilligrams"/> of that gold into
        /// <paramref name="goldStorageId"/>; the rest of the share leaves with the tailings. Both change or neither does. Refused if the
        /// resource is not ore (NotOre), the gold is more than the ore's share or negative (InvalidBatch), there is too little ore
        /// (NotEnoughStock) or too little room for the gold (NotEnoughSpace). <paramref name="goldMilligrams"/> may be 0 (ore without gold).
        /// </summary>
        public InventoryResult TryExtractGold(GameId transactionId, GameId oreStorageId, ResourceType oreType, long kilograms,
            GameId goldStorageId, long goldMilligrams, string reason)
        {
            InventoryResult check = !IsOre(oreType) ? InventoryResult.NotOre
                : Check(transactionId, oreStorageId, oreType, kilograms, reason, out _);
            if (check == InventoryResult.Success)
            {
                // The gold side is checked with 1 so a 0 mg extraction is allowed; the real amount is checked below.
                check = Check(transactionId, goldStorageId, ResourceType.Gold, 1, reason, out _);
            }
            if (check != InventoryResult.Success)
            {
                return Report(check, "extract gold from", transactionId, oreStorageId, oreType, kilograms, reason);
            }
            Storage ore = _byId[oreStorageId];
            Storage vault = _byId[goldStorageId];
            long oreOld = ore.Amount[oreType];
            if (!ResourceUnits.TrySubtract(oreOld, kilograms, out long oreNew))
            {
                return InventoryResult.NotEnoughStock;
            }
            long share = OreBatch.GoldShare(oreOld, GetGold(ore, oreType), kilograms);
            if (goldMilligrams < 0 || goldMilligrams > share)
            {
                return Report(InventoryResult.InvalidBatch, "extract " + goldMilligrams + " mg gold (share " + share + ") from",
                    transactionId, oreStorageId, oreType, kilograms, reason);
            }
            long goldOld = vault.Amount[ResourceType.Gold];
            if (!ResourceUnits.TryAdd(goldOld, goldMilligrams, out long goldNew) || goldNew > vault.Capacity[ResourceType.Gold])
            {
                return InventoryResult.NotEnoughSpace;
            }
            _transactions.Remember(transactionId.Value);
            ore.Amount[oreType] = oreNew;
            ore.Gold[oreType] -= share; // emptying the pile takes all of its gold (GoldShare)
            vault.Amount[ResourceType.Gold] = goldNew;
            if (_events != null)
            {
                _events.Publish(new InventoryChangedEvent(ore.Id, ResourceUnits.Key(oreType), oreOld, oreNew, transactionId, reason));
                if (goldNew != goldOld)
                {
                    _events.Publish(new InventoryChangedEvent(vault.Id, ResourceUnits.Key(ResourceType.Gold), goldOld, goldNew, transactionId, reason));
                }
            }
            return InventoryResult.Success;
        }

        /// <summary>
        /// Gives an existing storage an empty pile of <paramref name="type"/> with <paramref name="capacity"/> (STEP 083: the crusher
        /// output of a save from before it existed). False (nothing changed) if the storage is unknown, already holds the type, or the
        /// type or capacity is invalid.
        /// </summary>
        public bool TryAddEmptyResource(GameId storageId, ResourceType type, long capacity)
        {
            if (!_byId.TryGetValue(storageId, out Storage storage) || !IsKnownResource(type) || storage.Capacity.ContainsKey(type)
                || capacity <= 0 || !ResourceUnits.IsValidAmount(capacity))
            {
                return false;
            }
            storage.Add(type, capacity, 0);
            return true;
        }

        /// <summary>
        /// Changes how much of <paramref name="type"/> a storage can hold (STEP 097 upgrades). False (nothing changed) if the storage is
        /// unknown, does not hold the type, the capacity is invalid, or it would be less than what is stored now.
        /// </summary>
        public bool TrySetCapacity(GameId storageId, ResourceType type, long capacity)
        {
            if (!_byId.TryGetValue(storageId, out Storage storage) || !storage.Capacity.ContainsKey(type) || capacity <= 0
                || !ResourceUnits.IsValidAmount(capacity) || capacity < storage.Amount[type])
            {
                return false;
            }
            if (storage.Capacity[type] != capacity)
            {
                GameLog.Info(LogCategory, storage.Name + " can now hold " + capacity + " " + ResourceUnits.Key(type) + " (was " + storage.Capacity[type] + ").");
                storage.Capacity[type] = capacity;
            }
            return true;
        }

        private static long GetGold(Storage storage, ResourceType type) => storage.Gold.TryGetValue(type, out long g) ? g : 0;

        private InventoryResult ReportTransfer(InventoryResult result, GameId transactionId, GameId fromStorageId, GameId toStorageId,
            ResourceType type, long amount, string reason)
        {
            if (result != InventoryResult.NotEnoughStock && result != InventoryResult.NotEnoughSpace)
            {
                GameLog.Warning(LogCategory, "Refused to move " + amount + " " + ResourceUnits.Key(type) + " from " + fromStorageId
                    + " to " + toStorageId + " (" + reason + ", " + transactionId + "): " + result + ".");
            }
            return result;
        }

        private InventoryResult Check(GameId transactionId, GameId storageId, ResourceType type, long amount, string reason, out Storage storage)
        {
            storage = null;
            if (!transactionId.IsValid || transactionId.Kind != EntityKind.Transaction)
            {
                return InventoryResult.InvalidTransactionId;
            }
            if (string.IsNullOrWhiteSpace(reason))
            {
                return InventoryResult.MissingReason;
            }
            if (amount <= 0 || amount > ResourceUnits.MaxAmount)
            {
                return InventoryResult.InvalidAmount;
            }
            if (!_byId.TryGetValue(storageId, out storage))
            {
                return InventoryResult.UnknownStorage;
            }
            if (!storage.Capacity.ContainsKey(type))
            {
                return InventoryResult.ResourceNotStored;
            }
            if (_transactions.Contains(transactionId.Value))
            {
                return InventoryResult.DuplicateTransaction;
            }
            return InventoryResult.Success;
        }

        private void Apply(GameId transactionId, Storage storage, ResourceType type, long old, long updated, long gold, string reason)
        {
            _transactions.Remember(transactionId.Value);
            storage.Amount[type] = updated;
            if (IsOre(type))
            {
                storage.Gold[type] = updated == 0 ? 0 : gold; // an empty pile holds no gold
            }
            // After the change is final, so listeners read the new amount.
            _events?.Publish(new InventoryChangedEvent(storage.Id, ResourceUnits.Key(type), old, updated, transactionId, reason));
        }

        private InventoryResult Report(InventoryResult result, string action, GameId transactionId, GameId storageId,
            ResourceType type, long amount, string reason)
        {
            // Not enough stock / space is a normal game situation; everything else points to a bug in the caller.
            if (result != InventoryResult.NotEnoughStock && result != InventoryResult.NotEnoughSpace)
            {
                GameLog.Warning(LogCategory, "Refused to " + action + " " + amount + " " + ResourceUnits.Key(type) + " in " + storageId
                    + " (" + reason + ", " + transactionId + "): " + result + ".");
            }
            return result;
        }

        // ---------- Saving (ISaveable) ----------

        public InventorySaveData CaptureState()
        {
            var data = new InventorySaveData
            {
                recentTransactions = _transactions.ToList(),
                forgottenUpTo = _transactions.ForgottenUpTo,
            };
            foreach (Storage s in _storages)
            {
                var saved = new StorageSaveData { id = s.Id.Value, name = s.Name };
                foreach (ResourceType type in s.Order)
                {
                    saved.stocks.Add(new StockSaveData { resource = (int)type, capacity = s.Capacity[type], amount = s.Amount[type], gold = GetGold(s, type) });
                }
                data.storages.Add(saved);
            }
            return data;
        }

        public string CaptureJson() => JsonUtility.ToJson(CaptureState());

        public bool TryValidateJson(string json, int version, out string error)
        {
            return TryParse(json, version, out _, out error);
        }

        public void RestoreJson(string json, int version)
        {
            if (!TryParse(json, version, out InventorySaveData data, out string error))
            {
                throw new InvalidOperationException("RestoreJson called with invalid data: " + error);
            }
            _storages.Clear();
            _byId.Clear();
            foreach (StorageSaveData saved in data.storages)
            {
                var storage = new Storage(new GameId(EntityKind.Storage, saved.id), saved.name);
                foreach (StockSaveData stock in saved.stocks)
                {
                    storage.Add((ResourceType)stock.resource, stock.capacity, stock.amount);
                    if (IsOre((ResourceType)stock.resource))
                    {
                        storage.Gold[(ResourceType)stock.resource] = stock.gold;
                    }
                }
                _storages.Add(storage);
                _byId.Add(storage.Id, storage);
            }
            _transactions.Restore(data.recentTransactions, data.forgottenUpTo);
        }

        public void ResetToNewGame()
        {
            _storages.Clear();
            _byId.Clear();
            _transactions.Clear();
            foreach (StorageSetup setup in _newGameStorages)
            {
                if (!TryCreateStorage(setup, out _))
                {
                    throw new InvalidOperationException("Could not create new-game storage '" + setup.Name + "'.");
                }
            }
        }

        private bool TryParse(string json, int version, out InventorySaveData data, out string error)
        {
            data = null;
            if (version < 1 || version > SaveDataVersion)
            {
                error = "Unsupported inventory data version " + version + " (this game reads " + SaveDataVersion + ").";
                return false;
            }
            if (string.IsNullOrWhiteSpace(json))
            {
                error = "Inventory data is empty.";
                return false;
            }
            try
            {
                data = JsonUtility.FromJson<InventorySaveData>(json);
            }
            catch (ArgumentException e)
            {
                error = "Inventory data is not valid JSON: " + e.Message;
                return false;
            }
            if (data == null)
            {
                error = "Inventory data is missing.";
                return false;
            }
            data.storages = data.storages ?? new List<StorageSaveData>();
            if (version == 1)
            {
                // Version 1 had no gold content: old ore loads with no gold (migration).
                foreach (StorageSaveData s in data.storages)
                {
                    if (s != null && s.stocks != null)
                    {
                        foreach (StockSaveData stock in s.stocks)
                        {
                            if (stock != null)
                            {
                                stock.gold = 0;
                            }
                        }
                    }
                }
            }
            var ids = new HashSet<long>();
            foreach (StorageSaveData s in data.storages)
            {
                error = ValidateStorage(s, ids);
                if (error != null)
                {
                    return false;
                }
            }
            data.recentTransactions = data.recentTransactions ?? new List<long>();
            error = TransactionLog.Validate(data.recentTransactions, data.forgottenUpTo, RememberedTransactions);
            return error == null;
        }

        private static string ValidateStorage(StorageSaveData s, HashSet<long> ids)
        {
            if (s == null)
            {
                return "A storage entry is missing.";
            }
            if (s.id <= 0 || !ids.Add(s.id))
            {
                return "Storage number " + s.id + " is invalid or repeated.";
            }
            if (string.IsNullOrWhiteSpace(s.name))
            {
                return "Storage " + s.id + " has no name.";
            }
            if (s.stocks == null || s.stocks.Count == 0)
            {
                return "Storage " + s.id + " holds no resource.";
            }
            var types = new HashSet<int>();
            foreach (StockSaveData stock in s.stocks)
            {
                if (stock == null || !IsKnownResource((ResourceType)stock.resource) || !types.Add(stock.resource))
                {
                    return "Storage " + s.id + " has a missing, unknown or repeated resource.";
                }
                if (stock.capacity <= 0 || !ResourceUnits.IsValidAmount(stock.capacity))
                {
                    return "Storage " + s.id + " capacity " + stock.capacity + " is invalid.";
                }
                if (!ResourceUnits.IsValidAmount(stock.amount) || stock.amount > stock.capacity)
                {
                    return "Storage " + s.id + " amount " + stock.amount + " is outside 0 to its capacity " + stock.capacity + ".";
                }
                bool ore = IsOre((ResourceType)stock.resource);
                if ((!ore && stock.gold != 0) || (ore && !OreBatch.IsValidContent(stock.amount, stock.gold)))
                {
                    return "Storage " + s.id + " gold content " + stock.gold + " is impossible for " + stock.amount + " of resource " + stock.resource + ".";
                }
            }
            return null;
        }

        /// <summary>One storage's state (inside the inventory only).</summary>
        private sealed class Storage
        {
            public readonly GameId Id;
            public readonly string Name;
            public readonly List<ResourceType> Order = new List<ResourceType>();
            public readonly Dictionary<ResourceType, long> Capacity = new Dictionary<ResourceType, long>();
            public readonly Dictionary<ResourceType, long> Amount = new Dictionary<ResourceType, long>();
            public readonly Dictionary<ResourceType, long> Gold = new Dictionary<ResourceType, long>(); // ore only (STEP 050)

            public Storage(GameId id, string name)
            {
                Id = id;
                Name = name;
            }

            public void Add(ResourceType type, long capacity, long amount)
            {
                Order.Add(type);
                Capacity[type] = capacity;
                Amount[type] = amount;
                if (IsOre(type))
                {
                    Gold[type] = 0; // starting ore has no gold content
                }
            }
        }
    }
}
