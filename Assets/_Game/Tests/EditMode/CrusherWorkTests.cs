using System;
using System.Collections.Generic;
using GoldMineFrontier.Core;
using GoldMineFrontier.Economy;
using GoldMineFrontier.Processing;
using GoldMineFrontier.UI;
using NUnit.Framework;

namespace GoldMineFrontier.Tests.EditMode
{
    /// <summary>
    /// STEP 083: the crusher turns up to 1 t of hopper raw ore into crushed ore each game minute in one transaction that keeps the gold
    /// (developer decisions: 1 t per minute, a 20 t output inside the crusher, automatic with an On/Off switch). It takes less when the
    /// hopper or the output's room is smaller, stops when off, the hopper is empty or the output is full, loses nothing when stopped,
    /// and saves its switch. Inventory.TryConvertOre refuses bad requests without changing anything.
    /// (쇄석기: 1분에 1 t, 부분 처리, 멈춤 조건, 금 보존, 저장 / 재고의 광석 바꾸기 거부)
    /// </summary>
    public class CrusherWorkTests
    {
        private const long Ton = 1000;

        private Inventory _inventory;
        private long _nextTx;
        private long _nextStorage;
        private long _nextBatch;
        private GameId _crusher;
        private GameId _store;
        private CrusherWork _work;

        [SetUp]
        public void SetUp()
        {
            _nextTx = 0;
            _nextStorage = 0;
            _nextBatch = 0;
            var setups = new List<StorageSetup>
            {
                new StorageSetup("Ore storage").Holds(ResourceType.RawOre, 200 * Ton).Holds(ResourceType.CrushedOre, 200 * Ton),
                new StorageSetup("쇄석기").Holds(ResourceType.RawOre, 20 * Ton).Holds(ResourceType.CrushedOre, 20 * Ton),
            };
            _inventory = new Inventory(new EventBus(), setups, () => new GameId(EntityKind.Storage, ++_nextStorage));
            _store = _inventory.StorageIds[0];
            _crusher = _inventory.StorageIds[1];
            _work = new CrusherWork(_inventory, () => CrusherStorage.Find(_inventory, "쇄석기"), Tx, Ton);
        }

        private GameId Tx() => new GameId(EntityKind.Transaction, ++_nextTx);

        private void PutInHopper(long kg, long goldMg)
        {
            Assert.IsTrue(OreBatch.TryCreate(new GameId(EntityKind.OreBatch, ++_nextBatch), kg, goldMg, GameId.None, out OreBatch batch));
            Assert.AreEqual(InventoryResult.Success, _inventory.TryAddOre(Tx(), _crusher, ResourceType.RawOre, batch, "test"));
        }

        private long Raw => _inventory.GetAmount(_crusher, ResourceType.RawOre);
        private long Crushed => _inventory.GetAmount(_crusher, ResourceType.CrushedOre);
        private long RawGold => _inventory.GetOreGold(_crusher, ResourceType.RawOre);
        private long CrushedGold => _inventory.GetOreGold(_crusher, ResourceType.CrushedOre);

        [Test]
        public void CrushesOneTonneAMinute_KeepingTheGold()
        {
            PutInHopper(10 * Ton, 60_000); // 6 g/t
            Assert.AreEqual(CrusherState.Crushing, _work.State);
            Assert.AreEqual(Ton, _work.PassMinute());
            Assert.AreEqual(9 * Ton, Raw);
            Assert.AreEqual(Ton, Crushed);
            Assert.AreEqual(6_000, CrushedGold, "1 t at 6 g/t");
            Assert.AreEqual(54_000, RawGold);
            for (int i = 0; i < 9; i++)
            {
                _work.PassMinute();
            }
            Assert.AreEqual(0, Raw, "a 10 t truck load in 10 minutes");
            Assert.AreEqual(10 * Ton, Crushed);
            Assert.AreEqual(0, RawGold, "an empty pile holds no gold");
            Assert.AreEqual(60_000, CrushedGold, "every milligram arrives");
            Assert.AreEqual(CrusherState.NoOre, _work.State);
            Assert.AreEqual(0, _work.PassMinute(), "nothing to crush");
        }

        [Test]
        public void TakesOnlyWhatIsLeft_InTheHopper()
        {
            PutInHopper(400, 2_000);
            Assert.AreEqual(400, _work.PassMinute());
            Assert.AreEqual(0, Raw);
            Assert.AreEqual(400, Crushed);
            Assert.AreEqual(2_000, CrushedGold);
        }

