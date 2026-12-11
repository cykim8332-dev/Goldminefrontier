using System.Collections.Generic;
using GoldMineFrontier.Core;
using GoldMineFrontier.Data;
using GoldMineFrontier.Economy;
using NUnit.Framework;
using UnityEditor;

namespace GoldMineFrontier.Tests.EditMode
{
    /// <summary>
    /// STEP 042: central inventory — storages with capacity per resource, add/remove, never negative, never over capacity
    /// (all or nothing), duplicate protection, failed changes leave everything as it was, events after the change,
    /// totals, save round trip and broken data, starting storages from building cards.
    /// (중앙 재고: 저장소·자원별 용량, 넣기·빼기, 음수·초과 없음(전부 거절), 중복 방지, 실패 시 그대로, 알림, 합계, 저장, 시작 저장소)
    /// </summary>
    public class InventoryTests
    {
        private const long Ton = 1000;   // kg
        private const long Gram = 1000;  // mg
        private const long Liter = 1000; // mL

        private EventBus _bus;
        private List<InventoryChangedEvent> _events;
        private Inventory _inventory;
        private long _nextTx;
        private long _nextStorage;
        private GameId _vault;
        private GameId _ore;
        private GameId _fuel;

        [SetUp]
        public void SetUp()
        {
            _bus = new EventBus();
            _events = new List<InventoryChangedEvent>();
            _bus.Subscribe<InventoryChangedEvent>(e => _events.Add(e));
            _nextTx = 0;
            _nextStorage = 0;
            _inventory = new Inventory(_bus, NewGameSetups(), NextStorageId);
            _vault = _inventory.StorageIds[0];
            _ore = _inventory.StorageIds[1];
            _fuel = _inventory.StorageIds[2];
        }

        private static List<StorageSetup> NewGameSetups()
        {
            return new List<StorageSetup>
            {
                new StorageSetup("금 창고").Holds(ResourceType.Gold, 5_000 * Gram),
                new StorageSetup("광석 저장소").Holds(ResourceType.RawOre, 200 * Ton).Holds(ResourceType.CrushedOre, 200 * Ton),
                new StorageSetup("연료 탱크").Holds(ResourceType.Fuel, 2_000 * Liter, 500 * Liter),
            };
        }

        private GameId NextStorageId() => new GameId(EntityKind.Storage, ++_nextStorage);

        private GameId Tx() => new GameId(EntityKind.Transaction, ++_nextTx);

        [Test]
        public void NewGame_HasStorages_WithCapacityPerResource_AndStartingStock()
        {
            Assert.AreEqual(3, _inventory.StorageCount);
            Assert.AreEqual(EntityKind.Storage, _vault.Kind);
            Assert.AreEqual("광석 저장소", _inventory.GetName(_ore));
            Assert.AreEqual(5_000 * Gram, _inventory.GetCapacity(_vault, ResourceType.Gold));
            Assert.AreEqual(200 * Ton, _inventory.GetCapacity(_ore, ResourceType.RawOre));
            Assert.AreEqual(200 * Ton, _inventory.GetCapacity(_ore, ResourceType.CrushedOre));
            Assert.AreEqual(0, _inventory.GetAmount(_ore, ResourceType.RawOre));
            Assert.AreEqual(500 * Liter, _inventory.GetAmount(_fuel, ResourceType.Fuel));
            Assert.AreEqual(1_500 * Liter, _inventory.GetFreeSpace(_fuel, ResourceType.Fuel));
            Assert.IsFalse(_inventory.Holds(_ore, ResourceType.Gold));
            Assert.AreEqual(0, _events.Count, "starting stock is not a change");
        }

