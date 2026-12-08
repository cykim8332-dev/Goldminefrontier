using System.Collections.Generic;
using GoldMineFrontier.Core;
using GoldMineFrontier.Economy;
using NUnit.Framework;

namespace GoldMineFrontier.Tests.EditMode
{
    /// <summary>
    /// STEP 043: moving stock between storages — source and destination checks, movable amount, both sides change
    /// together, failed moves change nothing, transaction ids once, totals are always preserved.
    /// (자원 이전: 출발·도착 확인, 이동 가능 수량, 양쪽 함께 변경, 실패 시 그대로, 거래 번호 한 번만, 총량 보존)
    /// </summary>
    public class InventoryTransferTests
    {
        private const long Ton = 1000;

        private EventBus _bus;
        private List<InventoryChangedEvent> _events;
        private Inventory _inventory;
        private long _nextTx;
        private long _nextStorage;
        private GameId _pile;    // ore storage: 200 t raw + crushed, 120 t raw inside
        private GameId _truck;   // a truck bed as a storage: 20 t raw
        private GameId _vault;   // gold only

        [SetUp]
        public void SetUp()
        {
            _bus = new EventBus();
            _events = new List<InventoryChangedEvent>();
            _bus.Subscribe<InventoryChangedEvent>(e => _events.Add(e));
            _nextTx = 0;
            _nextStorage = 0;
            _inventory = new Inventory(_bus, new[]
            {
                new StorageSetup("광석 저장소").Holds(ResourceType.RawOre, 200 * Ton, 120 * Ton).Holds(ResourceType.CrushedOre, 200 * Ton),
                new StorageSetup("트럭 적재함").Holds(ResourceType.RawOre, 20 * Ton),
                new StorageSetup("금 창고").Holds(ResourceType.Gold, 5_000_000),
            }, () => new GameId(EntityKind.Storage, ++_nextStorage));
            _pile = _inventory.StorageIds[0];
            _truck = _inventory.StorageIds[1];
            _vault = _inventory.StorageIds[2];
        }

        private GameId Tx() => new GameId(EntityKind.Transaction, ++_nextTx);

        [Test]
        public void Transfer_MovesBothSidesTogether_AndKeepsTheTotal()
        {
            long totalBefore = _inventory.TotalAmount(ResourceType.RawOre);
            long[] seenInHandler = null;
            _bus.Subscribe<InventoryChangedEvent>(e => seenInHandler = new[]
            {
                _inventory.GetAmount(_pile, ResourceType.RawOre), _inventory.GetAmount(_truck, ResourceType.RawOre),
            });

            GameId tx = Tx();
            Assert.AreEqual(InventoryResult.Success, _inventory.TryTransfer(tx, _pile, _truck, ResourceType.RawOre, 15 * Ton, "haul.load"));
            Assert.AreEqual(105 * Ton, _inventory.GetAmount(_pile, ResourceType.RawOre));
            Assert.AreEqual(15 * Ton, _inventory.GetAmount(_truck, ResourceType.RawOre));
            Assert.AreEqual(totalBefore, _inventory.TotalAmount(ResourceType.RawOre), "nothing created or lost");

            Assert.AreEqual(2, _events.Count, "one event per side");
            Assert.AreEqual(_pile, _events[0].StorageId);
            Assert.AreEqual(-15 * Ton, _events[0].Delta);
            Assert.AreEqual(_truck, _events[1].StorageId);
            Assert.AreEqual(15 * Ton, _events[1].Delta);
            Assert.AreEqual(tx, _events[0].TransactionId);
            Assert.AreEqual(tx, _events[1].TransactionId, "both sides belong to the same transaction");
            Assert.AreEqual("ore", _events[1].ResourceKey);
            CollectionAssert.AreEqual(new[] { 105 * Ton, 15 * Ton }, seenInHandler, "events come after BOTH sides changed");
        }

