using System.Collections.Generic;
using GoldMineFrontier.Core;
using GoldMineFrontier.Economy;
using GoldMineFrontier.Raid;
using GoldMineFrontier.UI;
using NUnit.Framework;

namespace GoldMineFrontier.Tests.EditMode
{
    /// <summary>
    /// STEP 105 (done criterion: stolen gold ends as recovered or lost, only one of the two) — a caught thief's gold goes back into the
    /// vault with its own transaction, a thief that got away makes the loss final, a theft is settled once, a full vault takes what
    /// fits and the rest waits until there is room, every theft is written down and the gold always adds up.
    /// (금 회수·손실 확정: 회수 또는 손실 하나만, 중복 회수 방지, 창고 부족 시 대기 후 재입고, 도난 기록, 금 총량 보존)
    /// </summary>
    public class GoldRecoveryTests
    {
        private const long Gram = 1000;
        private static readonly GameId T1 = new GameId(EntityKind.Thief, 1);
        private static readonly GameId T2 = new GameId(EntityKind.Thief, 2);

        private Inventory _inventory;
        private StolenGoldLedger _ledger;
        private EventBus _events;
        private GameId _vault;
        private long _nextTx;
        private long _nextStorage;
        private readonly List<GoldRecoveredEvent> _recovered = new List<GoldRecoveredEvent>();
        private readonly List<GoldLostEvent> _lost = new List<GoldLostEvent>();

        [SetUp]
        public void SetUp()
        {
            _nextTx = 0;
            _nextStorage = 0;
            _recovered.Clear();
            _lost.Clear();
            _events = new EventBus();
            _events.Subscribe<GoldRecoveredEvent>(e => _recovered.Add(e));
            _events.Subscribe<GoldLostEvent>(e => _lost.Add(e));
            var setups = new List<StorageSetup> { new StorageSetup("금 창고").Holds(ResourceType.Gold, 200 * Gram) };
            _inventory = new Inventory(_events, setups, () => new GameId(EntityKind.Storage, ++_nextStorage));
            _vault = _inventory.StorageIds[0];
            _ledger = new StolenGoldLedger(_inventory, Tx, 50 * Gram, _events);
        }

        private GameId Tx() => new GameId(EntityKind.Transaction, ++_nextTx);

        private void PutGold(long mg) => Assert.AreEqual(InventoryResult.Success, _inventory.TryAdd(Tx(), _vault, ResourceType.Gold, mg, "test"));

        private void TakeGold(long mg) => Assert.AreEqual(InventoryResult.Success, _inventory.TryRemove(Tx(), _vault, ResourceType.Gold, mg, "test"));

        private long Vault => _inventory.GetAmount(_vault, ResourceType.Gold);

        [Test]
        public void CaughtThief_GivesItsGoldBack_WithItsOwnTransaction()
        {
            PutGold(120 * Gram);
            Assert.IsTrue(_ledger.TrySteal(T1, _vault, out _));
            long stealTx = _nextTx;
            Assert.IsTrue(_ledger.TryRecover(T1, out long back));
            Assert.AreEqual(50 * Gram, back);
            Assert.AreEqual(120 * Gram, Vault, "the vault has all its gold again");
            Assert.AreEqual(stealTx + 1, _nextTx, "one new transaction for the return");
            Assert.AreEqual(0, _ledger.CarriedBy(T1));
            Assert.IsTrue(_ledger.TryGetRecord(T1, out TheftRecord r));
            Assert.AreEqual(StolenGoldOutcome.Recovered, r.Outcome);
            Assert.AreEqual(50 * Gram, r.Stolen);
            Assert.AreEqual(50 * Gram, r.Recovered);
            Assert.AreEqual(0, r.Lost);
            Assert.AreEqual(1, _recovered.Count);
            Assert.AreEqual(50 * Gram, _recovered[0].Milligrams);
            Assert.IsTrue(_ledger.IsBalanced);
        }

        [Test]
        public void ThiefThatGotAway_MakesTheLossFinal()
        {
            PutGold(120 * Gram);
            _ledger.TrySteal(T1, _vault, out _);
            long txBefore = _nextTx;
            Assert.IsTrue(_ledger.TryLose(T1, out long lost));
            Assert.AreEqual(50 * Gram, lost);
            Assert.AreEqual(70 * Gram, Vault, "the gold stays gone");
            Assert.AreEqual(txBefore, _nextTx, "a loss moves no stock");
            Assert.IsTrue(_ledger.TryGetRecord(T1, out TheftRecord r));
            Assert.AreEqual(StolenGoldOutcome.Lost, r.Outcome);
            Assert.AreEqual(50 * Gram, r.Lost);
            Assert.AreEqual(0, r.Recovered);
            Assert.AreEqual(1, _lost.Count);
            Assert.AreEqual(50 * Gram, _ledger.TotalLost);
            Assert.IsTrue(_ledger.IsBalanced);
        }

