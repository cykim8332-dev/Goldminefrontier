using System;
using System.Collections.Generic;
using GoldMineFrontier.Core;
using GoldMineFrontier.Economy;
using GoldMineFrontier.UI;
using NUnit.Framework;

namespace GoldMineFrontier.Tests.EditMode
{
    /// <summary>
    /// STEP 086 (done criterion: the gold sold and the money gained match exactly) — a fixed $60 a gram, only whole dollars' worth
    /// (50 mg steps; the rest stays in the vault), checks before anything changes (amount, gold in the vault, wallet maximum), the same
    /// transaction id never sells twice, and thousands of random sales keep gold and money in step. Also the sell button texts.
    /// (금 판매: 판매량 × 가격 = 늘어난 돈, $1 단위, 거부 시 변화 없음, 중복 판매 방지, 무작위 검사, 버튼 글자)
    /// </summary>
    public class GoldSaleTests
    {
        private const long Gram = 1000;
        private const long StartMoney = 10_000;

        private Inventory _inventory;
        private Wallet _wallet;
        private GoldSale _sale;
        private GameId _vault;
        private long _nextTx;
        private long _nextStorage;

        private void Build(long price, long maxMoney = 999_999_999_999)
        {
            _nextTx = 0;
            _nextStorage = 0;
            var setups = new List<StorageSetup> { new StorageSetup("금 창고").Holds(ResourceType.Gold, 5_000 * Gram) };
            var events = new EventBus();
            _inventory = new Inventory(events, setups, () => new GameId(EntityKind.Storage, ++_nextStorage));
            _vault = _inventory.StorageIds[0];
            _wallet = new Wallet(events, StartMoney, maxMoney);
            _sale = new GoldSale(_inventory, _wallet, () => _vault, Tx, price);
        }

        [SetUp]
        public void SetUp() => Build(60);

        private GameId Tx() => new GameId(EntityKind.Transaction, ++_nextTx);

        private void PutGold(long mg) =>
            Assert.AreEqual(InventoryResult.Success, _inventory.TryAdd(Tx(), _vault, ResourceType.Gold, mg, "test"));

        private long Vault => _inventory.GetAmount(_vault, ResourceType.Gold);

        [Test]
        public void TruckLoadOfGold_SellsFor4590Dollars()
        {
            PutGold(76_500);
            Assert.AreEqual(60, _sale.PricePerGram);
            Assert.AreEqual(50, _sale.StepMilligrams, "50 mg = $3 at $60/g");
            Assert.AreEqual(GoldSaleResult.Success, _sale.TrySell(Tx(), 76_500, out long dollars));
            Assert.AreEqual(4_590, dollars, "76.50 g x $60");
            Assert.AreEqual(StartMoney + 4_590, _wallet.Balance);
            Assert.AreEqual(0, Vault);
        }

        [Test]
        public void OnlyWholeDollarsWorth_IsSold_TheRestStaysInTheVault()
        {
            PutGold(76_530);
            Assert.AreEqual(76_500, _sale.SellableMilligrams(76_530), "30 mg is worth $1.80: it stays");
            Assert.AreEqual(GoldSaleResult.InvalidAmount, _sale.TrySell(Tx(), 76_530, out _), "not a whole number of dollars");
            Assert.AreEqual(76_530, Vault, "refused: nothing changed");
            Assert.AreEqual(StartMoney, _wallet.Balance);
            Assert.AreEqual(GoldSaleResult.Success, _sale.TrySell(Tx(), _sale.SellableMilligrams(Vault), out long dollars));
            Assert.AreEqual(4_590, dollars);
            Assert.AreEqual(30, Vault);
            Assert.AreEqual(0, _sale.SellableMilligrams(Vault));
            Assert.AreEqual(0, _sale.SellableMilligrams(-5));
            Assert.AreEqual(0, _sale.SellableMilligrams(1_000_000), "never more than the vault holds (rounded down)");
        }

        [Test]
        public void BadSales_AreRefused_WithoutChangingAnything()
        {
            PutGold(50 * Gram);
            Assert.AreEqual(GoldSaleResult.InvalidAmount, _sale.TrySell(Tx(), 0, out _));
            Assert.AreEqual(GoldSaleResult.InvalidAmount, _sale.TrySell(Tx(), -100, out _));
            Assert.AreEqual(GoldSaleResult.NotEnoughGold, _sale.TrySell(Tx(), 100 * Gram, out _), "only 50 g in the vault");
            Assert.AreEqual(GoldSaleResult.NoVault, _sale.TrySell(GameId.None, 50 * Gram, out _), "bad transaction id");
            Assert.AreEqual(GoldSaleResult.NoVault, _sale.TrySell(new GameId(EntityKind.Storage, 7), 50 * Gram, out _), "not a transaction id");
            Assert.AreEqual(50 * Gram, Vault);
            Assert.AreEqual(StartMoney, _wallet.Balance);

            var noVault = new GoldSale(_inventory, _wallet, () => GameId.None, Tx, 60);
            Assert.AreEqual(GoldSaleResult.NoVault, noVault.Check(50 * Gram));
            Assert.AreEqual(0, noVault.GoldInVault);
            Assert.Throws<ArgumentOutOfRangeException>(() => new GoldSale(_inventory, _wallet, () => _vault, Tx, 0));
        }

