using System.Collections.Generic;
using GoldMineFrontier.Core;
using GoldMineFrontier.Economy;
using NUnit.Framework;

namespace GoldMineFrontier.Tests.EditMode
{
    /// <summary>
    /// STEP 050: ore in storages keeps its gold content — mined batches enter the storage's one mixed pile
    /// (developer decision), the pile's grade is the exact average, ore leaving or moving takes its weight share of the gold,
    /// refused requests change nothing, save version 2 keeps gold and version 1 loads with none, and gold is never created
    /// or lost through thousands of random moves.
    /// (저장소 광석의 금 함유량: 한 더미로 섞기, 평균 품위, 빼거나 옮기면 무게 비율만큼 금도 함께, 저장 v2, 무작위 이동에도 금 총량 보존)
    /// </summary>
    public class InventoryOreTests
    {
        private const long Ton = 1000;

        private static readonly GameId VeinA = new GameId(EntityKind.OreVein, 1);
        private static readonly GameId VeinB = new GameId(EntityKind.OreVein, 2);

        private Inventory _inventory;
        private long _nextTx;
        private long _nextStorage;
        private long _nextBatch;
        private GameId _storeA;
        private GameId _storeB;
        private GameId _fuel;

        [SetUp]
        public void SetUp()
        {
            _nextTx = 0;
            _nextStorage = 0;
            _nextBatch = 0;
            _inventory = NewInventory();
            _storeA = _inventory.StorageIds[0];
            _storeB = _inventory.StorageIds[1];
            _fuel = _inventory.StorageIds[2];
        }

        private Inventory NewInventory()
        {
            var setups = new List<StorageSetup>
            {
                new StorageSetup("Ore storage 1").Holds(ResourceType.RawOre, 200 * Ton).Holds(ResourceType.CrushedOre, 200 * Ton),
                new StorageSetup("Ore storage 2").Holds(ResourceType.RawOre, 50 * Ton),
                new StorageSetup("Fuel tank").Holds(ResourceType.Fuel, 2_000_000),
            };
            return new Inventory(new EventBus(), setups, () => new GameId(EntityKind.Storage, ++_nextStorage));
        }

        private GameId Tx() => new GameId(EntityKind.Transaction, ++_nextTx);

        private GameId BatchId() => new GameId(EntityKind.OreBatch, ++_nextBatch);

        private OreBatch Batch(long kg, long goldMg, GameId source)
        {
            Assert.IsTrue(OreBatch.TryCreate(BatchId(), kg, goldMg, source, out OreBatch batch));
            return batch;
        }

        [Test]
        public void MinedBatches_MixIntoOnePile_WithTheAverageGrade()
        {
            Assert.AreEqual(InventoryResult.Success, _inventory.TryAddOre(Tx(), _storeA, ResourceType.RawOre, Batch(3 * Ton, 12_000, VeinA), "mined"));
            Assert.AreEqual(4_000, _inventory.GetOreGrade(_storeA, ResourceType.RawOre).MilligramsPerTonne, "only vein A ore: 4 g/t");
            Assert.AreEqual(InventoryResult.Success, _inventory.TryAddOre(Tx(), _storeA, ResourceType.RawOre, Batch(1 * Ton, 9_000, VeinB), "mined"));

            Assert.AreEqual(4 * Ton, _inventory.GetAmount(_storeA, ResourceType.RawOre));
            Assert.AreEqual(21_000, _inventory.GetOreGold(_storeA, ResourceType.RawOre));
            Assert.AreEqual(5_250, _inventory.GetOreGrade(_storeA, ResourceType.RawOre).MilligramsPerTonne, "mixed: 5.25 g/t");
            Assert.AreEqual(21_000, _inventory.TotalOreGold(ResourceType.RawOre));
            Assert.AreEqual(0, _inventory.GetOreGold(_storeA, ResourceType.CrushedOre), "crushed ore is a separate pile");
        }