        [Test]
        public void StopsWhenTheOutputIsFull_AndGoesOnWhenThereIsRoom()
        {
            PutInHopper(20 * Ton, 100_000);
            for (int i = 0; i < 19; i++)
            {
                _work.PassMinute();
            }
            Assert.AreEqual(19 * Ton, Crushed);
            // Leave 0.3 t of room: only that much is crushed.
            Assert.AreEqual(InventoryResult.Success, _inventory.TryAdd(Tx(), _crusher, ResourceType.CrushedOre, 700, "fill"));
            Assert.AreEqual(300, _work.PassMinute());
            Assert.AreEqual(20 * Ton, Crushed);
            Assert.AreEqual(CrusherState.OutputFull, _work.State);
            long raw = Raw;
            Assert.AreEqual(0, _work.PassMinute());
            Assert.AreEqual(raw, Raw, "the hopper waits");

            Assert.AreEqual(InventoryResult.Success, _inventory.TryTransfer(Tx(), _crusher, _store, ResourceType.CrushedOre, 5 * Ton, "taken away"));
            Assert.AreEqual(CrusherState.Crushing, _work.State);
            Assert.AreEqual(700, _work.PassMinute(), "the 0.7 t still in the hopper");
        }

        [Test]
        public void Off_StopsWithoutLosingAnything_AndOnGoesOn()
        {
            PutInHopper(5 * Ton, 25_000);
            _work.PassMinute();
            Assert.IsTrue(_work.SetOn(false));
            Assert.IsFalse(_work.SetOn(false), "already off");
            Assert.AreEqual(CrusherState.Off, _work.State);
            for (int i = 0; i < 30; i++)
            {
                Assert.AreEqual(0, _work.PassMinute());
            }
            Assert.AreEqual(4 * Ton, Raw);
            Assert.AreEqual(Ton, Crushed);
            Assert.AreEqual(25_000, RawGold + CrushedGold);
            Assert.IsTrue(_work.SetOn(true));
            Assert.AreEqual(Ton, _work.PassMinute());
            Assert.AreEqual(2 * Ton, Crushed);
        }

        [Test]
        public void RandomWork_NeverMakesOrLosesOreOrGold()
        {
            var random = new Random(83);
            long totalKg = 0;
            long totalGold = 0;
            for (int step = 0; step < 5000; step++)
            {
                int roll = random.Next(10);
                if (roll < 3)
                {
                    long kg = random.Next(1, 4000);
                    if (_inventory.GetFreeSpace(_crusher, ResourceType.RawOre) >= kg)
                    {
                        long gold = kg * random.Next(0, 20);
                        PutInHopper(kg, gold);
                        totalKg += kg;
                        totalGold += gold;
                    }
                }
                else if (roll < 4)
                {
                    long move = _inventory.GetMovableAmount(_crusher, _store, ResourceType.CrushedOre, random.Next(1, 6000));
                    if (move > 0)
                    {
                        Assert.AreEqual(InventoryResult.Success, _inventory.TryTransfer(Tx(), _crusher, _store, ResourceType.CrushedOre, move, "out"));
                    }
                }
                else if (roll == 4)
                {
                    _work.SetOn(!_work.IsOn);
                }
                else
                {
                    _work.PassMinute();
                }
                long kgNow = Raw + Crushed + _inventory.GetAmount(_store, ResourceType.CrushedOre);
                long goldNow = RawGold + CrushedGold + _inventory.GetOreGold(_store, ResourceType.CrushedOre);
                Assert.AreEqual(totalKg, kgNow, "ore total at step " + step);
                Assert.AreEqual(totalGold, goldNow, "gold total at step " + step);
                Assert.GreaterOrEqual(Raw, 0);
                Assert.LessOrEqual(Crushed, 20 * Ton);
            }
        }