        [Test]
        public void SaleThatWouldPassTheMoneyMaximum_IsRefused()
        {
            Build(60, StartMoney + 1_000);
            PutGold(50 * Gram); // $3,000
            Assert.AreEqual(GoldSaleResult.WalletFull, _sale.Check(50 * Gram));
            Assert.AreEqual(GoldSaleResult.WalletFull, _sale.TrySell(Tx(), 50 * Gram, out long dollars));
            Assert.AreEqual(0, dollars);
            Assert.AreEqual(50 * Gram, Vault, "the gold is not taken");
            Assert.AreEqual(StartMoney, _wallet.Balance);
            Assert.AreEqual(GoldSaleResult.Success, _sale.TrySell(Tx(), 16_650, out dollars), "$999 fits");
            Assert.AreEqual(999, dollars);
        }

        [Test]
        public void TheSameSale_IsNeverDoneTwice()
        {
            PutGold(200 * Gram);
            GameId tx = Tx();
            Assert.AreEqual(GoldSaleResult.Success, _sale.TrySell(tx, 100 * Gram, out long dollars));
            Assert.AreEqual(6_000, dollars);
            Assert.AreEqual(GoldSaleResult.DuplicateTransaction, _sale.TrySell(tx, 100 * Gram, out dollars), "a repeated request");
            Assert.AreEqual(0, dollars);
            Assert.AreEqual(100 * Gram, Vault);
            Assert.AreEqual(StartMoney + 6_000, _wallet.Balance);

            GameId usedByWallet = Tx();
            Assert.AreEqual(MoneyResult.Success, _wallet.TryAdd(usedByWallet, 1, "test"));
            Assert.AreEqual(GoldSaleResult.DuplicateTransaction, _sale.TrySell(usedByWallet, 50, out _), "an id the wallet already used");
            Assert.AreEqual(100 * Gram, Vault);
        }

        [Test]
        public void OtherPrices_StillPayExactWholeDollars()
        {
            Build(125); // 8 mg = $1
            Assert.AreEqual(8, _sale.StepMilligrams);
            PutGold(1_001);
            Assert.AreEqual(1_000, _sale.SellableMilligrams(Vault));
            Assert.AreEqual(GoldSaleResult.Success, _sale.TrySell(Tx(), 1_000, out long dollars));
            Assert.AreEqual(125, dollars);

            Build(7); // 1 g = $7: only whole grams
            Assert.AreEqual(1_000, _sale.StepMilligrams);
            PutGold(2_999);
            Assert.AreEqual(2_000, _sale.SellableMilligrams(Vault));
            Assert.AreEqual(GoldSaleResult.Success, _sale.TrySell(Tx(), 2_000, out dollars));
            Assert.AreEqual(14, dollars);
            Assert.AreEqual(999, Vault);
        }

        [Test]
        public void RandomSales_MoneyGained_EqualsGoldSoldTimesPrice()
        {
            var random = new Random(86);
            long added = 0, sold = 0;
            for (int step = 0; step < 6000; step++)
            {
                if (random.Next(3) == 0)
                {
                    long mg = random.Next(0, 200_000);
                    if (_inventory.GetFreeSpace(_vault, ResourceType.Gold) >= mg && mg > 0)
                    {
                        PutGold(mg);
                        added += mg;
                    }
                }
                else
                {
                    long ask = random.Next(-10, 300_000);
                    long amount = random.Next(2) == 0 ? ask : _sale.SellableMilligrams(ask);
                    GoldSaleResult result = _sale.TrySell(Tx(), amount, out long dollars);
                    if (result == GoldSaleResult.Success)
                    {
                        Assert.AreEqual(0, amount % 50, "whole dollars only");
                        Assert.AreEqual(amount * 60 / 1000, dollars, "exact money at step " + step);
                        sold += amount;
                    }
                    else
                    {
                        Assert.AreEqual(0, dollars);
                    }
                }
                Assert.AreEqual(added, Vault + sold, "gold in = vault + sold at step " + step);
                Assert.AreEqual(StartMoney * 1000 + sold * 60, _wallet.Balance * 1000, "money = start + sold x $60 at step " + step);
            }
            Assert.Greater(sold, 0);
        }

        [Test]
        public void SellButtonTexts()
        {
            Assert.AreEqual("Sell 100 g ($6,000)", GoldVaultFormat.SellSomeText(GoldSaleResult.Success, 100_000, 6_000));
            Assert.AreEqual("Not enough gold", GoldVaultFormat.SellSomeText(GoldSaleResult.NotEnoughGold, 100_000, 6_000));
            Assert.AreEqual("Money is full", GoldVaultFormat.SellSomeText(GoldSaleResult.WalletFull, 100_000, 6_000));
            Assert.AreEqual("Sell all ($4,590)", GoldVaultFormat.SellAllText(GoldSaleResult.Success, 4_590));
            Assert.AreEqual("No gold to sell", GoldVaultFormat.SellAllText(GoldSaleResult.NotEnoughGold, 0));
            Assert.AreEqual("No gold vault", GoldVaultFormat.SellAllText(GoldSaleResult.NoVault, 0));
        }
    }
}
