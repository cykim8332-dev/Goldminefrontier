using System.Collections.Generic;
using System.Linq;
using GoldMineFrontier.Core;
using GoldMineFrontier.Data;
using GoldMineFrontier.Economy;
using GoldMineFrontier.Mining;
using GoldMineFrontier.Workers;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace GoldMineFrontier.Tests.EditMode
{
    /// <summary>
    /// STEP 059: dismissal — free (money never changes), a worker on a vein is taken off it first, the worker leaves the roster
    /// with one event, nothing points at the old id afterwards (veins, saves), repeated taps and dismissals inside a dismissal
    /// never remove twice, a place that will not let go keeps the worker hired.
    /// (광부 해고: 무료, 광맥 자리 자동 해제, 명부에서 제거·알림 한 번, 남는 참조 없음, 연속 클릭에도 한 번만)
    /// </summary>
    public class WorkerDismissalTests
    {
        private const string Folder = "Assets/_Game/Data/Configs/Workers/";
        private const string VeinFolder = "Assets/_Game/Data/Configs/OreVeins/";
        private static readonly string[] TypeFiles = { "Rookie", "Strong", "Enduring", "Technician", "Veteran" };

        private Dictionary<string, WorkerTypeDefinition> _types;
        private OreVeinDefinition _cardA;
        private OreVeinDefinition _cardB;
        private long _nextId;
        private int _day;
        private EventBus _bus;
        private Wallet _wallet;
        private WorkerRoster _roster;
        private RecruitmentMarket _market;
        private WorkerHiring _hiring;
        private OreVeins _veins;
        private WorkerDismissal _dismissal;
        private List<WorkerDismissedEvent> _dismissed;

        [SetUp]
        public void SetUp()
        {
            var rulesCard = AssetDatabase.LoadAssetAtPath<WorkerRulesDefinition>(Folder + "WorkerRules_Default.asset");
            Assert.IsTrue(WorkerRules.TryFrom(rulesCard, out WorkerRules rules));
            List<WorkerTypeDefinition> types = TypeFiles.Select(f => AssetDatabase.LoadAssetAtPath<WorkerTypeDefinition>(Folder + "WorkerType_" + f + ".asset")).ToList();
            _types = types.ToDictionary(t => t.DefinitionId);
            var generator = new CandidateGenerator(rules, types, AssetDatabase.LoadAssetAtPath<WorkerNamesDefinition>(Folder + "WorkerNames_English.asset"));
            _cardA = AssetDatabase.LoadAssetAtPath<OreVeinDefinition>(VeinFolder + "Vein_TestA.asset");
            _cardB = AssetDatabase.LoadAssetAtPath<OreVeinDefinition>(VeinFolder + "Vein_TestB.asset");
            Assert.IsNotNull(_cardA);
            Assert.IsNotNull(_cardB);
            _nextId = 0;
            _day = 1;
            _bus = new EventBus();
            _dismissed = new List<WorkerDismissedEvent>();
            _bus.Subscribe<WorkerDismissedEvent>(e => _dismissed.Add(e));
            _wallet = new Wallet(_bus, 10000, Money.MaxAmount);
            _roster = new WorkerRoster(_bus, () => Next(EntityKind.Worker), Find);
            _market = new RecruitmentMarket(generator, 4, 1, () => Next(EntityKind.Candidate), () => 59UL, () => _day, _roster.HasWorkerNamed, Find, _bus);
            _hiring = new WorkerHiring(_market, _roster, _wallet, () => Next(EntityKind.Transaction), 8, _bus);
            _veins = new OreVeins(_bus, new[] { new VeinSite("test_a", _cardA), new VeinSite("test_b", _cardB) }, () => Next(EntityKind.OreVein), FindVein);
            _dismissal = new WorkerDismissal(_roster, new IWorkerLinks[] { new VeinWorkerLinks(_veins) }, _bus);
        }

        private GameId Next(EntityKind kind) => new GameId(kind, ++_nextId);

        private WorkerTypeDefinition Find(string key) => key != null && _types.TryGetValue(key, out WorkerTypeDefinition t) ? t : null;

        private OreVeinDefinition FindVein(string key) => key == _cardA.DefinitionId ? _cardA : key == _cardB.DefinitionId ? _cardB : null;

        private GameId HireOne()
        {
            if (_market.Count == 0)
            {
                _market.OnDayStarted(++_day);
            }
            Assert.AreEqual(HireResult.Success, _hiring.TryHire(_market.Candidates[0].Id, out GameId worker));
            return worker;
        }

        [Test]
        public void Dismiss_RemovesTheWorker_WithOneEvent_AndCostsNothing()
        {
            GameId a = HireOne();
            GameId b = HireOne();
            _roster.TryGet(a, out WorkerState worker);
            string name = worker.Name;
            long money = _wallet.Balance;
            long payroll = _roster.TotalDailySalary;
            int moneyEvents = 0;
            var removed = new List<WorkerChangedEvent>();
            _bus.Subscribe<MoneyChangedEvent>(e => moneyEvents++);
            _bus.Subscribe<WorkerChangedEvent>(e => removed.Add(e));

            Assert.AreEqual(DismissResult.Success, _dismissal.CheckDismiss(a));
            Assert.AreEqual(DismissResult.Success, _dismissal.TryDismiss(a));

            Assert.IsFalse(_roster.Contains(a));
            Assert.IsTrue(_roster.Contains(b), "only that worker leaves");
            Assert.AreEqual(1, _roster.Count);
            Assert.AreEqual(money, _wallet.Balance, "developer decision: firing is free, the hire cost is not paid back");
            Assert.AreEqual(0, moneyEvents);
            Assert.Less(_roster.TotalDailySalary, payroll, "the payroll drops");
            Assert.AreEqual(1, _dismissed.Count);
            Assert.AreEqual(a, _dismissed[0].WorkerId);
            Assert.AreEqual(name, _dismissed[0].Name);
            Assert.AreEqual(0, _dismissed[0].ReleasedLinks);
            Assert.AreEqual(1, removed.Count(e => e.WorkerId == a && e.Change == WorkerChange.Removed));
        }

        [Test]
        public void WorkerOnAVein_IsTakenOffIt_AndNothingPointsAtIt()
        {
            GameId a = HireOne();
            GameId b = HireOne();
            GameId vein = _veins.VeinIds[0];
            Assert.AreEqual(VeinResult.Success, _veins.TryAddWorker(vein, a));
            Assert.AreEqual(VeinResult.Success, _veins.TryAddWorker(vein, b));
            Assert.AreEqual(1, _dismissal.CountLinks(a));
            _veins.TryGet(vein, out OreVeinState state);
            Assert.AreEqual("Mining " + state.DisplayName, _dismissal.DescribeJob(a));
            var veinEvents = new List<VeinChangedEvent>();
            _bus.Subscribe<VeinChangedEvent>(e => veinEvents.Add(e));

            Assert.AreEqual(DismissResult.Success, _dismissal.TryDismiss(a), "developer decision: a worker on a job can be fired at once");

            Assert.IsFalse(_veins.FindVeinOf(a).IsValid, "the vein place is released");
            Assert.AreEqual(0, _dismissal.CountLinks(a));
            Assert.IsNull(_dismissal.DescribeJob(a));
            Assert.AreEqual(1, state.WorkerCount, "the other worker keeps working");
            Assert.IsTrue(state.HasWorker(b));
            Assert.AreEqual(1, veinEvents.Count(e => e.Change == VeinChange.WorkerRemoved && e.WorkerId == a));
            Assert.AreEqual(1, _dismissed[0].ReleasedLinks);
            // The released place can be used by someone else right away.
            GameId c = HireOne();
            Assert.AreEqual(VeinResult.Success, _veins.TryAddWorker(vein, c));
        }

        [Test]
        public void AfterDismissal_SavesKeepNoTraceOfTheWorker()
        {
            GameId a = HireOne();
            GameId b = HireOne();
            Assert.AreEqual(VeinResult.Success, _veins.TryAddWorker(_veins.VeinIds[1], a));
            _dismissal.TryDismiss(a);

            string veinJson = _veins.CaptureJson();
            string rosterJson = _roster.CaptureJson();
            Assert.IsTrue(_veins.TryValidateJson(veinJson, _veins.SaveDataVersion, out string error), error);

            var loadedVeins = new OreVeins(null, new[] { new VeinSite("test_a", _cardA), new VeinSite("test_b", _cardB) }, () => Next(EntityKind.OreVein), FindVein);
            loadedVeins.RestoreJson(veinJson, _veins.SaveDataVersion);
            Assert.IsFalse(loadedVeins.FindVeinOf(a).IsValid);
            var loadedRoster = new WorkerRoster(null, () => Next(EntityKind.Worker), Find);
            loadedRoster.RestoreJson(rosterJson, _roster.SaveDataVersion);
            Assert.IsFalse(loadedRoster.Contains(a));
            Assert.IsTrue(loadedRoster.Contains(b));
        }

        [Test]
        public void RepeatedTaps_DismissOnlyOnce()
        {
            GameId a = HireOne();
            HireOne();
            Assert.AreEqual(DismissResult.Success, _dismissal.TryDismiss(a));
            for (int i = 0; i < 5; i++)
            {
                Assert.AreEqual(DismissResult.UnknownWorker, _dismissal.TryDismiss(a));
            }
            Assert.AreEqual(DismissResult.UnknownWorker, _dismissal.CheckDismiss(a));
            Assert.AreEqual(1, _dismissed.Count);
            Assert.AreEqual(1, _roster.Count);
            Assert.AreEqual(DismissResult.UnknownWorker, _dismissal.TryDismiss(GameId.None));
            Assert.AreEqual(DismissResult.UnknownWorker, _dismissal.TryDismiss(new GameId(EntityKind.Worker, 9999)));
            Assert.AreEqual(1, _roster.Count, "unknown workers change nothing");
        }

        [Test]
        public void DismissalInsideADismissal_IsRefused()
        {
            GameId a = HireOne();
            GameId b = HireOne();
            DismissResult inner = DismissResult.Success;
            _bus.Subscribe<WorkerDismissedEvent>(e =>
            {
                if (e.WorkerId == a)
                {
                    inner = _dismissal.TryDismiss(b);
                }
            });
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("another dismissal"));
            Assert.AreEqual(DismissResult.Success, _dismissal.TryDismiss(a));
            Assert.AreEqual(DismissResult.Busy, inner);
            Assert.IsTrue(_roster.Contains(b), "the inner request changed nothing");
            Assert.AreEqual(DismissResult.Success, _dismissal.TryDismiss(b), "and works normally afterwards");
        }

        [Test]
        public void APlaceThatWillNotLetGo_KeepsTheWorkerHired()
        {
            GameId a = HireOne();
            var stuck = new StuckLinks(a);
            _dismissal.AddLinks(stuck);
            _dismissal.AddLinks(stuck);
            Assert.AreEqual(2, _dismissal.Links.Count, "the same holder is added once");
            LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("still point at it"));
            Assert.AreEqual(DismissResult.LinksRemain, _dismissal.TryDismiss(a));
            Assert.IsTrue(_roster.Contains(a), "nobody is left pointing at a missing worker");
            Assert.AreEqual(0, _dismissed.Count);
            Assert.AreEqual("Driving test", _dismissal.DescribeJob(a));
        }

        [Test]
        public void DismissedWorkers_FreeAPlace_AndTheirIdIsNeverReused()
        {
            var ids = new List<GameId>();
            for (int i = 0; i < 8; i++)
            {
                ids.Add(HireOne());
            }
            Assert.IsFalse(_hiring.HasFreePlace);
            Assert.AreEqual(DismissResult.Success, _dismissal.TryDismiss(ids[3]));
            Assert.IsTrue(_hiring.HasFreePlace, "a fired worker frees a place");
            GameId again = HireOne();
            Assert.IsFalse(ids.Contains(again), "a new worker never gets an old id");
            Assert.AreEqual(8, _roster.Count);
        }

        [Test]
        public void BadSetup_IsRefused()
        {
            Assert.Throws<System.ArgumentNullException>(() => new WorkerDismissal(null, null, null));
            Assert.Throws<System.ArgumentNullException>(() => new VeinWorkerLinks(null));
            Assert.Throws<System.ArgumentNullException>(() => _dismissal.AddLinks(null));
            Assert.DoesNotThrow(() => new WorkerDismissal(_roster, null, null), "no link holders is allowed");
        }

        private sealed class StuckLinks : IWorkerLinks
        {
            private readonly GameId _worker;

            public StuckLinks(GameId worker)
            {
                _worker = worker;
            }

            public string LinkName => "stuck";

            public int CountLinks(GameId workerId) => workerId == _worker ? 1 : 0;

            public int ReleaseLinks(GameId workerId) => 0;

            public string DescribeJob(GameId workerId) => workerId == _worker ? "Driving test" : null;
        }
    }
}