        [Test]
        public void MovableAmount_IsSmallestOfRequest_Stock_AndFreeSpace()
        {
            Assert.AreEqual(5 * Ton, _inventory.GetMovableAmount(_pile, _truck, ResourceType.RawOre, 5 * Ton), "request");
            Assert.AreEqual(20 * Ton, _inventory.GetMovableAmount(_pile, _truck, ResourceType.RawOre, 50 * Ton), "truck room");
            Assert.AreEqual(120 * Ton, _inventory.GetMovableAmount(_pile, AddBigStorage(), ResourceType.RawOre, 999 * Ton), "stock");
            Assert.AreEqual(0, _inventory.GetMovableAmount(_truck, _pile, ResourceType.RawOre, 5 * Ton), "empty truck");
            Assert.AreEqual(0, _inventory.GetMovableAmount(_pile, _pile, ResourceType.RawOre, 5 * Ton), "same storage");
            Assert.AreEqual(0, _inventory.GetMovableAmount(_pile, _vault, ResourceType.RawOre, 5 * Ton), "vault holds no ore");
            Assert.AreEqual(0, _inventory.GetMovableAmount(_pile, new GameId(EntityKind.Storage, 99), ResourceType.RawOre, 5 * Ton));
            Assert.AreEqual(0, _inventory.GetMovableAmount(_pile, _truck, ResourceType.RawOre, -5));

            long movable = _inventory.GetMovableAmount(_pile, _truck, ResourceType.RawOre, 50 * Ton);
            Assert.AreEqual(InventoryResult.Success, _inventory.TryTransfer(Tx(), _pile, _truck, ResourceType.RawOre, movable, "haul.load"));
            Assert.AreEqual(0, _inventory.GetFreeSpace(_truck, ResourceType.RawOre), "moving the movable amount fills it exactly");
        }

        private GameId AddBigStorage()
        {
            Assert.IsTrue(_inventory.TryCreateStorage(new StorageSetup("큰 저장소").Holds(ResourceType.RawOre, 1_000 * Ton), out GameId id));
            return id;
        }

        [Test]
        public void NotEnoughStockOrSpace_IsRefusedAsAWhole_AndCanBeRetried()
        {
            GameId tx = Tx();
            Assert.AreEqual(InventoryResult.NotEnoughSpace, _inventory.TryTransfer(tx, _pile, _truck, ResourceType.RawOre, 20 * Ton + 1, "haul.load"));
            Assert.AreEqual(InventoryResult.NotEnoughStock, _inventory.TryTransfer(tx, _truck, _pile, ResourceType.RawOre, 1, "haul.unload"));
            Assert.AreEqual(120 * Ton, _inventory.GetAmount(_pile, ResourceType.RawOre));
            Assert.AreEqual(0, _inventory.GetAmount(_truck, ResourceType.RawOre));
            Assert.AreEqual(0, _events.Count);
            Assert.IsFalse(_inventory.IsProcessed(tx), "failed moves are not remembered");

            Assert.AreEqual(InventoryResult.Success, _inventory.TryTransfer(tx, _pile, _truck, ResourceType.RawOre, 20 * Ton, "haul.load"),
                "the same request may be retried with an amount that fits");
        }

        [Test]
        public void SameTransaction_MovesOnlyOnce()
        {
            GameId tx = Tx();
            Assert.AreEqual(InventoryResult.Success, _inventory.TryTransfer(tx, _pile, _truck, ResourceType.RawOre, 10 * Ton, "haul.load"));
            Assert.AreEqual(InventoryResult.DuplicateTransaction, _inventory.TryTransfer(tx, _pile, _truck, ResourceType.RawOre, 10 * Ton, "haul.load"));
            Assert.AreEqual(InventoryResult.DuplicateTransaction, _inventory.TryAdd(tx, _pile, ResourceType.RawOre, 1, "mining"),
                "a transfer id cannot be reused for anything else");
            Assert.AreEqual(10 * Ton, _inventory.GetAmount(_truck, ResourceType.RawOre));
            Assert.AreEqual(2, _events.Count);
        }