        [Test]
        public void ATheft_IsSettledOnlyOnce_RecoveredOrLost()
        {
            PutGold(120 * Gram);
            _ledger.TrySteal(T1, _vault, out _);
            _ledger.TrySteal(T2, _vault, out _);
            Assert.IsTrue(_ledger.TryRecover(T1, out _));
            Assert.IsFalse(_ledger.TryRecover(T1, out long again), "no second return");
            Assert.AreEqual(0, again);
            Assert.IsFalse(_ledger.TryLose(T1, out _), "a recovered theft cannot be lost too");
            Assert.IsTrue(_ledger.TryLose(T2, out _));
            Assert.IsFalse(_ledger.TryRecover(T2, out _), "a lost theft cannot be recovered too");
            Assert.IsFalse(_ledger.TryLose(T2, out _));
            Assert.AreEqual(70 * Gram, Vault, "120 - 50 (T1 back) - 50 (T2 lost) + 50");
            Assert.AreEqual(1, _recovered.Count);
            Assert.AreEqual(1, _lost.Count);
            Assert.IsTrue(_ledger.IsBalanced);
        }

        [Test]
        public void ThiefWithoutGold_HasNothingToSettle()
        {
            Assert.IsFalse(_ledger.TryRecover(T1, out _));
            Assert.IsFalse(_ledger.TryLose(T1, out _));
            Assert.AreEqual(0, _ledger.HistoryCount);
            Assert.AreEqual(0, _recovered.Count + _lost.Count);
        }

        [Test]
        public void FullVault_TakesWhatFits_TheRestWaitsUntilThereIsRoom()
        {
            PutGold(100 * Gram);
            _ledger.TrySteal(T1, _vault, out _);
            PutGold(130 * Gram);
            Assert.AreEqual(180 * Gram, Vault);
            Assert.IsTrue(_ledger.TryRecover(T1, out long back));
            Assert.AreEqual(20 * Gram, back, "only 20 g of room");
            Assert.AreEqual(200 * Gram, Vault, "never over capacity");
            Assert.IsTrue(_ledger.TryGetRecord(T1, out TheftRecord r));
            Assert.AreEqual(StolenGoldOutcome.Returning, r.Outcome);
            Assert.AreEqual(30 * Gram, r.Returning);
            Assert.AreEqual(30 * Gram, _ledger.TotalReturning);
            Assert.IsTrue(_ledger.IsBalanced);
            Assert.IsFalse(_ledger.TryLose(T1, out _), "waiting gold is recovered, never lost");

            Assert.AreEqual(0, _ledger.RetryReturns(), "still no room");
            TakeGold(10 * Gram);
            Assert.AreEqual(10 * Gram, _ledger.RetryReturns());
            TakeGold(100 * Gram);
            Assert.AreEqual(20 * Gram, _ledger.RetryReturns());
            Assert.AreEqual(0, _ledger.RetryReturns(), "nothing waits any more");
            Assert.IsTrue(_ledger.TryGetRecord(T1, out r));
            Assert.AreEqual(StolenGoldOutcome.Recovered, r.Outcome);
            Assert.AreEqual(50 * Gram, r.Recovered);
            Assert.AreEqual(0, r.Returning);
            Assert.AreEqual(3, _recovered.Count, "20 g, then 10 g, then 20 g");
            Assert.IsTrue(_ledger.IsBalanced);
        }

        [Test]
        public void TheGoldAlwaysAddsUp_VaultPlusCarriedPlusWaitingPlusLost()
        {
            PutGold(200 * Gram);
            long start = Vault;
            GameId[] thieves = { T1, T2, new GameId(EntityKind.Thief, 3), new GameId(EntityKind.Thief, 4) };
            foreach (GameId t in thieves)
            {
                _ledger.TrySteal(t, _vault, out _);
            }
            Assert.AreEqual(start, Vault + _ledger.TotalCarried);
            _ledger.TryRecover(thieves[0], out _);
            _ledger.TryLose(thieves[1], out _);
            PutGold(_inventory.GetFreeSpace(_vault, ResourceType.Gold));
            long filled = Vault - (start - 150 * Gram);
            _ledger.TryRecover(thieves[2], out _);
            Assert.AreEqual(start + filled, Vault + _ledger.TotalCarried + _ledger.TotalReturning + _ledger.TotalLost);
            Assert.AreEqual(_ledger.TotalStolen, _ledger.TotalRecovered + _ledger.TotalReturning + _ledger.TotalLost + _ledger.TotalCarried);
            Assert.AreEqual(4, _ledger.HistoryCount, "every theft written down");
            Assert.IsTrue(_ledger.IsBalanced);
        }

        [Test]
        public void SettledThief_CannotStealAgain()
        {
            PutGold(120 * Gram);
            _ledger.TrySteal(T1, _vault, out _);
            _ledger.TryRecover(T1, out _);
            Assert.IsTrue(_ledger.HasStolen(T1));
            Assert.IsFalse(_ledger.TrySteal(T1, _vault, out _), "one theft a thief");
            Assert.AreEqual(120 * Gram, Vault);
        }

        [Test]
        public void NewGame_ClearsTheRecords()
        {
            PutGold(120 * Gram);
            _ledger.TrySteal(T1, _vault, out _);
            _ledger.TryLose(T1, out _);
            _ledger.ResetToNewGame();
            Assert.AreEqual(0, _ledger.HistoryCount);
            Assert.AreEqual(0, _ledger.TotalLost);
            Assert.IsTrue(_ledger.IsBalanced);
        }

        [Test]
        public void NoticeTexts()
        {
            Assert.AreEqual("Recovered 50.00 g!", RaidFormat.RecoveredText(50 * Gram));
            Assert.AreEqual("Thief escaped with 50.00 g!", RaidFormat.LostText(50 * Gram));
        }
    }
}