        [Test]
        public void ConvertOre_RefusesBadRequests_WithoutChangingAnything()
        {
            PutInHopper(2 * Ton, 10_000);
            GameId tx = Tx();
            Assert.AreEqual(InventoryResult.NotOre, _inventory.TryConvertOre(Tx(), _crusher, ResourceType.RawOre, ResourceType.Gold, 100, "x"));
            Assert.AreEqual(InventoryResult.SameStorage, _inventory.TryConvertOre(Tx(), _crusher, ResourceType.RawOre, ResourceType.RawOre, 100, "x"));
            Assert.AreEqual(InventoryResult.NotEnoughStock, _inventory.TryConvertOre(Tx(), _crusher, ResourceType.RawOre, ResourceType.CrushedOre, 3 * Ton, "x"));
            Assert.AreEqual(InventoryResult.InvalidAmount, _inventory.TryConvertOre(Tx(), _crusher, ResourceType.RawOre, ResourceType.CrushedOre, 0, "x"));
            Assert.AreEqual(InventoryResult.UnknownStorage, _inventory.TryConvertOre(Tx(), new GameId(EntityKind.Storage, 99), ResourceType.RawOre, ResourceType.CrushedOre, 100, "x"));
            Assert.AreEqual(InventoryResult.MissingReason, _inventory.TryConvertOre(Tx(), _crusher, ResourceType.RawOre, ResourceType.CrushedOre, 100, " "));
            Assert.AreEqual(2 * Ton, Raw);
            Assert.AreEqual(0, Crushed);
            Assert.AreEqual(10_000, RawGold);

            Assert.AreEqual(InventoryResult.Success, _inventory.TryConvertOre(tx, _crusher, ResourceType.RawOre, ResourceType.CrushedOre, 500, "x"));
            Assert.AreEqual(InventoryResult.DuplicateTransaction, _inventory.TryConvertOre(tx, _crusher, ResourceType.RawOre, ResourceType.CrushedOre, 500, "x"),
                "the same transaction is not done twice");
            Assert.AreEqual(1500, Raw);
            Assert.AreEqual(500, Crushed);
            Assert.AreEqual(2_500, CrushedGold);
        }

        [Test]
        public void OldSave_GetsAnEmptyOutputOnce()
        {
            var setups = new List<StorageSetup> { new StorageSetup("쇄석기").Holds(ResourceType.RawOre, 20 * Ton) };
            long next = 0;
            var old = new Inventory(new EventBus(), setups, () => new GameId(EntityKind.Storage, ++next));
            GameId id = CrusherStorage.Find(old, "쇄석기");
            Assert.IsTrue(id.IsValid);
            Assert.IsFalse(old.Holds(id, ResourceType.CrushedOre));
            Assert.IsTrue(CrusherStorage.EnsureOutput(old, "쇄석기", 20 * Ton));
            Assert.AreEqual(20 * Ton, old.GetCapacity(id, ResourceType.CrushedOre));
            Assert.AreEqual(0, old.GetAmount(id, ResourceType.CrushedOre));
            Assert.IsFalse(CrusherStorage.EnsureOutput(old, "쇄석기", 20 * Ton), "only once");
            Assert.IsFalse(CrusherStorage.EnsureOutput(old, "없음", 20 * Ton), "no such storage");
        }

        [Test]
        public void Save_KeepsTheSwitch()
        {
            _work.SetOn(false);
            string json = _work.CaptureJson();
            var other = new CrusherWork(_inventory, () => _crusher, Tx, Ton);
            Assert.IsTrue(other.TryValidateJson(json, 1, out _));
            other.RestoreJson(json, 1);
            Assert.IsFalse(other.IsOn);
            other.ResetToNewGame();
            Assert.IsTrue(other.IsOn, "a new game starts with the crusher on");
            Assert.IsFalse(other.TryValidateJson(json, 2, out _), "unknown version");
            Assert.IsFalse(other.TryValidateJson("", 1, out _), "empty");
            Assert.IsFalse(other.TryValidateJson("not json", 1, out _), "not json");
            Assert.Throws<ArgumentOutOfRangeException>(() => new CrusherWork(_inventory, () => _crusher, Tx, 0));
        }

        [Test]
        public void WindowTexts()
        {
            Assert.AreEqual("Output 3.50 / 20.00 t", CrusherFormat.OutputText(3500, 20 * Ton));
            Assert.AreEqual("Crushing 1.00 t/min", CrusherFormat.StateText(CrusherState.Crushing, Ton));
            Assert.AreEqual("Waiting: no ore", CrusherFormat.StateText(CrusherState.NoOre, Ton));
            Assert.AreEqual("Stopped: output full", CrusherFormat.StateText(CrusherState.OutputFull, Ton));
            Assert.AreEqual("Off", CrusherFormat.StateText(CrusherState.Off, Ton));
            Assert.AreEqual("Crusher: On", CrusherFormat.CrusherSwitchText(true));
            Assert.AreEqual("Crusher: Off", CrusherFormat.CrusherSwitchText(false));
        }
    }
}
