using System.Collections.Generic;
using System.Linq;
using GoldMineFrontier.Core;
using GoldMineFrontier.Data;
using GoldMineFrontier.Economy;
using GoldMineFrontier.Workers;
using NUnit.Framework;
using UnityEditor;

namespace GoldMineFrontier.Tests.EditMode
{
    /// <summary>
    /// STEP 057: hiring — checks first, pays the hire cost exactly once, adds the worker with the candidate's values, removes the
    /// candidate; refused hires (gone, roster full at 8, not enough money, broken candidate, hire inside a hire) change nothing;
    /// repeated taps never pay twice.
    /// (광부 채용 거래: 비용 한 번만, 광부 등록, 후보 제거, 실패하면 그대로, 연속 클릭에도 한 번만)
    /// </summary>
    public class WorkerHiringTests
    {
        private const string Folder = "Assets/_Game/Data/Configs/Workers/";
        private static readonly string[] TypeFiles = { "Rookie", "Strong", "Enduring", "Technician", "Veteran" };

        private WorkerRulesDefinition _rulesCard;
        private CandidateGenerator _generator;
        private Dictionary<string, WorkerTypeDefinition> _types;
        private long _nextId;
        private int _day;
        private EventBus _bus;
        private Wallet _wallet;
        private WorkerRoster _roster;
        private RecruitmentMarket _market;
        private WorkerHiring _hiring;
        private List<WorkerHiredEvent> _hired;

        [SetUp]
        public void SetUp()
        {
            _rulesCard = AssetDatabase.LoadAssetAtPath<WorkerRulesDefinition>(Folder + "WorkerRules_Default.asset");
            Assert.IsTrue(WorkerRules.TryFrom(_rulesCard, out WorkerRules rules));
            List<WorkerTypeDefinition> types = TypeFiles.Select(f => AssetDatabase.LoadAssetAtPath<WorkerTypeDefinition>(Folder + "WorkerType_" + f + ".asset")).ToList();
            _types = types.ToDictionary(t => t.DefinitionId);
            _generator = new CandidateGenerator(rules, types, AssetDatabase.LoadAssetAtPath<WorkerNamesDefinition>(Folder + "WorkerNames_English.asset"));
            _nextId = 0;
            _day = 1;
            _bus = new EventBus();
            _hired = new List<WorkerHiredEvent>();
            _bus.Subscribe<WorkerHiredEvent>(e => _hired.Add(e));
            Build(10000, 8);
        }

        private void Build(long money, int maxWorkers)
        {
            _wallet = new Wallet(_bus, money, Money.MaxAmount);
            _roster = new WorkerRoster(_bus, () => new GameId(EntityKind.Worker, ++_nextId), Find);
            _market = new RecruitmentMarket(_generator, 4, 1, () => new GameId(EntityKind.Candidate, ++_nextId), () => 57UL, () => _day,
                _roster.HasWorkerNamed, Find, _bus);
            _hiring = new WorkerHiring(_market, _roster, _wallet, () => new GameId(EntityKind.Transaction, ++_nextId), maxWorkers, _bus);
        }

        private WorkerTypeDefinition Find(string key) => key != null && _types.TryGetValue(key, out WorkerTypeDefinition t) ? t : null;

        // Hires everyone on today's list, then moves to the next day; stops after `count` hires.
        private void HireMany(int count)
        {
            int done = 0;
            while (done < count)
            {
                if (_market.Count == 0)
                {
                    _market.OnDayStarted(++_day);
                }
                Assert.AreEqual(HireResult.Success, _hiring.TryHire(_market.Candidates[0].Id, out _));
                done++;
            }
        }

        [Test]
        public void RulesCard_AllowsEightWorkers()
        {
            Assert.AreEqual(8, _rulesCard.MaxWorkers, "developer decision: at most 8 hired workers");
            Assert.IsEmpty(_rulesCard.Validate());
        }

