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
    /// STEP 084: the gold plant takes up to 1 t of crushed ore from the crusher output each game minute and puts 85 % of its gold into the
    /// vault in one transaction (developer decisions: 85 % recovery, a working gold plant, 1 t per minute). The rest of the gold leaves
    /// with the tailings. Fractions of a milligram are carried so many small batches give the same gold as one big batch. It stops
    /// without losing anything when off, out of ore or the vault is full, and saves its switch, remainder and totals.
    /// Inventory.TryExtractGold refuses bad requests without changing anything.
    /// (금 가공: 1분에 1 t, 회수율 85%, 나머지 보존, 멈춤 조건, 저장 / 재고의 금 추출 거부)
    /// </summary>
    public class GoldPlantWorkTests
    {
        private const long Ton = 1000;
        private const long Gram = 1000;

        private Inventory _inventory;
        private long _nextTx;
        private long _nextStorage;
        private long _nextBatch;
        private GameId _crusher;
        private GameId _vault;
        private GoldPlantWork _plant;

        private void Build(long vaultCapacityMg)
        {
            _nextTx = 0;
            _nextStorage = 0;
            _nextBatch = 0;
            var setups = new List<StorageSetup>
            {
                new StorageSetup("쇄석기").Holds(ResourceType.RawOre, 20 * Ton).Holds(ResourceType.CrushedOre, 20 * Ton),
                new StorageSetup("금 창고").Holds(ResourceType.Gold, vaultCapacityMg),
            };
            _inventory = new Inventory(new EventBus(), setups, () => new GameId(EntityKind.Storage, ++_nextStorage));
            _crusher = _inventory.StorageIds[0];
            _vault = _inventory.StorageIds[1];
            _plant = new GoldPlantWork(_inventory, () => _crusher, () => _vault, Tx, Ton, 850);
        }

        [SetUp]
        public void SetUp() => Build(1_000_000 * Gram);

        private GameId Tx() => new GameId(EntityKind.Transaction, ++_nextTx);

        private void PutCrushed(long kg, long goldMg)
        {
            Assert.IsTrue(OreBatch.TryCreate(new GameId(EntityKind.OreBatch, ++_nextBatch), kg, goldMg, GameId.None, out OreBatch batch));
            Assert.AreEqual(InventoryResult.Success, _inventory.TryAddOre(Tx(), _crusher, ResourceType.CrushedOre, batch, "test"));
        }

        private long Crushed => _inventory.GetAmount(_crusher, ResourceType.CrushedOre);
        private long CrushedGold => _inventory.GetOreGold(_crusher, ResourceType.CrushedOre);
        private long Vault => _inventory.GetAmount(_vault, ResourceType.Gold);

        [Test]
        public void TenTonnesAtNineGramsATonne_Make76Point5Grams()
        {
            PutCrushed(10 * Ton, 90 * Gram); // 9 g/t
            Assert.AreEqual(GoldPlantState.Processing, _plant.State);
            Assert.AreEqual(7_650, _plant.PassMinute(), "1 t x 9 g/t x 85 % = 7.65 g");
            Assert.AreEqual(9 * Ton, Crushed);
            Assert.AreEqual(81 * Gram, CrushedGold, "the rest of the pile keeps its gold");
            for (int i = 0; i < 9; i++)
            {
                _plant.PassMinute();
            }
            Assert.AreEqual(0, Crushed);
            Assert.AreEqual(0, CrushedGold);
            Assert.AreEqual(76_500, Vault, "10 t x 9 g/t x 85 % = 76.50 g");
            Assert.AreEqual(76_500, _plant.GoldMade);
            Assert.AreEqual(10 * Ton, _plant.OreProcessed);
            Assert.AreEqual(0, _plant.Carry);
            Assert.AreEqual(GoldPlantState.Processing, _plant.State, "it worked this minute (the crusher may refill the output in the same minute)");
            Assert.AreEqual(0, _plant.PassMinute(), "nothing to process");
            Assert.AreEqual(GoldPlantState.NoOre, _plant.State);
            Assert.AreEqual(76.5, GoldRecovery.GramsFromTonnes(10, 9, 0.85), 1e-9, "the design formula");
        }

        [Test]
        public void MixedOre_UsesTheAverageGradeOfThePile()
        {
            PutCrushed(5 * Ton, 15 * Gram); // 3 g/t
            PutCrushed(5 * Ton, 75 * Gram); // 15 g/t → the pile is 9 g/t
            Assert.AreEqual(7_650, _plant.PassMinute());
            for (int i = 0; i < 9; i++)
            {
                _plant.PassMinute();
            }
            Assert.AreEqual(76_500, Vault);
        }

        [Test]
        public void SmallBatches_GiveTheSameGoldAsOneBigBatch()
        {
            // 7 mg in 1 t at 85 % = 5.95 mg: the 0.95 mg is carried, not lost.
            Build(1_000_000 * Gram);
            for (int i = 0; i < 100; i++)
            {
                PutCrushed(Ton, 7);
                _plant.PassMinute();
            }
            Assert.AreEqual(595, Vault, "100 x 5.95 mg");
            Assert.AreEqual(0, _plant.Carry);

            Assert.IsTrue(GoldRecovery.TryRecover(7, 850, 0, out long gold, out long carry));
            Assert.AreEqual(5, gold);
            Assert.AreEqual(950, carry);
            Assert.IsTrue(GoldRecovery.TryRecover(7, 850, carry, out gold, out carry));
            Assert.AreEqual(6, gold);
            Assert.AreEqual(900, carry);
        }

        [Test]
        public void Recovery_MustBeOneTo1000Permille()
        {
            Assert.IsTrue(GoldRecovery.IsValidRecovery(1));
            Assert.IsTrue(GoldRecovery.IsValidRecovery(1000));
            Assert.IsFalse(GoldRecovery.IsValidRecovery(0));
            Assert.IsFalse(GoldRecovery.IsValidRecovery(1001));
            Assert.IsFalse(GoldRecovery.TryRecover(100, 0, 0, out _, out _));
            Assert.IsFalse(GoldRecovery.TryRecover(-1, 850, 0, out _, out _));
            Assert.IsFalse(GoldRecovery.TryRecover(100, 850, 1000, out _, out _), "carry is 0 to 999");
            Assert.IsTrue(GoldRecovery.TryRecover(100, 1000, 0, out long all, out _));
            Assert.AreEqual(100, all, "100 % recovers everything");
            Assert.Throws<ArgumentOutOfRangeException>(() => new GoldPlantWork(_inventory, () => _crusher, () => _vault, Tx, Ton, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new GoldPlantWork(_inventory, () => _crusher, () => _vault, Tx, 0, 850));
        }

        [Test]
        public void VaultFull_StopsWithoutChangingAnything_AndGoesOnWhenThereIsRoom()
        {
            Build(10 * Gram);
            PutCrushed(3 * Ton, 30 * Gram); // 10 g/t → 8.5 g a minute
            Assert.AreEqual(8_500, _plant.PassMinute());
            // STEP 085: only 1.5 g of room left -> 176 kg (8.5 mg a kg = 1,496 mg) is processed so the vault fills right up
            Assert.AreEqual(1_496, _plant.PassMinute(), "only as much ore as the room left");
            Assert.AreEqual(9_996, Vault);
            Assert.AreEqual(0, _plant.PassMinute(), "4 mg of room: not even 1 kg (8.5 mg) fits");
            Assert.AreEqual(GoldPlantState.VaultFull, _plant.State);
            Assert.AreEqual(2 * Ton - 176, Crushed, "the ore waits");
            Assert.AreEqual(20 * Gram - 1_760, CrushedGold, "with its gold");
            Assert.AreEqual(9_996, Vault);

            Assert.AreEqual(InventoryResult.Success, _inventory.TryRemove(Tx(), _vault, ResourceType.Gold, 9_996, "sold"));
            Assert.AreEqual(GoldPlantState.Processing, _plant.State);
            Assert.AreEqual(8_500, _plant.PassMinute());
        }

        [Test]
        public void Off_StopsWithoutLosingAnything_AndOnGoesOn()
        {
            PutCrushed(2 * Ton, 20 * Gram);
            Assert.IsTrue(_plant.SetOn(false));
            Assert.IsFalse(_plant.SetOn(false), "already off");
            Assert.AreEqual(GoldPlantState.Off, _plant.State);
            for (int i = 0; i < 30; i++)
            {
                Assert.AreEqual(0, _plant.PassMinute());
            }
            Assert.AreEqual(2 * Ton, Crushed);
            Assert.AreEqual(20 * Gram, CrushedGold);
            Assert.AreEqual(0, Vault);
            Assert.IsTrue(_plant.SetOn(true));
            Assert.AreEqual(8_500, _plant.PassMinute());
        }

        [Test]
        public void RandomWork_PutsExactly85PercentInTheVault_AndNoMore()
        {
            var random = new Random(84);
            long fedGold = 0;
            for (int step = 0; step < 5000; step++)
            {
                int roll = random.Next(10);
                if (roll < 3)
                {
                    long kg = random.Next(1, 3000);
                    if (_inventory.GetFreeSpace(_crusher, ResourceType.CrushedOre) >= kg)
                    {
                        long gold = kg * random.Next(0, 30);
                        PutCrushed(kg, gold);
                        fedGold += gold;
                    }
                }
                else if (roll == 3)
                {
                    _plant.SetOn(!_plant.IsOn);
                }
                else
                {
                    _plant.PassMinute();
                }
                long processedGold = fedGold - CrushedGold; // gold that went through the plant
                Assert.GreaterOrEqual(CrushedGold, 0);
                Assert.AreEqual(Vault, _plant.GoldMade, "vault at step " + step);
                Assert.AreEqual(processedGold * 850, Vault * 1000 + _plant.Carry, "85 % of the processed gold at step " + step);
                Assert.LessOrEqual(Vault, processedGold, "never more gold than came in");
            }
        }

        [Test]
        public void ExtractGold_RefusesBadRequests_WithoutChangingAnything()
        {
            PutCrushed(2 * Ton, 20 * Gram);
            Assert.AreEqual(InventoryResult.NotOre,
                _inventory.TryExtractGold(Tx(), _vault, ResourceType.Gold, 100, _vault, 0, "x"));
            Assert.AreEqual(InventoryResult.NotEnoughStock,
                _inventory.TryExtractGold(Tx(), _crusher, ResourceType.CrushedOre, 3 * Ton, _vault, 0, "x"));
            Assert.AreEqual(InventoryResult.InvalidAmount,
                _inventory.TryExtractGold(Tx(), _crusher, ResourceType.CrushedOre, 0, _vault, 0, "x"));
            Assert.AreEqual(InventoryResult.InvalidBatch,
                _inventory.TryExtractGold(Tx(), _crusher, ResourceType.CrushedOre, Ton, _vault, 10_001, "x"), "more gold than the share");
            Assert.AreEqual(InventoryResult.InvalidBatch,
                _inventory.TryExtractGold(Tx(), _crusher, ResourceType.CrushedOre, Ton, _vault, -1, "x"));
            Assert.AreEqual(InventoryResult.UnknownStorage,
                _inventory.TryExtractGold(Tx(), _crusher, ResourceType.CrushedOre, Ton, new GameId(EntityKind.Storage, 99), 0, "x"));
            Assert.AreEqual(InventoryResult.MissingReason,
                _inventory.TryExtractGold(Tx(), _crusher, ResourceType.CrushedOre, Ton, _vault, 0, " "));
            Assert.AreEqual(2 * Ton, Crushed);
            Assert.AreEqual(20 * Gram, CrushedGold);
            Assert.AreEqual(0, Vault);

            GameId tx = Tx();
            Assert.AreEqual(InventoryResult.Success, _inventory.TryExtractGold(tx, _crusher, ResourceType.CrushedOre, Ton, _vault, 8_500, "x"));
            Assert.AreEqual(InventoryResult.DuplicateTransaction,
                _inventory.TryExtractGold(tx, _crusher, ResourceType.CrushedOre, Ton, _vault, 8_500, "x"), "the same transaction is not done twice");
            Assert.AreEqual(Ton, Crushed);
            Assert.AreEqual(10 * Gram, CrushedGold, "the whole share left the pile");
            Assert.AreEqual(8_500, Vault);
        }

        [Test]
        public void Save_KeepsSwitchRemainderAndTotals()
        {
            PutCrushed(Ton, 7);
            _plant.PassMinute();
            _plant.SetOn(false);
            string json = _plant.CaptureJson();
            var other = new GoldPlantWork(_inventory, () => _crusher, () => _vault, Tx, Ton, 850);
            Assert.IsTrue(other.TryValidateJson(json, 1, out _));
            other.RestoreJson(json, 1);
            Assert.IsFalse(other.IsOn);
            Assert.AreEqual(950, other.Carry);
            Assert.AreEqual(5, other.GoldMade);
            Assert.AreEqual(Ton, other.OreProcessed);
            other.ResetToNewGame();
            Assert.IsTrue(other.IsOn, "a new game starts with the plant on");
            Assert.AreEqual(0, other.Carry);
            Assert.AreEqual(0, other.GoldMade);
            Assert.IsFalse(other.TryValidateJson(json, 2, out _), "unknown version");
            Assert.IsFalse(other.TryValidateJson("", 1, out _), "empty");
            Assert.IsFalse(other.TryValidateJson("not json", 1, out _), "not json");
            Assert.IsFalse(other.TryValidateJson("{\"on\":true,\"carry\":1000,\"goldMade\":0,\"oreProcessed\":0}", 1, out _), "carry too big");
            Assert.IsFalse(other.TryValidateJson("{\"on\":true,\"carry\":0,\"goldMade\":-5,\"oreProcessed\":0}", 1, out _), "negative total");
        }

        [Test]
        public void WindowTexts()
        {
            Assert.AreEqual("Gold Plant", GoldPlantFormat.Title);
            Assert.AreEqual("Processing 1.00 t/min", GoldPlantFormat.StateText(GoldPlantState.Processing, Ton));
            Assert.AreEqual("Waiting: no crushed ore", GoldPlantFormat.StateText(GoldPlantState.NoOre, Ton));
            Assert.AreEqual("Stopped: vault full", GoldPlantFormat.StateText(GoldPlantState.VaultFull, Ton));
            Assert.AreEqual("Off", GoldPlantFormat.StateText(GoldPlantState.Off, Ton));
            Assert.AreEqual("9.00 t", GoldPlantFormat.FeedText(9 * Ton));
            Assert.AreEqual("85%", GoldPlantFormat.RecoveryText(850));
            Assert.AreEqual("85.5%", GoldPlantFormat.RecoveryText(855));
            Assert.AreEqual("76.50 g", GoldPlantFormat.MadeText(76_500));
            Assert.AreEqual("Plant: On", GoldPlantFormat.SwitchText(true));
            Assert.AreEqual("Plant: Off", GoldPlantFormat.SwitchText(false));
        }
    }
}
