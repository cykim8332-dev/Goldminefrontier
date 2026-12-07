using System.Collections.Generic;
using GoldMineFrontier.Core;
using GoldMineFrontier.Economy;
using NUnit.Framework;

namespace GoldMineFrontier.Tests.EditMode
{
    /// <summary>
    /// STEP 040: the wallet — add, spend, affordability, cost checks, failed transactions change nothing,
    /// no duplicate transactions, events after the change, limits, save round trip.
    /// (지갑: 입금·출금·구매 가능 여부·금액 검사·실패 시 그대로·중복 거래 방지·변경 후 알림·한계·저장)
    /// </summary>
    public class WalletTests
    {
        private EventBus _bus;
        private List<MoneyChangedEvent> _events;
        private Wallet _wallet;
        private long _nextTx;

        [SetUp]
        public void SetUp()
        {
            _bus = new EventBus();
            _events = new List<MoneyChangedEvent>();
            _bus.Subscribe<MoneyChangedEvent>(e => _events.Add(e));
            _wallet = new Wallet(_bus, 10_000, Money.MaxAmount);
            _nextTx = 0;
        }

        private GameId Tx() => new GameId(EntityKind.Transaction, ++_nextTx);

        [Test]
        public void StartsWithStartingMoney()
        {
            Assert.AreEqual(10_000, _wallet.Balance);
            Assert.AreEqual(Money.MaxAmount, _wallet.MaxBalance);
            Assert.AreEqual(0, _events.Count);
        }

        [Test]
        public void Add_And_Spend_ChangeBalance_AndPublishAfterChange()
        {
            long seenInHandler = -1;
            _bus.Subscribe<MoneyChangedEvent>(e => seenInHandler = _wallet.Balance);

            GameId sale = Tx();
            Assert.AreEqual(MoneyResult.Success, _wallet.TryAdd(sale, 765, "sale.gold"));
            Assert.AreEqual(10_765, _wallet.Balance);
            Assert.AreEqual(10_765, seenInHandler, "listeners see the new balance (event comes after the change)");

            Assert.AreEqual(MoneyResult.Success, _wallet.TrySpend(Tx(), 5_000, "purchase.equipment"));
            Assert.AreEqual(5_765, _wallet.Balance);

            Assert.AreEqual(2, _events.Count);
            Assert.AreEqual(10_000, _events[0].OldBalance);
            Assert.AreEqual(10_765, _events[0].NewBalance);
            Assert.AreEqual(765, _events[0].Delta);
            Assert.AreEqual(sale, _events[0].TransactionId);
            Assert.AreEqual("sale.gold", _events[0].Reason);
            Assert.AreEqual(-5_000, _events[1].Delta);
        }

        [Test]
        public void CanAfford_ChecksBalanceAndAmount()
        {
            Assert.IsTrue(_wallet.CanAfford(10_000));
            Assert.IsTrue(_wallet.CanAfford(0));
            Assert.IsFalse(_wallet.CanAfford(10_001));
            Assert.IsFalse(_wallet.CanAfford(-1));
            Assert.IsFalse(_wallet.CanAfford(Money.MaxAmount + 1));
        }

        [Test]
        public void NotEnoughMoney_ChangesNothing_AndCanBeRetried()
        {
            GameId purchase = Tx();
            Assert.AreEqual(MoneyResult.InsufficientFunds, _wallet.TrySpend(purchase, 10_001, "purchase.equipment"));
            Assert.AreEqual(10_000, _wallet.Balance, "balance never goes negative");
            Assert.AreEqual(0, _events.Count, "failed changes are not announced");
            Assert.IsFalse(_wallet.IsProcessed(purchase), "a failed transaction is not used up");

            _wallet.TryAdd(Tx(), 1, "sale.gold");
            Assert.AreEqual(MoneyResult.Success, _wallet.TrySpend(purchase, 10_001, "purchase.equipment"), "same id works once affordable");
            Assert.AreEqual(0, _wallet.Balance);
        }

        [Test]
        public void SameTransaction_IsAppliedOnlyOnce()
        {
            GameId sale = Tx();
            Assert.AreEqual(MoneyResult.Success, _wallet.TryAdd(sale, 500, "sale.gold"));
            Assert.AreEqual(MoneyResult.DuplicateTransaction, _wallet.TryAdd(sale, 500, "sale.gold"));
            Assert.AreEqual(MoneyResult.DuplicateTransaction, _wallet.TrySpend(sale, 100, "wage"), "an id cannot be reused for anything");
            Assert.AreEqual(10_500, _wallet.Balance, "paid once");
            Assert.AreEqual(1, _events.Count);
        }