        [Test]
        public void Hire_PaysOnce_AddsTheWorker_AndRemovesTheCandidate()
        {
            WorkerCandidate c = _market.Candidates[1];
            int moneyEvents = 0;
            _bus.Subscribe<MoneyChangedEvent>(e => moneyEvents++);
            Assert.AreEqual(HireResult.Success, _hiring.CheckHire(c.Id));
            Assert.AreEqual(10000, _wallet.Balance, "checking changes nothing");

            Assert.AreEqual(HireResult.Success, _hiring.TryHire(c.Id, out GameId workerId));

            Assert.AreEqual(10000 - c.HireCost, _wallet.Balance, "hire cost paid");
            Assert.AreEqual(1, moneyEvents, "one payment");
            Assert.AreEqual(EntityKind.Worker, workerId.Kind);
            Assert.IsTrue(_roster.TryGet(workerId, out WorkerState w));
            Assert.AreEqual(c.Name, w.Name);
            Assert.AreSame(c.Type, w.Type);
            Assert.AreEqual(c.Stats, w.Stats);
            Assert.AreEqual(c.DailySalary, w.DailySalary, "salary from the candidate");
            Assert.AreEqual(0, w.Experience);
            Assert.AreEqual(0, w.Fatigue);
            Assert.IsFalse(_market.TryGet(c.Id, out _), "candidate left the list");
            Assert.AreEqual(3, _market.Count, "its place stays empty");

            Assert.AreEqual(1, _hired.Count);
            Assert.AreEqual(c.Id, _hired[0].CandidateId);
            Assert.AreEqual(workerId, _hired[0].WorkerId);
            Assert.AreEqual(c.HireCost, _hired[0].HireCost);
            Assert.AreEqual(EntityKind.Transaction, _hired[0].TransactionId.Kind);
            Assert.IsTrue(_wallet.IsProcessed(_hired[0].TransactionId));
        }

        [Test]
        public void RepeatedTaps_HireAndPayOnlyOnce()
        {
            WorkerCandidate c = _market.Candidates[0];
            Assert.AreEqual(HireResult.Success, _hiring.TryHire(c.Id, out _));
            long after = _wallet.Balance;
            for (int tap = 0; tap < 10; tap++)
            {
                Assert.AreEqual(HireResult.CandidateNotAvailable, _hiring.TryHire(c.Id, out GameId none));
                Assert.AreEqual(GameId.None, none);
            }
            Assert.AreEqual(after, _wallet.Balance, "no second payment");
            Assert.AreEqual(1, _roster.Count, "one worker");
            Assert.AreEqual(1, _hired.Count);
        }

        [Test]
        public void HireStartedInsideAHire_IsRefused()
        {
            WorkerCandidate c = _market.Candidates[0];
            WorkerCandidate other = _market.Candidates[1];
            var inner = new List<HireResult>();
            _bus.Subscribe<MoneyChangedEvent>(e =>
            {
                inner.Add(_hiring.TryHire(c.Id, out _));     // the same candidate again while paying
                inner.Add(_hiring.TryHire(other.Id, out _)); // or anyone else
            });

            Assert.AreEqual(HireResult.Success, _hiring.TryHire(c.Id, out _));
            CollectionAssert.AreEqual(new[] { HireResult.Busy, HireResult.Busy }, inner);
            Assert.AreEqual(10000 - c.HireCost, _wallet.Balance, "paid once");
            Assert.AreEqual(1, _roster.Count);
            Assert.IsTrue(_market.TryGet(other.Id, out _), "the other candidate is untouched");
        }

        [Test]
        public void NotEnoughMoney_ChangesNothing()
        {
            Build(50, 8);
            WorkerCandidate c = _market.Candidates[0];
            Assert.Greater(c.HireCost, 50);
            Assert.AreEqual(HireResult.InsufficientFunds, _hiring.CheckHire(c.Id));
            Assert.AreEqual(HireResult.InsufficientFunds, _hiring.TryHire(c.Id, out GameId workerId));
            Assert.AreEqual(GameId.None, workerId);
            Assert.AreEqual(50, _wallet.Balance);
            Assert.AreEqual(0, _roster.Count);
            Assert.IsTrue(_market.TryGet(c.Id, out _), "candidate still there");
            Assert.AreEqual(0, _hired.Count);
        }