        [Test]
        public void AddAndRemove_ChangeStock_AndPublishAfterChange()
        {
            long seenInHandler = -1;
            _bus.Subscribe<InventoryChangedEvent>(e => seenInHandler = _inventory.GetAmount(_vault, ResourceType.Gold));

            GameId put = Tx();
            Assert.AreEqual(InventoryResult.Success, _inventory.TryAdd(put, _vault, ResourceType.Gold, 1_234_567, "processing.gold"));
            Assert.AreEqual(1_234_567, _inventory.GetAmount(_vault, ResourceType.Gold));
            Assert.AreEqual(1_234_567, seenInHandler, "listeners see the new amount");
            Assert.AreEqual(1, _events.Count);
            Assert.AreEqual(_vault, _events[0].StorageId);
            Assert.AreEqual("gold", _events[0].ResourceKey);
            Assert.AreEqual(0, _events[0].OldAmount);
            Assert.AreEqual(1_234_567, _events[0].NewAmount);
            Assert.AreEqual(put, _events[0].TransactionId);

            Assert.AreEqual(InventoryResult.Success, _inventory.TryRemove(Tx(), _vault, ResourceType.Gold, 234_567, "sale.gold"));
            Assert.AreEqual(1_000_000, _inventory.GetAmount(_vault, ResourceType.Gold));
            Assert.AreEqual(-234_567, _events[1].Delta);
        }

        [Test]
        public void AddingMoreThanFreeSpace_IsRefusedAsAWhole()
        {
            Assert.AreEqual(InventoryResult.Success, _inventory.TryAdd(Tx(), _ore, ResourceType.RawOre, 150 * Ton, "mining"));
            Assert.AreEqual(50 * Ton, _inventory.GetFreeSpace(_ore, ResourceType.RawOre));

            Assert.AreEqual(InventoryResult.NotEnoughSpace, _inventory.TryAdd(Tx(), _ore, ResourceType.RawOre, 50 * Ton + 1, "mining"));
            Assert.AreEqual(150 * Ton, _inventory.GetAmount(_ore, ResourceType.RawOre), "nothing added, nothing lost");
            Assert.AreEqual(1, _events.Count);

            long fits = _inventory.GetFreeSpace(_ore, ResourceType.RawOre);
            Assert.AreEqual(InventoryResult.Success, _inventory.TryAdd(Tx(), _ore, ResourceType.RawOre, fits, "mining"));
            Assert.AreEqual(200 * Ton, _inventory.GetAmount(_ore, ResourceType.RawOre), "exactly full is allowed");
            Assert.AreEqual(0, _inventory.GetFreeSpace(_ore, ResourceType.RawOre));
            Assert.AreEqual(InventoryResult.NotEnoughSpace, _inventory.TryAdd(Tx(), _ore, ResourceType.RawOre, 1, "mining"));
        }

        [Test]
        public void EachResource_HasItsOwnCapacity()
        {
            Assert.AreEqual(InventoryResult.Success, _inventory.TryAdd(Tx(), _ore, ResourceType.RawOre, 200 * Ton, "mining"));
            Assert.AreEqual(InventoryResult.Success, _inventory.TryAdd(Tx(), _ore, ResourceType.CrushedOre, 200 * Ton, "crusher"),
                "a full raw ore pile does not block crushed ore (developer decision)");
            Assert.AreEqual(200 * Ton, _inventory.GetAmount(_ore, ResourceType.CrushedOre));
        }

        [Test]
        public void RemovingMoreThanStock_IsRefused_NeverNegative()
        {
            Assert.AreEqual(InventoryResult.NotEnoughStock, _inventory.TryRemove(Tx(), _fuel, ResourceType.Fuel, 500 * Liter + 1, "equipment.fuel"));
            Assert.AreEqual(500 * Liter, _inventory.GetAmount(_fuel, ResourceType.Fuel));
            Assert.AreEqual(InventoryResult.Success, _inventory.TryRemove(Tx(), _fuel, ResourceType.Fuel, 500 * Liter, "equipment.fuel"));
            Assert.AreEqual(0, _inventory.GetAmount(_fuel, ResourceType.Fuel));
            Assert.AreEqual(InventoryResult.NotEnoughStock, _inventory.TryRemove(Tx(), _fuel, ResourceType.Fuel, 1, "equipment.fuel"));
            Assert.AreEqual(0, _inventory.GetAmount(_fuel, ResourceType.Fuel));
        }

