using System.Collections;
using GoldMineFrontier.Core;
using GoldMineFrontier.Economy;
using NUnit.Framework;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GoldMineFrontier.Tests.PlayMode
{
    /// <summary>
    /// STEP 040: the economy system in the real scene — set up under GameBootstrap, starts with $10,000 from the
    /// settings card, issues fresh transaction ids, announces changes on the game's EventBus.
    /// (중앙 경제 시스템: 시작 담당 아래, 설정 카드의 $10,000로 시작, 새 거래 번호 발급, 게임 버스에 자금 알림)
    /// </summary>
    public class EconomySystemTests
    {
        private EconomySystem _economy;
        private int _moneyEvents;
        private MoneyChangedEvent _lastEvent;

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            yield return SceneManager.LoadSceneAsync("TestMine", LoadSceneMode.Single);
            yield return null;
            _economy = EconomySystem.Current;
            Assert.IsNotNull(_economy, "Economy started");
            _economy.Wallet.ResetToNewGame(); // other tests may have spent money
            _moneyEvents = 0;
            GameBootstrap.Instance.Events.Subscribe<MoneyChangedEvent>(OnMoney);
        }

        [TearDown]
        public void TearDown()
        {
            if (GameBootstrap.Instance != null)
            {
                GameBootstrap.Instance.Events.Unsubscribe<MoneyChangedEvent>(OnMoney);
            }
            if (EconomySystem.Current != null)
            {
                EconomySystem.Current.Wallet.ResetToNewGame();
            }
        }

        private void OnMoney(MoneyChangedEvent e)
        {
            _moneyEvents++;
            _lastEvent = e;
        }

        [Test]
        public void EconomySystem_IsSetUp_WithStartingMoney()
        {
            Assert.AreSame(GameBootstrap.Instance.transform, _economy.transform.parent, "child of GameBootstrap");
            Assert.AreEqual(SystemInitOrder.Economy, _economy.InitOrder);
            Assert.Greater(_economy.InitOrder, SystemInitOrder.Time, "starts after the clock");
            Assert.IsNotNull(_economy.Definition, "uses the economy settings card");
            Assert.AreEqual(10_000, _economy.Wallet.Balance, "starting money $10,000 (STEP 039)");
            Assert.AreEqual(_economy.Definition.MaxMoney, _economy.Wallet.MaxBalance);
        }

        [Test]
        public void EarnAndSpend_UseNewTransactionIds_AndPublishOnGameBus()
        {
            Assert.AreEqual(MoneyResult.Success, _economy.TryEarn(1_500, "sale.gold", out GameId first));
            Assert.AreEqual(MoneyResult.Success, _economy.TrySpend(2_000, "purchase.equipment", out GameId second));
            Assert.AreEqual(EntityKind.Transaction, first.Kind);
            Assert.AreNotEqual(first, second, "every call gets its own transaction id");
            Assert.Greater(second.Value, first.Value);
            Assert.AreEqual(9_500, _economy.Wallet.Balance);
            Assert.AreEqual(2, _moneyEvents, "HUD and statistics hear every change");
            Assert.AreEqual(second, _lastEvent.TransactionId);
            Assert.AreEqual(-2_000, _lastEvent.Delta);
        }

        [Test]
        public void NotEnoughMoney_IsRefused_WithoutEvent()
        {
            Assert.IsFalse(_economy.Wallet.CanAfford(10_001));
            Assert.AreEqual(MoneyResult.InsufficientFunds, _economy.TrySpend(10_001, "purchase.equipment", out _));
            Assert.AreEqual(10_000, _economy.Wallet.Balance);
            Assert.AreEqual(0, _moneyEvents);
        }

        [Test]
        public void RepeatedRequest_WithSameId_PaysOnce()
        {
            GameId sale = _economy.NewTransactionId();
            Assert.AreEqual(MoneyResult.Success, _economy.Wallet.TryAdd(sale, 300, "sale.gold"));
            Assert.AreEqual(MoneyResult.DuplicateTransaction, _economy.Wallet.TryAdd(sale, 300, "sale.gold"));
            Assert.AreEqual(10_300, _economy.Wallet.Balance);
            Assert.AreEqual(1, _moneyEvents);
        }
    }
}