        [Test]
        public void InvalidCosts_AreRefused()
        {
            Assert.AreEqual(MoneyResult.InvalidAmount, _wallet.TrySpend(Tx(), 0, "wage"));
            Assert.AreEqual(MoneyResult.InvalidAmount, _wallet.TrySpend(Tx(), -100, "wage"), "a negative cost would add money");
            Assert.AreEqual(MoneyResult.InvalidAmount, _wallet.TryAdd(Tx(), -100, "sale.gold"));
            Assert.AreEqual(MoneyResult.InvalidAmount, _wallet.TryAdd(Tx(), Money.MaxAmount + 1, "sale.gold"));
            Assert.AreEqual(MoneyResult.InvalidAmount, _wallet.TryAdd(Tx(), long.MaxValue, "sale.gold"));
            Assert.AreEqual(MoneyResult.MissingReason, _wallet.TryAdd(Tx(), 10, ""));
            Assert.AreEqual(MoneyResult.MissingReason, _wallet.TryAdd(Tx(), 10, "  "));
            Assert.AreEqual(MoneyResult.InvalidTransactionId, _wallet.TryAdd(GameId.None, 10, "sale.gold"));
            Assert.AreEqual(MoneyResult.InvalidTransactionId, _wallet.TryAdd(new GameId(EntityKind.Worker, 1), 10, "sale.gold"));
            Assert.AreEqual(10_000, _wallet.Balance);
            Assert.AreEqual(0, _events.Count);
        }

        [Test]
        public void Maximum_IsNeverPassed()
        {
            var small = new Wallet(_bus, 900, 1_000);
            Assert.AreEqual(MoneyResult.ExceedsMaximum, small.TryAdd(Tx(), 101, "sale.gold"));
            Assert.AreEqual(900, small.Balance);
            Assert.AreEqual(MoneyResult.Success, small.TryAdd(Tx(), 100, "sale.gold"));
            Assert.AreEqual(1_000, small.Balance);

            var full = new Wallet(null, Money.MaxAmount, Money.MaxAmount);
            Assert.AreEqual(MoneyResult.ExceedsMaximum, full.TryAdd(Tx(), Money.MaxAmount, "sale.gold"), "no overflow even at the top");
            Assert.AreEqual(Money.MaxAmount, full.Balance);
        }

        [Test]
        public void ManySpends_KeepExactTotal()
        {
            for (int i = 0; i < 100; i++)
            {
                _wallet.TrySpend(Tx(), 99, "wage");
            }
            Assert.AreEqual(100, _wallet.Balance, "10,000 - 100 × 99 exactly");
            Assert.AreEqual(MoneyResult.InsufficientFunds, _wallet.TrySpend(Tx(), 101, "wage"));
            Assert.AreEqual(100, _wallet.Balance);
        }

        [Test]
        public void OldTransactions_AreForgotten_ButStillRefused()
        {
            GameId first = Tx();
            _wallet.TryAdd(first, 1, "test");
            for (int i = 0; i < Wallet.RememberedTransactions + 10; i++)
            {
                _wallet.TryAdd(Tx(), 1, "test");
            }
            Assert.AreEqual(Wallet.RememberedTransactions, _wallet.RememberedCount, "memory stays bounded");
            Assert.IsTrue(_wallet.IsProcessed(first));
            Assert.AreEqual(MoneyResult.DuplicateTransaction, _wallet.TryAdd(first, 1, "test"), "a forgotten old id is still refused");
        }

        [Test]
        public void Constructor_RejectsInvalidSettings()
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(() => new Wallet(null, -1, 1_000));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => new Wallet(null, 2_000, 1_000));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => new Wallet(null, 0, 0));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => new Wallet(null, 0, Money.MaxAmount + 1));
        }

        [Test]
        public void Save_RoundTrip_RestoresBalanceAndUsedIds()
        {
            GameId used = Tx();
            _wallet.TryAdd(used, 2_345, "sale.gold");
            _wallet.TrySpend(Tx(), 345, "wage");
            Assert.AreEqual("economy.wallet", _wallet.SaveKey);
            string json = _wallet.CaptureJson();

            var loaded = new Wallet(null, 10_000, Money.MaxAmount);
            Assert.IsTrue(loaded.TryValidateJson(json, 1, out string error), error);
            loaded.RestoreJson(json, 1);
            Assert.AreEqual(12_000, loaded.Balance);
            Assert.IsTrue(loaded.IsProcessed(used), "a transaction paid before saving cannot be paid again after loading");

            loaded.ResetToNewGame();
            Assert.AreEqual(10_000, loaded.Balance);
            Assert.IsFalse(loaded.IsProcessed(used));
        }

        [Test]
        public void Save_BrokenData_IsRefused_WithoutChanges()
        {
            Assert.IsFalse(_wallet.TryValidateJson("{\"balance\":-5}", 1, out _), "negative balance");
            Assert.IsFalse(_wallet.TryValidateJson("{\"balance\":1000000000000}", 1, out _), "above the maximum");
            Assert.IsFalse(_wallet.TryValidateJson("{\"balance\":5,\"recentTransactions\":[3,3]}", 1, out _), "repeated id");
            Assert.IsFalse(_wallet.TryValidateJson("{\"balance\":5,\"recentTransactions\":[0]}", 1, out _), "invalid id");
            Assert.IsFalse(_wallet.TryValidateJson("{\"balance\":5,\"forgottenUpTo\":-1}", 1, out _));
            Assert.IsFalse(_wallet.TryValidateJson("", 1, out _));
            Assert.IsFalse(_wallet.TryValidateJson("not json", 1, out _));
            Assert.IsFalse(_wallet.TryValidateJson("{\"balance\":5}", 2, out _), "newer layout version");
            Assert.AreEqual(10_000, _wallet.Balance, "validation never changes the wallet");
        }
    }
}