        [Test]
        public void BadTransfers_AreRefused_AndChangeNothing()
        {
            var unknown = new GameId(EntityKind.Storage, 99);
            Assert.AreEqual(InventoryResult.SameStorage, _inventory.TryTransfer(Tx(), _pile, _pile, ResourceType.RawOre, 1, "x"));
            Assert.AreEqual(InventoryResult.UnknownStorage, _inventory.TryTransfer(Tx(), unknown, _truck, ResourceType.RawOre, 1, "x"));
            Assert.AreEqual(InventoryResult.UnknownStorage, _inventory.TryTransfer(Tx(), _pile, unknown, ResourceType.RawOre, 1, "x"));
            Assert.AreEqual(InventoryResult.ResourceNotStored, _inventory.TryTransfer(Tx(), _pile, _vault, ResourceType.RawOre, 1, "x"));
            Assert.AreEqual(InventoryResult.ResourceNotStored, _inventory.TryTransfer(Tx(), _pile, _truck, ResourceType.CrushedOre, 1, "x"));
            Assert.AreEqual(InventoryResult.InvalidAmount, _inventory.TryTransfer(Tx(), _pile, _truck, ResourceType.RawOre, 0, "x"));
            Assert.AreEqual(InventoryResult.InvalidAmount, _inventory.TryTransfer(Tx(), _pile, _truck, ResourceType.RawOre, -1, "x"));
            Assert.AreEqual(InventoryResult.MissingReason, _inventory.TryTransfer(Tx(), _pile, _truck, ResourceType.RawOre, 1, ""));
            Assert.AreEqual(InventoryResult.InvalidTransactionId, _inventory.TryTransfer(GameId.None, _pile, _truck, ResourceType.RawOre, 1, "x"));
            Assert.AreEqual(120 * Ton, _inventory.GetAmount(_pile, ResourceType.RawOre));
            Assert.AreEqual(0, _inventory.GetAmount(_truck, ResourceType.RawOre));
            Assert.AreEqual(0, _events.Count);
            Assert.AreEqual(0, _inventory.RememberedCount);
        }

        [Test]
        public void ManyRandomMoves_NeverChangeTheTotal_OrBreakLimits()
        {
            GameId big = AddBigStorage();
            Assert.IsTrue(_inventory.TryCreateStorage(new StorageSetup("트럭 2").Holds(ResourceType.RawOre, 25 * Ton, 7 * Ton), out GameId truck2));
            GameId[] storages = { _pile, _truck, big, truck2 };
            long total = _inventory.TotalAmount(ResourceType.RawOre);
            var random = new System.Random(42); // fixed seed: the same moves every run
            int succeeded = 0;
            for (int i = 0; i < 2000; i++)
            {
                GameId from = storages[random.Next(storages.Length)];
                GameId to = storages[random.Next(storages.Length)];
                if (from == to)
                {
                    continue; // refused as SameStorage (tested above); skipped to keep the log quiet
                }
                long amount = random.Next(1, 40_000); // up to 40 t, often more than fits
                if (_inventory.TryTransfer(Tx(), from, to, ResourceType.RawOre, amount, "test.move") == InventoryResult.Success)
                {
                    succeeded++;
                }
                Assert.AreEqual(total, _inventory.TotalAmount(ResourceType.RawOre), "total after move " + i);
                foreach (GameId s in storages)
                {
                    long amountNow = _inventory.GetAmount(s, ResourceType.RawOre);
                    Assert.That(amountNow, Is.InRange(0L, _inventory.GetCapacity(s, ResourceType.RawOre)));
                }
            }
            Assert.Greater(succeeded, 100, "the test really moved things");
            Assert.AreEqual(succeeded * 2, _events.Count);
        }

        [Test]
        public void Transfers_SurviveSaveAndLoad()
        {
            GameId tx = Tx();
            _inventory.TryTransfer(tx, _pile, _truck, ResourceType.RawOre, 12_345, "haul.load");
            string json = _inventory.CaptureJson();
            long next = 100;
            var loaded = new Inventory(null, new[] { new StorageSetup("x").Holds(ResourceType.Gold, 1) },
                () => new GameId(EntityKind.Storage, ++next));
            Assert.IsTrue(loaded.TryValidateJson(json, 1, out string error), error);
            loaded.RestoreJson(json, 1);
            Assert.AreEqual(12_345, loaded.GetAmount(_truck, ResourceType.RawOre));
            Assert.AreEqual(120 * Ton - 12_345, loaded.GetAmount(_pile, ResourceType.RawOre));
            Assert.AreEqual(InventoryResult.DuplicateTransaction, loaded.TryTransfer(tx, _pile, _truck, ResourceType.RawOre, 1, "haul.load"),
                "a move done before saving is not repeated after loading");
        }
    }
}