        [Test]
        public void SameTransaction_IsAppliedOnce_FailedOne_CanBeRetried()
        {
            GameId tx = Tx();
            Assert.AreEqual(InventoryResult.Success, _inventory.TryAdd(tx, _vault, ResourceType.Gold, 10 * Gram, "processing.gold"));
            Assert.AreEqual(InventoryResult.DuplicateTransaction, _inventory.TryAdd(tx, _vault, ResourceType.Gold, 10 * Gram, "processing.gold"));
            Assert.AreEqual(InventoryResult.DuplicateTransaction, _inventory.TryRemove(tx, _vault, ResourceType.Gold, 1, "sale.gold"));
            Assert.AreEqual(10 * Gram, _inventory.GetAmount(_vault, ResourceType.Gold));
            Assert.AreEqual(1, _events.Count);

            GameId sale = Tx();
            Assert.AreEqual(InventoryResult.NotEnoughStock, _inventory.TryRemove(sale, _vault, ResourceType.Gold, 20 * Gram, "sale.gold"));
            Assert.IsFalse(_inventory.IsProcessed(sale), "failures are not remembered");
            Assert.AreEqual(InventoryResult.Success, _inventory.TryAdd(Tx(), _vault, ResourceType.Gold, 10 * Gram, "processing.gold"));
            Assert.AreEqual(InventoryResult.Success, _inventory.TryRemove(sale, _vault, ResourceType.Gold, 20 * Gram, "sale.gold"));
            Assert.AreEqual(0, _inventory.GetAmount(_vault, ResourceType.Gold));
        }

        [Test]
        public void BadRequests_AreRefused_AndChangeNothing()
        {
            Assert.AreEqual(InventoryResult.InvalidAmount, _inventory.TryAdd(Tx(), _vault, ResourceType.Gold, 0, "x"));
            Assert.AreEqual(InventoryResult.InvalidAmount, _inventory.TryAdd(Tx(), _vault, ResourceType.Gold, -5, "x"));
            Assert.AreEqual(InventoryResult.InvalidAmount, _inventory.TryRemove(Tx(), _vault, ResourceType.Gold, -5, "x"));
            Assert.AreEqual(InventoryResult.InvalidAmount, _inventory.TryAdd(Tx(), _vault, ResourceType.Gold, ResourceUnits.MaxAmount + 1, "x"));
            Assert.AreEqual(InventoryResult.MissingReason, _inventory.TryAdd(Tx(), _vault, ResourceType.Gold, 1, " "));
            Assert.AreEqual(InventoryResult.InvalidTransactionId, _inventory.TryAdd(GameId.None, _vault, ResourceType.Gold, 1, "x"));
            Assert.AreEqual(InventoryResult.InvalidTransactionId,
                _inventory.TryAdd(new GameId(EntityKind.Worker, 1), _vault, ResourceType.Gold, 1, "x"));
            Assert.AreEqual(InventoryResult.UnknownStorage,
                _inventory.TryAdd(Tx(), new GameId(EntityKind.Storage, 99), ResourceType.Gold, 1, "x"));
            Assert.AreEqual(InventoryResult.ResourceNotStored, _inventory.TryAdd(Tx(), _ore, ResourceType.Gold, 1, "x"));
            Assert.AreEqual(InventoryResult.ResourceNotStored, _inventory.TryAdd(Tx(), _vault, ResourceType.None, 1, "x"));
            Assert.AreEqual(0, _inventory.GetAmount(_vault, ResourceType.Gold));
            Assert.AreEqual(0, _events.Count);
            Assert.AreEqual(0, _inventory.RememberedCount);
        }

        [Test]
        public void Totals_AddUpAllStorages()
        {
            Assert.IsTrue(_inventory.TryCreateStorage(new StorageSetup("금 창고 2").Holds(ResourceType.Gold, 1_000 * Gram), out GameId second));
            Assert.AreEqual(4, _inventory.StorageCount);
            _inventory.TryAdd(Tx(), _vault, ResourceType.Gold, 300 * Gram, "x");
            _inventory.TryAdd(Tx(), second, ResourceType.Gold, 200 * Gram, "x");
            Assert.AreEqual(500 * Gram, _inventory.TotalAmount(ResourceType.Gold));
            Assert.AreEqual(6_000 * Gram, _inventory.TotalCapacity(ResourceType.Gold));
            Assert.AreEqual(500 * Liter, _inventory.TotalAmount(ResourceType.Fuel));
        }

