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
    /// STEP 085: the gold vault fills right up (developer decision: when only part of a minute's gold fits, the plant processes just the
    /// ore whose gold fits) and then the plant waits; produced gold is never lost or made up — at every moment the gold in the ore plus
    /// the gold in the vault plus the 15 % tailings equals the gold that came in. Also the vault window texts.
    /// (금 창고: 남은 자리만큼만 처리 · 가득 차면 대기 · 금 보존 · 창 글자)
    /// </summary>
    public class GoldVaultTests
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

        private GameId Tx() => new GameId(EntityKind.Transaction, ++_nextTx);

        private void PutCrushed(long kg, long goldMg)
        {
            Assert.IsTrue(OreBatch.TryCreate(new GameId(EntityKind.OreBatch, ++_nextBatch), kg, goldMg, GameId.None, out OreBatch batch));
            Assert.AreEqual(InventoryResult.Success, _inventory.TryAddOre(Tx(), _crusher, ResourceType.CrushedOre, batch, "test"));
        }

        private void PutGold(long mg) =>
            Assert.AreEqual(InventoryResult.Success, _inventory.TryAdd(Tx(), _vault, ResourceType.Gold, mg, "test"));

        private long Crushed => _inventory.GetAmount(_crusher, ResourceType.CrushedOre);
        private long CrushedGold => _inventory.GetOreGold(_crusher, ResourceType.CrushedOre);
        private long Vault => _inventory.GetAmount(_vault, ResourceType.Gold);

        [Test]
        public void AlmostFullVault_TakesOnlyTheOreWhoseGoldFits_ThenWaits()
        {
            Build(5_000 * Gram);
            PutGold(4_995 * Gram);           // 5 g of room
            PutCrushed(10 * Ton, 90 * Gram); // 9 g/t → 7.65 mg a kg
            long made = _plant.PassMinute();
            Assert.AreEqual(653, 10 * Ton - Crushed, "653 kg x 7.65 mg = 4,995.45 mg fits, 654 kg would be 5,003.1 mg");
            Assert.AreEqual(4_995, made, "whole milligrams; 0.45 mg is carried");
            Assert.AreEqual(450, _plant.Carry);
            Assert.AreEqual(4_999_995, Vault);
            Assert.AreEqual(90 * Gram - 653 * 9, CrushedGold, "the ore left keeps its own gold");

            Assert.AreEqual(GoldPlantState.Processing, _plant.State, "it worked this minute");
            Assert.AreEqual(0, _plant.PassMinute(), "5 mg of room: 1 kg would be 8 mg with the carry");
            Assert.AreEqual(GoldPlantState.VaultFull, _plant.State);
            long crushedBefore = Crushed;
            long goldBefore = CrushedGold;
            for (int i = 0; i < 60; i++)
            {
                Assert.AreEqual(0, _plant.PassMinute());
            }
            Assert.AreEqual(crushedBefore, Crushed, "the ore waits in the crusher output");
            Assert.AreEqual(goldBefore, CrushedGold, "with its gold");
            Assert.AreEqual(4_999_995, Vault, "nothing added, nothing lost");
            Assert.AreEqual(GoldPlantState.VaultFull, _plant.State);
        }

        [Test]
        public void VaultFillsExactlyToCapacity_WhenTheGoldDividesEvenly()
        {
            Build(20 * Gram);
            PutCrushed(5 * Ton, 50 * Gram); // 10 g/t → 8.5 mg a kg
            Assert.AreEqual(8_500, _plant.PassMinute());
            Assert.AreEqual(8_500, _plant.PassMinute());
            Assert.AreEqual(3_000, _plant.PassMinute(), "3 g of room: 353 kg x 8.5 mg = 3,000.5 mg -> 3,000 mg, 0.5 mg carried (354 kg would be 3,009 mg)");
            Assert.AreEqual(5 * Ton - 2 * Ton - 353, Crushed);
            Assert.AreEqual(500, _plant.Carry);
            Assert.AreEqual(20 * Gram, Vault, "exactly full");
            Assert.AreEqual(0, _plant.PassMinute());
            Assert.AreEqual(GoldPlantState.VaultFull, _plant.State);
        }

        [Test]
        public void FullVault_GoesOnByItself_WhenGoldIsTakenOut()
        {
            Build(10 * Gram);
            PutCrushed(5 * Ton, 50 * Gram);
            for (int i = 0; i < 5; i++)
            {
                _plant.PassMinute();
            }
            Assert.AreEqual(GoldPlantState.VaultFull, _plant.State);
            long left = Crushed;
            Assert.AreEqual(InventoryResult.Success, _inventory.TryRemove(Tx(), _vault, ResourceType.Gold, Vault, "sold"));
            Assert.AreEqual(GoldPlantState.Processing, _plant.State, "room again");
            Assert.Greater(_plant.PassMinute(), 0);
            Assert.Less(Crushed, left);
        }

        [Test]
        public void RandomWork_WithASmallVault_NeverLosesOrMakesGold()
        {
            Build(50 * Gram);
            var random = new Random(85);
            long fedGold = 0;
            long soldGold = 0;
            for (int step = 0; step < 8000; step++)
            {
                int roll = random.Next(12);
                if (roll < 3)
                {
                    long kg = random.Next(1, 3000);
                    if (_inventory.GetFreeSpace(_crusher, ResourceType.CrushedOre) >= kg)
                    {
                        long gold = kg * random.Next(0, 40);
                        PutCrushed(kg, gold);
                        fedGold += gold;
                    }
                }
                else if (roll == 3)
                {
                    long sell = Math.Min(Vault, random.Next(0, 30_000));
                    if (sell > 0)
                    {
                        Assert.AreEqual(InventoryResult.Success, _inventory.TryRemove(Tx(), _vault, ResourceType.Gold, sell, "sold"));
                        soldGold += sell;
                    }
                }
                else
                {
                    _plant.PassMinute();
                }
                long processedGold = fedGold - CrushedGold;
                Assert.GreaterOrEqual(CrushedGold, 0);
                Assert.LessOrEqual(Vault, 50 * Gram, "never over the capacity at step " + step);
                Assert.AreEqual(Vault + soldGold, _plant.GoldMade, "vault + sold = made at step " + step);
                Assert.AreEqual(processedGold * 850, _plant.GoldMade * 1000 + _plant.Carry, "85 % of the processed gold at step " + step);
                if (_plant.State == GoldPlantState.VaultFull)
                {
                    Assert.Less(_inventory.GetFreeSpace(_vault, ResourceType.Gold), 40, "full means not even 1 kg fits (at most 34 mg a kg)");
                }
            }
        }

        [Test]
        public void WindowTexts()
        {
            Assert.AreEqual("Gold Vault", GoldVaultFormat.Title);
            Assert.AreEqual("Storing gold", GoldVaultFormat.StateText(false));
            Assert.AreEqual("Full: sell gold to make room", GoldVaultFormat.StateText(true));
            Assert.AreEqual("153.00 g", GoldVaultFormat.StoredText(153_000));
            Assert.AreEqual("0.00 g", GoldVaultFormat.StoredText(-5));
            Assert.AreEqual("5,000.00 g", GoldVaultFormat.CapacityText(5_000_000));
            Assert.AreEqual("3%", GoldVaultFormat.PercentText(153_000, 5_000_000));
            Assert.AreEqual("99%", GoldVaultFormat.PercentText(4_999_995, 5_000_000), "100% only when completely full");
            Assert.AreEqual("100%", GoldVaultFormat.PercentText(5_000_000, 5_000_000));
            Assert.AreEqual("0%", GoldVaultFormat.PercentText(0, 0));
            Assert.AreEqual(0.5f, GoldVaultFormat.FillRatio(2_500_000, 5_000_000), 1e-6f);
            Assert.AreEqual(1f, GoldVaultFormat.FillRatio(6, 5));
            Assert.AreEqual(0f, GoldVaultFormat.FillRatio(5, 0));
        }
    }
}
