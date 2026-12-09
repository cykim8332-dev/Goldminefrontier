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
    /// STEP 060: daily wages — every midnight each hired worker is paid one full daily salary once; a repeated or old day pays
    /// nothing; when money runs short the rest keep owed wages (Unpaid) and are paid first next midnight; owed wages of fired
    /// workers are dropped; saves keep the paid day and owed wages; after many hires and firings the money spent equals exactly
    /// the hire costs plus the salaries of whoever was hired at each midnight; crew mixes cost what the rules say.
    /// (하루 급여: 자정마다 한 번, 중복 없음, 돈 부족은 밀린 급여, 다음 자정에 먼저 지급, 해고하면 사라짐, 저장, 실제 인건비 = 계산값)
    /// </summary>
    public class PayrollTests
    {
        private const string Folder = "Assets/_Game/Data/Configs/Workers/";
        private static readonly string[] TypeFiles = { "Rookie", "Strong", "Enduring", "Technician", "Veteran" };

        private WorkerRules _rules;
        private List<WorkerTypeDefinition> _typeList;
        private Dictionary<string, WorkerTypeDefinition> _types;
        private CandidateGenerator _generator;
        private long _nextId;
        private int _day;
        private EventBus _bus;
        private Wallet _wallet;
        private WorkerRoster _roster;
        private RecruitmentMarket _market;
        private WorkerHiring _hiring;
        private WorkerDismissal _dismissal;
        private Payroll _payroll;
        private List<PayrollPaidEvent> _paid;

        [SetUp]
        public void SetUp()
        {
            var rulesCard = AssetDatabase.LoadAssetAtPath<WorkerRulesDefinition>(Folder + "WorkerRules_Default.asset");
            Assert.IsTrue(WorkerRules.TryFrom(rulesCard, out _rules));
            _typeList = TypeFiles.Select(f => AssetDatabase.LoadAssetAtPath<WorkerTypeDefinition>(Folder + "WorkerType_" + f + ".asset")).ToList();
            _types = _typeList.ToDictionary(t => t.DefinitionId);
            _generator = new CandidateGenerator(_rules, _typeList, AssetDatabase.LoadAssetAtPath<WorkerNamesDefinition>(Folder + "WorkerNames_English.asset"));
            Build(10000);
        }

        private void Build(long money)
        {
            _nextId = 0;
            _day = 1;
            _bus = new EventBus();
            _paid = new List<PayrollPaidEvent>();
            _bus.Subscribe<PayrollPaidEvent>(e => _paid.Add(e));
            _wallet = new Wallet(_bus, money, Money.MaxAmount);
            _roster = new WorkerRoster(_bus, () => Next(EntityKind.Worker), Find);
            _market = new RecruitmentMarket(_generator, 4, 1, () => Next(EntityKind.Candidate), () => 60UL, () => _day, _roster.HasWorkerNamed, Find, _bus);
            _hiring = new WorkerHiring(_market, _roster, _wallet, () => Next(EntityKind.Transaction), 8, _bus);
            _dismissal = new WorkerDismissal(_roster, null, _bus);
            _payroll = new Payroll(_roster, _wallet, () => Next(EntityKind.Transaction), () => _day, _bus);
        }

        private GameId Next(EntityKind kind) => new GameId(kind, ++_nextId);

        private WorkerTypeDefinition Find(string key) => key != null && _types.TryGetValue(key, out WorkerTypeDefinition t) ? t : null;

        // A new game day: wages for the day that ended, then the new candidate list (same order as WorkerSystem).
        private void NextDay()
        {
            _day++;
            _payroll.OnDayStarted(_day);
            _market.OnDayStarted(_day);
        }

        private GameId HireOne()
        {
            Assert.Greater(_market.Count, 0);
            Assert.AreEqual(HireResult.Success, _hiring.TryHire(_market.Candidates[0].Id, out GameId worker));
            return worker;
        }

        private long Salary(GameId id)
        {
            _roster.TryGet(id, out WorkerState w);
            return w.DailySalary;
        }

        private void SetMoney(long target)
        {
            if (_wallet.Balance > target)
            {
                Assert.AreEqual(MoneyResult.Success, _wallet.TrySpend(Next(EntityKind.Transaction), _wallet.Balance - target, "test.set"));
            }
            else if (_wallet.Balance < target)
            {
                Assert.AreEqual(MoneyResult.Success, _wallet.TryAdd(Next(EntityKind.Transaction), target - _wallet.Balance, "test.set"));
            }
        }

        [Test]
        public void Midnight_PaysEveryWorkerOneDay_Once()
        {
            GameId a = HireOne();
            GameId b = HireOne();
            long before = _wallet.Balance;
            long payroll = _roster.TotalDailySalary;
            var reasons = new List<string>();
            _bus.Subscribe<MoneyChangedEvent>(e => reasons.Add(e.Reason));

            NextDay();

            Assert.AreEqual(before - payroll, _wallet.Balance, "developer decision: one full daily salary each");
            Assert.AreEqual(new[] { Payroll.DailyReason, Payroll.DailyReason }, reasons.ToArray(), "one payment per worker");
            Assert.AreEqual(1, _paid.Count);
            Assert.AreEqual(1, _paid[0].Day, "the day that ended");
            Assert.AreEqual(payroll, _paid[0].PaidTotal);
            Assert.AreEqual(2, _paid[0].PaidWorkers);
            Assert.AreEqual(0, _paid[0].UnpaidWorkers);
            Assert.AreEqual(1, _payroll.PaidThroughDay);
            Assert.IsFalse(_payroll.IsUnpaid(a) || _payroll.IsUnpaid(b));
        }

        [Test]
        public void SameOrOldDay_PaysNothing()
        {
            HireOne();
            NextDay();
            long after = _wallet.Balance;
            Assert.IsFalse(_payroll.OnDayStarted(_day), "the same day event again");
            Assert.IsFalse(_payroll.OnDayStarted(_day - 1), "an old day");
            Assert.IsFalse(_payroll.OnDayStarted(1));
            Assert.AreEqual(after, _wallet.Balance, "never paid twice");
            Assert.AreEqual(1, _paid.Count);
            // A new game started on day 5 does not pay for days 1-4.
            _day = 5;
            _payroll.ResetToNewGame();
            Assert.AreEqual(4, _payroll.PaidThroughDay);
            Assert.IsFalse(_payroll.OnDayStarted(5));
        }

        [Test]
        public void TenDays_CostTenPayrolls_AndNobodyIsPaidTwice()
        {
            HireOne();
            HireOne();
            HireOne();
            long payroll = _roster.TotalDailySalary;
            long before = _wallet.Balance;
            for (int i = 0; i < 10; i++)
            {
                NextDay();
            }
            Assert.AreEqual(before - 10 * payroll, _wallet.Balance);
            Assert.AreEqual(10, _paid.Count);
            Assert.IsTrue(_paid.All(e => e.PaidTotal == payroll && e.PaidWorkers == 3));
            Assert.AreEqual(Enumerable.Range(1, 10), _paid.Select(e => e.Day), "each day exactly once, in order");
        }

        [Test]
        public void NoWorkers_NothingIsPaid()
        {
            long before = _wallet.Balance;
            NextDay();
            Assert.AreEqual(before, _wallet.Balance);
            Assert.AreEqual(0, _paid[0].PaidTotal);
            Assert.AreEqual(0, _paid[0].PaidWorkers);
        }

        [Test]
        public void ShortOfMoney_UnpaidKeepOwedWages_AndArePaidFirstNextMidnight()
        {
            GameId a = HireOne();
            GameId b = HireOne();
            GameId c = HireOne();
            long sa = Salary(a), sb = Salary(b), sc = Salary(c);
            SetMoney(sa + 10); // enough for the first worker only

            NextDay();

            Assert.AreEqual(10, _wallet.Balance, "the first in the list is paid, the wallet never goes below zero");
            Assert.IsFalse(_payroll.IsUnpaid(a));
            Assert.IsTrue(_payroll.IsUnpaid(b), "developer decision: owed wages, does not work");
            Assert.IsTrue(_payroll.IsUnpaid(c));
            Assert.AreEqual(sb, _payroll.Owed(b));
            Assert.AreEqual(sb + sc, _payroll.TotalOwed);
            Assert.AreEqual(2, _payroll.UnpaidCount);
            Assert.AreEqual(1, _paid[0].PaidWorkers);
            Assert.AreEqual(2, _paid[0].UnpaidWorkers);
            Assert.AreEqual(sb + sc, _paid[0].OwedTotal);

            // Still short the next day: debts grow by one more day.
            NextDay();
            Assert.AreEqual(2 * sb, _payroll.Owed(b));
            Assert.AreEqual(sa, _payroll.Owed(a), "now the first worker is short too");

            // Money comes in: back pay first, then the day's wages.
            long owed = _payroll.TotalOwed;
            long payroll = sa + sb + sc;
            SetMoney(owed + payroll + 5);
            var reasons = new List<string>();
            _bus.Subscribe<MoneyChangedEvent>(e => reasons.Add(e.Reason));
            NextDay();
            Assert.AreEqual(5, _wallet.Balance, "everything owed and today's wages paid");
            Assert.AreEqual(0, _payroll.TotalOwed);
            Assert.AreEqual(0, _payroll.UnpaidCount);
            Assert.AreEqual(Payroll.BackPayReason, reasons.First(), "back pay first");
            Assert.AreEqual(3, reasons.Count(r => r == Payroll.BackPayReason));
            Assert.AreEqual(3, reasons.Count(r => r == Payroll.DailyReason));
        }

        [Test]
        public void BackPayWithoutEnoughForToday_StaysUnpaidForToday()
        {
            GameId a = HireOne();
            long sa = Salary(a);
            SetMoney(0);
            NextDay();
            Assert.AreEqual(sa, _payroll.Owed(a));
            SetMoney(sa); // pays the old debt but not today
            NextDay();
            Assert.AreEqual(0, _wallet.Balance);
            Assert.AreEqual(sa, _payroll.Owed(a), "old debt paid, today's wage owed");
            Assert.IsTrue(_payroll.IsUnpaid(a));
        }

        [Test]
        public void FiredWorker_OwedWagesAreDropped()
        {
            GameId a = HireOne();
            GameId b = HireOne();
            SetMoney(0);
            NextDay();
            Assert.AreEqual(2, _payroll.UnpaidCount);
            Assert.AreEqual(DismissResult.Success, _dismissal.TryDismiss(a));
            Assert.AreEqual(0, _payroll.Owed(a), "firing is free: no debt left");
            Assert.AreEqual(Salary(b), _payroll.TotalOwed);
            SetMoney(100000);
            long before = _wallet.Balance;
            NextDay();
            Assert.AreEqual(before - 2 * Salary(b), _wallet.Balance, "only the remaining worker's back pay and wage");
            StringAssert.DoesNotContain("\"workerId\":" + a.Value + ",", _payroll.CaptureJson());
        }

        [Test]
        public void Save_KeepsThePaidDayAndOwedWages()
        {
            GameId a = HireOne();
            GameId b = HireOne();
            SetMoney(Salary(a));
            NextDay();
            string json = _payroll.CaptureJson();
            Assert.IsTrue(_payroll.TryValidateJson(json, _payroll.SaveDataVersion, out string error), error);

            var loaded = new Payroll(_roster, _wallet, () => Next(EntityKind.Transaction), () => 1, null);
            loaded.RestoreJson(json, _payroll.SaveDataVersion);
            Assert.AreEqual(_payroll.PaidThroughDay, loaded.PaidThroughDay);
            Assert.AreEqual(Salary(b), loaded.Owed(b));
            Assert.IsFalse(loaded.IsUnpaid(a));
            long money = _wallet.Balance;
            Assert.IsFalse(loaded.OnDayStarted(_day), "a loaded game never pays the same day again");
            Assert.AreEqual(money, _wallet.Balance);

            loaded.ResetToNewGame();
            Assert.AreEqual(0, loaded.TotalOwed);
        }

        [Test]
        public void BrokenSaves_AreRefused()
        {
            string[] bad =
            {
                "",
                "{\"paidThroughDay\":-1,\"owed\":[]}",
                "{\"paidThroughDay\":1,\"owed\":[{\"workerId\":0,\"amount\":5}]}",
                "{\"paidThroughDay\":1,\"owed\":[{\"workerId\":3,\"amount\":5},{\"workerId\":3,\"amount\":6}]}",
                "{\"paidThroughDay\":1,\"owed\":[{\"workerId\":3,\"amount\":0}]}",
                "{\"paidThroughDay\":1,\"owed\":[{\"workerId\":3,\"amount\":-4}]}",
                "not json",
            };
            foreach (string json in bad)
            {
                Assert.IsFalse(_payroll.TryValidateJson(json, 1, out _), json);
            }
            Assert.IsFalse(_payroll.TryValidateJson("{\"paidThroughDay\":1,\"owed\":[]}", 2, out _), "unknown version");
            Assert.IsTrue(_payroll.TryValidateJson("{\"paidThroughDay\":1,\"owed\":[]}", 1, out _));
        }

        [Test]
        public void ManyHiresAndFirings_MoneySpent_EqualsHireCostsPlusSalaries()
        {
            Build(1000000);
            var random = new GameRandom(6060);
            long expectedSpent = 0;
            _bus.Subscribe<WorkerHiredEvent>(e => expectedSpent += e.HireCost);
            long start = _wallet.Balance;
            long salariesExpected = 0;
            for (int day = 0; day < 40; day++)
            {
                for (int action = 0; action < 6; action++)
                {
                    if (random.Range(0, 1) == 0 && _market.Count > 0 && _hiring.HasFreePlace)
                    {
                        HireOne();
                    }
                    else if (_roster.Count > 0)
                    {
                        GameId victim = _roster.WorkerIds[random.Range(0, _roster.Count - 1)];
                        Assert.AreEqual(DismissResult.Success, _dismissal.TryDismiss(victim));
                    }
                }
                salariesExpected += _roster.TotalDailySalary; // whoever is hired at midnight is paid one day
                NextDay();
                Assert.AreEqual(0, _payroll.TotalOwed, "plenty of money: nobody unpaid");
            }
            Assert.AreEqual(start - expectedSpent - salariesExpected, _wallet.Balance,
                "developer check: hired workers and the money actually paid match exactly");
            Assert.AreEqual(salariesExpected, _paid.Sum(e => e.PaidTotal));
        }

        [Test]
        public void CrewMixes_CostWhatTheRulesSay()
        {
            // Four workers of one type with the middle of the type's stat ranges: daily cost, hire cost, mining per day's pay.
            var lines = new List<string>();
            var costPerMining = new Dictionary<string, double>();
            var daily = new Dictionary<string, long>();
            foreach (WorkerTypeDefinition type in _typeList)
            {
                var stats = new WorkerStats(Mid(type.Strength), Mid(type.Endurance), Mid(type.Skill), Mid(type.Technique));
                Assert.IsTrue(WorkerAbility.TryDailySalary(_rules, stats, out long salary));
                int mining = WorkerAbility.MiningEfficiency(_rules, stats);
                long crewDaily = 4 * salary;
                daily[type.DefinitionId] = crewDaily;
                costPerMining[type.DefinitionId] = crewDaily / (4 * mining / 1000.0);
                lines.Add(type.DisplayName + ": 4 x $" + salary + " = $" + crewDaily + "/day, hire $" + (4 * type.HireCost)
                    + ", mining " + (mining / 10) + "% each, $" + costPerMining[type.DefinitionId].ToString("0.0") + " per 100% mining per day");

                // The payroll pays exactly this crew's salaries.
                Build(100000);
                for (int i = 0; i < 4; i++)
                {
                    Assert.AreEqual(WorkerResult.Success, _roster.TryAddWorker(type, "Test " + (char)('A' + i), stats, salary, out _));
                }
                long before = _wallet.Balance;
                NextDay();
                Assert.AreEqual(crewDaily, before - _wallet.Balance, type.DisplayName);
            }
            TestContext.WriteLine(string.Join("\n", lines));
            UnityEngine.Debug.Log("[Payroll] Crew cost comparison (STEP 060):\n" + string.Join("\n", lines));
            Assert.Less(daily["worker.rookie"], daily["worker.veteran"], "rookies are the cheapest crew, veterans the most expensive");
            Assert.AreEqual(daily.Values.Min(), daily["worker.rookie"]);
            Assert.AreEqual(daily.Values.Max(), daily["worker.veteran"]);
            Assert.AreEqual(costPerMining.Values.Min(), costPerMining["worker.strong"], "strong workers mine the most per dollar (STEP 054)");
        }

        private static int Mid(IntRange range) => (range.Min + range.Max) / 2;
    }
}