        [Test]
        public void InvalidSetups_AreRejected()
        {
            Assert.IsNotEmpty(new StorageSetup("").Holds(ResourceType.Gold, 10).Validate());
            Assert.IsNotEmpty(new StorageSetup("a").Validate(), "holds nothing");
            Assert.IsNotEmpty(new StorageSetup("a").Holds(ResourceType.Gold, 0).Validate(), "zero capacity");
            Assert.IsNotEmpty(new StorageSetup("a").Holds(ResourceType.Gold, 10, 11).Validate(), "starts over capacity");
            Assert.IsNotEmpty(new StorageSetup("a").Holds(ResourceType.None, 10).Validate());
            Assert.Throws<System.ArgumentException>(() => new StorageSetup("a").Holds(ResourceType.Gold, 10).Holds(ResourceType.Gold, 10));
            Assert.Throws<System.ArgumentException>(() =>
                new Inventory(null, new[] { new StorageSetup("a").Holds(ResourceType.Gold, 10, 11) }, NextStorageId));
            Assert.IsFalse(_inventory.TryCreateStorage(new StorageSetup("a"), out GameId none));
            Assert.AreEqual(GameId.None, none);
            Assert.AreEqual(3, _inventory.StorageCount);
        }

        [Test]
        public void Save_RoundTrip_RestoresEverything()
        {
            GameId used = Tx();
            _inventory.TryAdd(used, _ore, ResourceType.RawOre, 123_456, "mining");
            _inventory.TryAdd(Tx(), _vault, ResourceType.Gold, 789, "processing.gold");
            string json = _inventory.CaptureJson();

            long otherIds = 500;
            var loaded = new Inventory(null, NewGameSetups(), () => new GameId(EntityKind.Storage, ++otherIds));
            Assert.IsTrue(loaded.TryValidateJson(json, 1, out string error), error);
            loaded.RestoreJson(json, 1);
            Assert.AreEqual(3, loaded.StorageCount);
            Assert.AreEqual(_ore, loaded.StorageIds[1], "storage ids are kept");
            Assert.AreEqual("광석 저장소", loaded.GetName(_ore));
            Assert.AreEqual(123_456, loaded.GetAmount(_ore, ResourceType.RawOre));
            Assert.AreEqual(200 * Ton, loaded.GetCapacity(_ore, ResourceType.CrushedOre));
            Assert.AreEqual(789, loaded.GetAmount(_vault, ResourceType.Gold));
            Assert.AreEqual(500 * Liter, loaded.GetAmount(_fuel, ResourceType.Fuel));
            Assert.IsTrue(loaded.IsProcessed(used), "processed transactions survive loading");
            Assert.AreEqual(InventoryResult.DuplicateTransaction, loaded.TryAdd(used, _ore, ResourceType.RawOre, 1, "mining"));

            loaded.ResetToNewGame();
            Assert.AreEqual(0, loaded.GetAmount(loaded.StorageIds[1], ResourceType.RawOre));
            Assert.AreEqual(0, loaded.RememberedCount);
        }

        [Test]
        public void BrokenSaveData_IsRejected_WithoutChanges()
        {
            string good = _inventory.CaptureJson();
            Assert.IsFalse(_inventory.TryValidateJson(good, 3, out _), "newer version (game reads up to 2 since STEP 050)");
            Assert.IsFalse(_inventory.TryValidateJson("", 1, out _));
            Assert.IsFalse(_inventory.TryValidateJson("not json", 1, out _));
            Assert.IsFalse(_inventory.TryValidateJson(Broken(d => d.storages[2].stocks[0].amount = d.storages[2].stocks[0].capacity + 1), 1, out _), "over capacity");
            Assert.IsFalse(_inventory.TryValidateJson(Broken(d => d.storages[0].stocks[0].amount = -1), 1, out _), "negative");
            Assert.IsFalse(_inventory.TryValidateJson(Broken(d => d.storages[0].stocks[0].capacity = 0), 1, out _));
            Assert.IsFalse(_inventory.TryValidateJson(Broken(d => d.storages[1].id = d.storages[0].id), 1, out _), "repeated id");
            Assert.IsFalse(_inventory.TryValidateJson(Broken(d => d.storages[0].stocks[0].resource = 99), 1, out _), "unknown resource");
            Assert.IsFalse(_inventory.TryValidateJson(Broken(d => d.storages[1].stocks[1].resource = d.storages[1].stocks[0].resource), 1, out _));
            Assert.IsFalse(_inventory.TryValidateJson(Broken(d => d.storages[0].name = ""), 1, out _));
            Assert.IsFalse(_inventory.TryValidateJson(Broken(d => d.storages[0].stocks.Clear()), 1, out _));
            Assert.IsFalse(_inventory.TryValidateJson(Broken(d => d.recentTransactions.Add(-3)), 1, out _));
            Assert.AreEqual(500 * Liter, _inventory.GetAmount(_fuel, ResourceType.Fuel), "checking never changes state");
        }