        [Test]
        public void TakingOre_TakesItsShareOfTheGold_AsANewBatch()
        {
            _inventory.TryAddOre(Tx(), _storeA, ResourceType.RawOre, Batch(3 * Ton, 10_000, VeinA), "mined");
            GameId id = BatchId();
            Assert.AreEqual(InventoryResult.Success, _inventory.TryRemoveOre(Tx(), _storeA, ResourceType.RawOre, 1 * Ton, id, "truck", out OreBatch taken));
            Assert.AreEqual(id, taken.Id);
            Assert.AreEqual(1 * Ton, taken.Kilograms);
            Assert.AreEqual(3_333, taken.GoldMilligrams, "10,000 × 1/3 = 3,333.3 → 3,333 (down)");
            Assert.AreEqual(GameId.None, taken.SourceVeinId, "out of a mixed pile");
            Assert.AreEqual(6_667, _inventory.GetOreGold(_storeA, ResourceType.RawOre), "the rest stays");

            Assert.AreEqual(InventoryResult.Success, _inventory.TryRemoveOre(Tx(), _storeA, ResourceType.RawOre, 2 * Ton, BatchId(), "truck", out OreBatch last));
            Assert.AreEqual(6_667, last.GoldMilligrams, "the last ore takes all the gold left");
            Assert.AreEqual(0, _inventory.GetOreGold(_storeA, ResourceType.RawOre));
            Assert.AreEqual(10_000, taken.GoldMilligrams + last.GoldMilligrams);
        }

        [Test]
        public void PlainRemoveAndTransfer_MoveGoldWithTheOre()
        {
            _inventory.TryAddOre(Tx(), _storeA, ResourceType.RawOre, Batch(10 * Ton, 45_000, VeinB), "mined");
            Assert.AreEqual(InventoryResult.Success, _inventory.TryTransfer(Tx(), _storeA, _storeB, ResourceType.RawOre, 4 * Ton, "move"));
            Assert.AreEqual(18_000, _inventory.GetOreGold(_storeB, ResourceType.RawOre));
            Assert.AreEqual(27_000, _inventory.GetOreGold(_storeA, ResourceType.RawOre));
            Assert.AreEqual(4_500, _inventory.GetOreGrade(_storeB, ResourceType.RawOre).MilligramsPerTonne, "grade kept: 4.5 g/t on both sides");
            Assert.AreEqual(4_500, _inventory.GetOreGrade(_storeA, ResourceType.RawOre).MilligramsPerTonne);

            Assert.AreEqual(InventoryResult.Success, _inventory.TryRemove(Tx(), _storeA, ResourceType.RawOre, 2 * Ton, "spilled"));
            Assert.AreEqual(18_000, _inventory.GetOreGold(_storeA, ResourceType.RawOre), "plain remove also takes its gold share");

            Assert.AreEqual(InventoryResult.Success, _inventory.TryAdd(Tx(), _storeA, ResourceType.RawOre, 4 * Ton, "waste rock"));
            Assert.AreEqual(18_000, _inventory.GetOreGold(_storeA, ResourceType.RawOre), "plain add brings ore without gold");
            Assert.AreEqual(2_250, _inventory.GetOreGrade(_storeA, ResourceType.RawOre).MilligramsPerTonne, "so the grade drops: 18 g / 8 t = 2.25 g/t");
        }

        [Test]
        public void RefusedOreRequests_ChangeNothing()
        {
            _inventory.TryAddOre(Tx(), _storeB, ResourceType.RawOre, Batch(45 * Ton, 90_000, VeinA), "mined");
            string before = _inventory.CaptureJson();

            Assert.AreEqual(InventoryResult.NotEnoughSpace, _inventory.TryAddOre(Tx(), _storeB, ResourceType.RawOre, Batch(6 * Ton, 1_000, VeinA), "mined"), "all or nothing");
            Assert.AreEqual(InventoryResult.NotOre, _inventory.TryAddOre(Tx(), _fuel, ResourceType.Fuel, Batch(1, 0, VeinA), "x"));
            Assert.AreEqual(InventoryResult.InvalidBatch, _inventory.TryAddOre(Tx(), _storeB, ResourceType.RawOre, default, "x"));
            Assert.AreEqual(InventoryResult.ResourceNotStored, _inventory.TryAddOre(Tx(), _storeB, ResourceType.CrushedOre, Batch(1, 0, VeinA), "x"));
            Assert.AreEqual(InventoryResult.NotEnoughStock, _inventory.TryRemoveOre(Tx(), _storeB, ResourceType.RawOre, 46 * Ton, BatchId(), "x", out OreBatch none));
            Assert.IsFalse(none.IsValid);
            Assert.AreEqual(InventoryResult.InvalidBatch, _inventory.TryRemoveOre(Tx(), _storeB, ResourceType.RawOre, 1, new GameId(EntityKind.Storage, 1), "x", out _));
            Assert.AreEqual(InventoryResult.NotOre, _inventory.TryRemoveOre(Tx(), _fuel, ResourceType.Fuel, 1, BatchId(), "x", out _));

            GameId tx = Tx();
            Assert.AreEqual(InventoryResult.Success, _inventory.TryRemoveOre(tx, _storeB, ResourceType.RawOre, 1, BatchId(), "x", out _));
            string afterOne = _inventory.CaptureJson();
            Assert.AreEqual(InventoryResult.DuplicateTransaction, _inventory.TryRemoveOre(tx, _storeB, ResourceType.RawOre, 1, BatchId(), "x", out _));
            Assert.AreEqual(afterOne, _inventory.CaptureJson(), "same transaction only once");
            Assert.AreNotEqual(before, afterOne);
        }