        [Test]
        public void ExactMoney_IsEnough()
        {
            Build(10000, 8);
            long cost = _market.Candidates[0].HireCost;
            Build(cost, 8);
            WorkerCandidate c = _market.Candidates[0];
            Assert.AreEqual(cost, c.HireCost, "same seed, same first candidate");
            Assert.AreEqual(HireResult.Success, _hiring.TryHire(c.Id, out _));
            Assert.AreEqual(0, _wallet.Balance, "never negative");
        }

        [Test]
        public void RosterFull_AtTheLimit_ChangesNothing()
        {
            Build(Money.MaxAmount / 2, 8);
            HireMany(8);
            Assert.AreEqual(8, _roster.Count);
            Assert.IsFalse(_hiring.HasFreePlace);
            if (_market.Count == 0)
            {
                _market.OnDayStarted(++_day);
            }
            WorkerCandidate c = _market.Candidates[0];
            long balance = _wallet.Balance;
            Assert.AreEqual(HireResult.RosterFull, _hiring.CheckHire(c.Id));
            Assert.AreEqual(HireResult.RosterFull, _hiring.TryHire(c.Id, out _));
            Assert.AreEqual(balance, _wallet.Balance);
            Assert.AreEqual(8, _roster.Count);
            Assert.IsTrue(_market.TryGet(c.Id, out _));

            Assert.AreEqual(WorkerResult.Success, _roster.TryRemoveWorker(_roster.WorkerIds[0]));
            Assert.IsTrue(_hiring.HasFreePlace, "a place opens when a worker leaves");
            Assert.AreEqual(HireResult.Success, _hiring.TryHire(c.Id, out _));
        }

        [Test]
        public void UnknownOrOldCandidate_IsRefused()
        {
            List<GameId> today = _market.Candidates.Select(c => c.Id).ToList();
            _market.OnDayStarted(2);
            foreach (GameId old in today)
            {
                Assert.AreEqual(HireResult.CandidateNotAvailable, _hiring.TryHire(old, out _), "yesterday's candidate");
            }
            Assert.AreEqual(HireResult.CandidateNotAvailable, _hiring.TryHire(GameId.None, out _));
            Assert.AreEqual(HireResult.CandidateNotAvailable, _hiring.TryHire(new GameId(EntityKind.Worker, 1), out _));
            Assert.AreEqual(10000, _wallet.Balance);
            Assert.AreEqual(0, _roster.Count);
        }

        [Test]
        public void HiringTheWholeList_PaysEachCostOnce_AndTheSumMatches()
        {
            long expected = _market.Candidates.Sum(c => c.HireCost);
            long salaries = _market.Candidates.Sum(c => c.DailySalary);
            foreach (GameId id in _market.Candidates.Select(c => c.Id).ToList())
            {
                Assert.AreEqual(HireResult.Success, _hiring.TryHire(id, out _));
            }
            Assert.AreEqual(10000 - expected, _wallet.Balance, "balance = start - sum of hire costs");
            Assert.AreEqual(4, _roster.Count);
            Assert.AreEqual(salaries, _roster.TotalDailySalary, "salaries come from the candidates");
            Assert.AreEqual(0, _market.Count, "empty until the next list");
            Assert.AreEqual(4, _hired.Select(e => e.TransactionId).Distinct().Count(), "one payment per worker");
        }

        [Test]
        public void BadSetup_IsRefused()
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(() => new WorkerHiring(_market, _roster, _wallet, () => GameId.None, 0, null));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => new WorkerHiring(_market, _roster, _wallet, () => GameId.None, WorkerRulesDefinition.MaxWorkersLimit + 1, null));
            Assert.Throws<System.ArgumentNullException>(() => new WorkerHiring(null, _roster, _wallet, () => GameId.None, 8, null));
            Assert.Throws<System.ArgumentNullException>(() => new WorkerHiring(_market, null, _wallet, () => GameId.None, 8, null));
            Assert.Throws<System.ArgumentNullException>(() => new WorkerHiring(_market, _roster, null, () => GameId.None, 8, null));
            Assert.Throws<System.ArgumentNullException>(() => new WorkerHiring(_market, _roster, _wallet, null, 8, null));
        }
    }
}