        private string Broken(System.Action<InventorySaveData> breakIt)
        {
            InventorySaveData data = _inventory.CaptureState();
            breakIt(data);
            return UnityEngine.JsonUtility.ToJson(data);
        }

        [Test]
        public void TransactionLog_ForgetsOldest_ButStillRefusesThem()
        {
            var log = new TransactionLog(3);
            for (long n = 1; n <= 5; n++)
            {
                log.Remember(n);
            }
            Assert.AreEqual(3, log.Count);
            Assert.AreEqual(2, log.ForgottenUpTo);
            Assert.IsTrue(log.Contains(1), "forgotten numbers are still refused");
            Assert.IsTrue(log.Contains(5));
            Assert.IsFalse(log.Contains(6));
            CollectionAssert.AreEqual(new long[] { 3, 4, 5 }, log.ToList());
            Assert.IsNotNull(TransactionLog.Validate(new long[] { 1, 1 }, 0, 3));
            Assert.IsNotNull(TransactionLog.Validate(new long[] { 1, 2, 3, 4 }, 0, 3));
            Assert.IsNull(TransactionLog.Validate(new long[] { 1, 2 }, 0, 3));
        }

        [Test]
        public void BuildingCards_DecideWhatIsStored_AndCapacity()
        {
            CollectionAssert.AreEqual(new[] { ResourceType.Gold }, BuildingDefinition.StoredResourcesOf(BuildingCategory.GoldVault));
            CollectionAssert.AreEqual(new[] { ResourceType.RawOre, ResourceType.CrushedOre }, BuildingDefinition.StoredResourcesOf(BuildingCategory.OreStorage));
            CollectionAssert.AreEqual(new[] { ResourceType.Fuel }, BuildingDefinition.StoredResourcesOf(BuildingCategory.FuelTank));
            CollectionAssert.AreEqual(new[] { ResourceType.RawOre, ResourceType.CrushedOre }, BuildingDefinition.StoredResourcesOf(BuildingCategory.Crusher), "STEP 076 hopper, STEP 083 output");
            Assert.IsEmpty(BuildingDefinition.StoredResourcesOf(BuildingCategory.GoldProcessing));

            var ore = Card("Building_OreStorageBasic");
            var fuel = Card("Building_FuelTankBasic");
            var vault = Card("Building_GoldVaultBasic");
            Assert.IsEmpty(ore.Validate());
            Assert.IsEmpty(fuel.Validate());
            Assert.AreEqual(200 * Ton, ore.StorageCapacityBaseUnits);
            var crusher = Card("Building_CrusherBasic");
            Assert.IsEmpty(crusher.Validate());
            Assert.AreEqual(20 * Ton, crusher.StorageCapacityBaseUnits, "STEP 076: 20 t hopper");
            Assert.AreEqual(2_000 * Liter, fuel.StorageCapacityBaseUnits);
            Assert.AreEqual(5_000 * Gram, vault.StorageCapacityBaseUnits);

            var errors = new List<string>();
            StorageSetup setup = new StartingStorage("연료 탱크", fuel, new StartingStock(ResourceType.Fuel, 500f)).ToSetup(errors);
            Assert.IsEmpty(errors);
            Assert.AreEqual(500 * Liter, setup.StartingAmountOf(ResourceType.Fuel));
            Assert.AreEqual(2_000 * Liter, setup.CapacityOf(ResourceType.Fuel));

            Assert.IsNull(new StartingStorage("광석 저장소", ore, new StartingStock(ResourceType.Gold, 1f)).ToSetup(errors), "ore storage cannot hold gold");
            Assert.IsNull(new StartingStorage("연료 탱크", fuel, new StartingStock(ResourceType.Fuel, 2_001f)).ToSetup(errors), "over capacity");
            Assert.IsNull(new StartingStorage("쇄석기", null).ToSetup(errors), "no card");
            Assert.AreEqual(3, errors.Count);
        }

        private static BuildingDefinition Card(string name) =>
            AssetDatabase.LoadAssetAtPath<BuildingDefinition>("Assets/_Game/Data/Configs/Buildings/" + name + ".asset");
    }
}
