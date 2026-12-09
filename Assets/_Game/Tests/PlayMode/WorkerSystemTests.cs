using System.Collections;
using GoldMineFrontier.Core;
using GoldMineFrontier.Workers;
using NUnit.Framework;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GoldMineFrontier.Tests.PlayMode
{
    /// <summary>
    /// STEP 052: the worker system in the real scene — under GameBootstrap after the domains, starts with no workers,
    /// gives workers ids from the game's id generator and announces changes on the game's EventBus.
    /// (광부 시스템: 장면의 GameBootstrap 아래, 빈 명부로 시작, 게임 ID·게임 버스 알림)
    /// </summary>
    public class WorkerSystemTests
    {
        private WorkerSystem _system;
        private int _events;

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            yield return SceneManager.LoadSceneAsync("TestMine", LoadSceneMode.Single);
            yield return null;
            _system = WorkerSystem.Current;
            Assert.IsNotNull(_system, "Workers started");
            _system.Roster.ResetToNewGame(); // the system outlives scene loads; start every test from a new game
            _system.Market.ResetToNewGame();
            _events = 0;
            GameBootstrap.Instance.Events.Subscribe<WorkerChangedEvent>(OnWorker);
        }

        [TearDown]
        public void TearDown()
        {
            if (GameBootstrap.Instance != null)
            {
                GameBootstrap.Instance.Events.Unsubscribe<WorkerChangedEvent>(OnWorker);
            }
            WorkerSystem.Current?.Roster.ResetToNewGame();
            GoldMineFrontier.Economy.EconomySystem.Current?.Wallet?.ResetToNewGame();
        }

        private void OnWorker(WorkerChangedEvent e) => _events++;

        [Test]
        public void WorkerSystem_IsSetUp_AfterTheDomains_WithNoWorkers()
        {
            Assert.AreSame(GameBootstrap.Instance.transform, _system.transform.parent, "child of GameBootstrap");
            Assert.AreEqual(SystemInitOrder.DependentDomains, _system.InitOrder, "starts after mining");
            Assert.AreEqual(0, _system.Roster.Count, "a new game has no workers yet (hiring: STEP 057)");
            Assert.IsNotNull(_system.FindType("worker.rookie"), "the rookie card is known for loading saves");
            foreach (string key in new[] { "worker.strong", "worker.enduring", "worker.veteran", "worker.technician" })
            {
                Assert.IsNotNull(_system.FindType(key), key + " is known (STEP 054)");
            }
            Assert.IsNull(_system.FindType("worker.ghost"));
            Assert.IsTrue(_system.Rules.IsValid, "worker rules card loaded (STEP 053)");
            Assert.AreEqual("worker.rules", _system.RulesCard.DefinitionId);
            Assert.AreEqual(1000, WorkerAbility.MiningEfficiency(_system.Rules, new WorkerStats(50, 50, 50, 50)), "an average worker mines at 100%");
            Assert.IsNotNull(_system.Candidates, "candidate generator ready (STEP 055)");
            Assert.AreEqual(5, _system.Candidates.Types.Count);
            GameId candidateId = _system.NewCandidateId();
            Assert.AreEqual(EntityKind.Candidate, candidateId.Kind);
            WorkerCandidate candidate = _system.Candidates.Generate(new GameRandom(1), candidateId);
            Assert.IsTrue(candidate.IsValid, candidate.ToString());
        }

        [Test]
        public void Market_HasFourCandidates_AndRefreshesAtTheStartOfADay()
        {
            RecruitmentMarket market = _system.Market;
            Assert.IsNotNull(market, "hiring market ready (STEP 056)");
            Assert.AreEqual(4, market.Size);
            Assert.AreEqual(1, market.RefreshDays);
            Assert.AreEqual(4, market.Count, "a new game starts with a full list");
            foreach (WorkerCandidate c in market.Candidates)
            {
                Assert.IsTrue(c.IsValid, c.ToString());
            }
            Assert.AreEqual(GameTimeSystem.Current.Clock.Day + 1, market.NextRefreshDay);

            int refreshed = 0;
            System.Action<RecruitmentChangedEvent> onMarket = e => { if (e.Change == RecruitmentChange.Refreshed) refreshed++; };
            GameBootstrap.Instance.Events.Subscribe(onMarket);
            try
            {
                GameId first = market.Candidates[0].Id;
                Assert.IsTrue(market.TryRemoveCandidate(first));
                Assert.AreEqual(3, market.Count);
                int day = market.NextRefreshDay;
                GameBootstrap.Instance.Events.Publish(new GameDayStartedEvent(day, 0));
                Assert.AreEqual(1, refreshed, "the game bus day event brings a new list");
                Assert.AreEqual(4, market.Count);
                Assert.AreEqual(day + 1, market.NextRefreshDay);
                Assert.IsFalse(market.TryGet(first, out _));
            }
            finally
            {
                GameBootstrap.Instance.Events.Unsubscribe(onMarket);
            }
        }

        [Test]
        public void Hiring_PaysFromTheGameWallet_AndAddsTheWorker()
        {
            WorkerHiring hiring = _system.Hiring;
            Assert.IsNotNull(hiring, "hiring ready (STEP 057)");
            Assert.AreEqual(8, hiring.MaxWorkers);
            GoldMineFrontier.Economy.Wallet wallet = GoldMineFrontier.Economy.EconomySystem.Current.Wallet;
            wallet.ResetToNewGame();
            long before = wallet.Balance;
            WorkerCandidate c = _system.Market.Candidates[0];
            int hired = 0;
            System.Action<WorkerHiredEvent> onHired = e => hired++;
            GameBootstrap.Instance.Events.Subscribe(onHired);
            try
            {
                Assert.AreEqual(HireResult.Success, hiring.TryHire(c.Id, out GameId workerId));
                Assert.AreEqual(HireResult.CandidateNotAvailable, hiring.TryHire(c.Id, out _), "second tap");
                Assert.AreEqual(before - c.HireCost, wallet.Balance, "paid once from the game wallet");
                Assert.IsTrue(_system.Roster.Contains(workerId));
                Assert.AreEqual(1, _system.Roster.Count);
                Assert.AreEqual(3, _system.Market.Count);
                Assert.AreEqual(1, hired, "announced once on the game bus");
            }
            finally
            {
                GameBootstrap.Instance.Events.Unsubscribe(onHired);
            }
        }

        [Test]
        public void AddingWorkers_UsesGameIds_AndTheGameBus()
        {
            WorkerRoster roster = _system.Roster;
            Assert.AreEqual(WorkerResult.Success, roster.TryAddWorker(_system.FindType("worker.rookie"), "Jack Miller",
                new WorkerStats(50, 50, 20, 20), 100, out GameId a));
            Assert.AreEqual(WorkerResult.Success, roster.TryAddWorker(_system.FindType("worker.rookie"), "Rosa Diaz",
                new WorkerStats(40, 60, 30, 10), 90, out GameId b));

            Assert.AreEqual(EntityKind.Worker, a.Kind);
            Assert.AreNotEqual(a, b);
            Assert.AreEqual(2, _events, "announced on the game's EventBus");
            Assert.AreEqual(190, roster.TotalDailySalary);
        }
    }
}