        [Test]
        public void Save_KeepsGold_AndOldSavesLoadWithNoGold()
        {
            _inventory.TryAddOre(Tx(), _storeA, ResourceType.RawOre, Batch(7 * Ton, 31_500, VeinB), "mined");
            string json = _inventory.CaptureJson();
            StringAssert.Contains("\"gold\":31500", json);

            Inventory loaded = NewInventory();
            Assert.IsTrue(loaded.TryValidateJson(json, 2, out string error), error);
            loaded.RestoreJson(json, 2);
            Assert.AreEqual(31_500, loaded.GetOreGold(_storeA, ResourceType.RawOre));
            Assert.AreEqual(4_500, loaded.GetOreGrade(_storeA, ResourceType.RawOre).MilligramsPerTonne);

            Inventory old = NewInventory();
            Assert.IsTrue(old.TryValidateJson(json, 1, out error), "version 1 still loads: " + error);
            old.RestoreJson(json, 1);
            Assert.AreEqual(7 * Ton, old.GetAmount(_storeA, ResourceType.RawOre));
            Assert.AreEqual(0, old.GetOreGold(_storeA, ResourceType.RawOre), "version 1 had no gold content");

            Assert.IsFalse(_inventory.TryValidateJson(json.Replace("\"gold\":31500", "\"gold\":7000000001"), 2, out _), "more gold than the ore can hold");
            Assert.IsFalse(_inventory.TryValidateJson(json.Replace("\"gold\":31500", "\"gold\":-1"), 2, out _), "negative gold");
            InventorySaveData fuelGold = _inventory.CaptureState();
            fuelGold.storages[2].stocks[0].gold = 5;
            Assert.IsFalse(_inventory.TryValidateJson(UnityEngine.JsonUtility.ToJson(fuelGold), 2, out _), "fuel cannot hold gold");
            InventorySaveData emptyWithGold = _inventory.CaptureState();
            emptyWithGold.storages[1].stocks[0].gold = 1;
            Assert.IsFalse(_inventory.TryValidateJson(UnityEngine.JsonUtility.ToJson(emptyWithGold), 2, out _), "empty pile cannot hold gold");
        }

        [Test]
        public void ThousandsOfRandomOreMoves_NeverCreateOrLoseGold()
        {
            var random = new System.Random(5050);
            long goldIn = 0;
            long goldOut = 0;
            GameId[] stores = { _storeA, _storeB };
            for (int i = 0; i < 2000; i++)
            {
                GameId store = stores[random.Next(2)];
                GameId other = store == _storeA ? _storeB : _storeA;
                long amount = random.Next(1, 8_000);
                switch (random.Next(4))
                {
                    case 0:
                        long gold = amount * random.Next(0, 20_000) / 1000; // 0-20 g/t
                        OreBatch mined = Batch(amount, gold, random.Next(2) == 0 ? VeinA : VeinB);
                        if (_inventory.TryAddOre(Tx(), store, ResourceType.RawOre, mined, "mined") == InventoryResult.Success)
                        {
                            goldIn += gold;
                        }
                        break;
                    case 1:
                        if (_inventory.TryRemoveOre(Tx(), store, ResourceType.RawOre, amount, BatchId(), "truck", out OreBatch taken) == InventoryResult.Success)
                        {
                            goldOut += taken.GoldMilligrams;
                        }
                        break;
                    default:
                        long movable = _inventory.GetMovableAmount(store, other, ResourceType.RawOre, amount);
                        if (movable > 0)
                        {
                            Assert.AreEqual(InventoryResult.Success, _inventory.TryTransfer(Tx(), store, other, ResourceType.RawOre, movable, "move"));
                        }
                        break;
                }
                long inStore = _inventory.TotalOreGold(ResourceType.RawOre);
                Assert.AreEqual(goldIn - goldOut, inStore, "gold in storages = gold added − gold taken (step " + i + ")");
                foreach (GameId s in stores)
                {
                    Assert.IsTrue(OreBatch.IsValidContent(_inventory.GetAmount(s, ResourceType.RawOre), _inventory.GetOreGold(s, ResourceType.RawOre)));
                }
            }
            Assert.Greater(goldIn, 0);
        }
    }
}
