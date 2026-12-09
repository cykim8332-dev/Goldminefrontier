using System.Collections.Generic;
using System.Linq;
using GoldMineFrontier.Core;
using GoldMineFrontier.Data;
using GoldMineFrontier.Workers;
using NUnit.Framework;
using UnityEditor;

namespace GoldMineFrontier.Tests.EditMode
{
    /// <summary>
    /// STEP 056: the hiring market — 4 candidates, a whole new list every game day, a hired candidate's place stays empty until
    /// then, no duplicate ids or names (also not a hired worker's name), same seed same lists, and saving continues the exact
    /// same sequence; broken save data is refused.
    /// (채용 시장: 후보 4명, 매일 새 목록, 채용된 자리는 다음 갱신까지 빈자리, ID·이름 중복 없음, 저장 후 같은 순서로 이어짐)
    /// </summary>
    public class RecruitmentMarketTests
    {
        private const string Folder = "Assets/_Game/Data/Configs/Workers/";
        private static readonly string[] TypeFiles = { "Rookie", "Strong", "Enduring", "Technician", "Veteran" };

        private WorkerRulesDefinition _rulesCard;
        private CandidateGenerator _generator;
        private Dictionary<string, WorkerTypeDefinition> _types;
        private long _nextId;
        private int _day;
        private HashSet<string> _hiredNames;
        private EventBus _bus;
        private List<RecruitmentChangedEvent> _events;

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
            _hiredNames = new HashSet<string>();
            _bus = new EventBus();
            _events = new List<RecruitmentChangedEvent>();
            _bus.Subscribe<RecruitmentChangedEvent>(e => _events.Add(e));
        }

        private RecruitmentMarket Make(ulong seed, int size = 4, int refreshDays = 1)
        {
            return new RecruitmentMarket(_generator, size, refreshDays, () => new GameId(EntityKind.Candidate, ++_nextId), () => seed,
                () => _day, name => _hiredNames.Contains(name), key => key != null && _types.TryGetValue(key, out WorkerTypeDefinition t) ? t : null, _bus);
        }

        private static List<string> Describe(RecruitmentMarket market) =>
            market.Candidates.Select(c => c.Id.Value + "|" + c.Name + "|" + c.Type.DefinitionId + "|" + c.Stats + "|" + c.DailySalary + "|" + c.HireCost).ToList();

        private static List<string> Names(RecruitmentMarket market) => market.Candidates.Select(c => c.Name).ToList();

        [Test]
        public void RulesCard_HoldsTheDevelopersDecisions()
        {
            Assert.AreEqual(4, _rulesCard.CandidateCount, "4 candidates");
            Assert.AreEqual(1, _rulesCard.MarketRefreshDays, "a new list every game day");
            Assert.IsEmpty(_rulesCard.Validate());
        }

        [Test]
        public void NewGame_StartsWithAFullValidList()
        {
            RecruitmentMarket market = Make(56);
            Assert.AreEqual(4, market.Count);
            Assert.AreEqual(4, market.Size);
            Assert.AreEqual(2, market.NextRefreshDay, "next list at the first midnight");
            foreach (WorkerCandidate c in market.Candidates)
            {
                Assert.IsTrue(c.IsValid, c.ToString());
                Assert.IsTrue(market.TryGet(c.Id, out WorkerCandidate found));
                Assert.AreSame(c, found);
            }
            Assert.AreEqual(4, market.Candidates.Select(c => c.Id).Distinct().Count(), "different ids");
            Assert.AreEqual(4, Names(market).Distinct().Count(), "different names");
            Assert.AreEqual(1, _events.Count);
            Assert.AreEqual(RecruitmentChange.Refreshed, _events[0].Change);
        }

        [Test]
        public void SameSeed_MakesTheSameLists()
        {
            RecruitmentMarket a = Make(2056);
            _nextId = 0;
            RecruitmentMarket b = Make(2056);
            CollectionAssert.AreEqual(Describe(a), Describe(b));
            for (int day = 2; day <= 6; day++)
            {
                long idsBefore = _nextId;
                a.OnDayStarted(day);
                long usedByA = _nextId - idsBefore;
                _nextId = idsBefore;
                b.OnDayStarted(day);
                Assert.AreEqual(usedByA, _nextId - idsBefore);
                CollectionAssert.AreEqual(Names(a), Names(b), "day " + day);
            }
            _nextId = 0;
            CollectionAssert.AreNotEqual(Names(Make(2056)), Names(Make(9999)), "another seed, other candidates");
        }

        [Test]
        public void EachNewDay_ReplacesTheWholeList()
        {
            RecruitmentMarket market = Make(56);
            List<GameId> first = market.Candidates.Select(c => c.Id).ToList();
            _events.Clear();

            Assert.IsFalse(market.OnDayStarted(1), "day 1 already has its list");
            Assert.IsTrue(market.OnDayStarted(2));
            Assert.AreEqual(4, market.Count);
            Assert.AreEqual(3, market.NextRefreshDay);
            CollectionAssert.IsEmpty(market.Candidates.Select(c => c.Id).Intersect(first), "all new candidates with new ids");
            foreach (GameId old in first)
            {
                Assert.IsFalse(market.TryGet(old, out _), "yesterday's candidates are gone");
            }
            Assert.AreEqual(1, _events.Count);
            Assert.AreEqual(RecruitmentChange.Refreshed, _events[0].Change);
            Assert.AreEqual(3, _events[0].NextRefreshDay);
        }

        [Test]
        public void LongerRefresh_AndTimeJumps_RefreshOnlyWhenDue()
        {
            RecruitmentMarket market = Make(56, refreshDays: 3);
            List<string> first = Names(market);
            Assert.AreEqual(4, market.NextRefreshDay);
            Assert.IsFalse(market.OnDayStarted(2));
            Assert.IsFalse(market.OnDayStarted(3));
            CollectionAssert.AreEqual(first, Names(market));
            Assert.IsTrue(market.OnDayStarted(4));
            Assert.AreEqual(7, market.NextRefreshDay);

            Assert.IsTrue(market.OnDayStarted(20), "time jumped past the refresh day: one new list");
            Assert.AreEqual(23, market.NextRefreshDay);
            Assert.IsFalse(market.OnDayStarted(21));
        }

        [Test]
        public void RemovedCandidate_LeavesAnEmptyPlace_UntilTheNextList()
        {
            RecruitmentMarket market = Make(56);
            WorkerCandidate hired = market.Candidates[1];
            _events.Clear();

            Assert.IsTrue(market.TryRemoveCandidate(hired.Id));
            Assert.AreEqual(3, market.Count, "the place stays empty");
            Assert.IsFalse(market.TryGet(hired.Id, out _));
            Assert.IsFalse(market.TryRemoveCandidate(hired.Id), "cannot be removed (hired) twice");
            Assert.IsFalse(market.TryRemoveCandidate(new GameId(EntityKind.Candidate, 9999)), "unknown candidate");
            Assert.IsFalse(market.TryRemoveCandidate(GameId.None));
            Assert.AreEqual(1, _events.Count, "only the real removal is announced");
            Assert.AreEqual(RecruitmentChange.CandidateRemoved, _events[0].Change);
            Assert.AreEqual(hired.Id, _events[0].CandidateId);
            Assert.AreEqual(3, _events[0].CandidateCount);

            Assert.IsTrue(market.TryRemoveCandidate(market.Candidates[0].Id));
            Assert.IsTrue(market.TryRemoveCandidate(market.Candidates[0].Id));
            Assert.IsTrue(market.TryRemoveCandidate(market.Candidates[0].Id));
            Assert.AreEqual(0, market.Count, "everyone hired: empty until tomorrow");
            Assert.IsFalse(market.OnDayStarted(1));
            Assert.AreEqual(0, market.Count);

            Assert.IsTrue(market.OnDayStarted(2));
            Assert.AreEqual(4, market.Count, "the next list is full again");
        }

        [Test]
        public void Names_AreNeverRepeated_OnTheList_OrFromHiredWorkers()
        {
            RecruitmentMarket market = Make(7);
            for (int day = 2; day <= 300; day++)
            {
                foreach (string name in Names(market))
                {
                    _hiredNames.Add(name); // pretend every candidate so far was hired
                }
                if (_hiredNames.Count > 700)
                {
                    break;
                }
                market.OnDayStarted(day);
                Assert.AreEqual(4, market.Count, "day " + day);
                Assert.AreEqual(4, Names(market).Distinct().Count(), "no two candidates share a name on day " + day);
                foreach (string name in Names(market))
                {
                    Assert.IsFalse(_hiredNames.Contains(name), name + " is already a hired worker's name");
                }
            }
            Assert.Greater(_hiredNames.Count, 400, "the check ran over many lists");
        }

        [Test]
        public void SaveAndLoad_KeepsTheList_AndContinuesTheSameSequence()
        {
            RecruitmentMarket original = Make(56);
            original.OnDayStarted(2);
            original.TryRemoveCandidate(original.Candidates[2].Id);
            string json = original.CaptureJson();
            Assert.IsTrue(original.TryValidateJson(json, 1, out string error), error);

            RecruitmentMarket loaded = Make(12345);
            _events.Clear();
            loaded.RestoreJson(json, 1);
            CollectionAssert.AreEqual(Describe(original), Describe(loaded));
            Assert.AreEqual(3, loaded.Count);
            Assert.AreEqual(original.NextRefreshDay, loaded.NextRefreshDay);
            Assert.AreEqual(original.RandomState, loaded.RandomState);
            Assert.AreEqual(RecruitmentChange.Restored, _events.Single().Change);

            long ids = _nextId;
            original.OnDayStarted(3);
            _nextId = ids;
            loaded.OnDayStarted(3);
            CollectionAssert.AreEqual(Describe(original), Describe(loaded), "the next list is the same as without saving");
        }

        [Test]
        public void ResetToNewGame_MakesAFreshFullList()
        {
            RecruitmentMarket market = Make(56);
            market.TryRemoveCandidate(market.Candidates[0].Id);
            market.OnDayStarted(5);
            _day = 1;
            market.ResetToNewGame();
            Assert.AreEqual(4, market.Count);
            Assert.AreEqual(2, market.NextRefreshDay);
        }

        [Test]
        public void BrokenSaveData_IsRefused_AndChangesNothing()
        {
            RecruitmentMarket market = Make(56);
            string good = market.CaptureJson();
            List<string> before = Describe(market);
            string firstId = "\"id\":" + market.Candidates[0].Id.Value;
            string secondId = "\"id\":" + market.Candidates[1].Id.Value;
            string firstName = "\"name\":\"" + market.Candidates[0].Name + "\"";
            string secondName = "\"name\":\"" + market.Candidates[1].Name + "\"";
            string firstType = "\"typeId\":\"" + market.Candidates[0].Type.DefinitionId + "\"";

            Assert.IsFalse(market.TryValidateJson(good, 2, out _), "unknown version");
            Assert.IsFalse(market.TryValidateJson("", 1, out _), "empty");
            Assert.IsFalse(market.TryValidateJson("not json", 1, out _), "not JSON");
            Assert.IsFalse(market.TryValidateJson(good.Replace("\"nextRefreshDay\":2", "\"nextRefreshDay\":0"), 1, out _), "refresh day 0");
            Assert.IsFalse(market.TryValidateJson(good.Replace(secondId, firstId), 1, out _), "same id twice");
            Assert.IsFalse(market.TryValidateJson(good.Replace(firstId, "\"id\":0"), 1, out _), "id 0");
            Assert.IsFalse(market.TryValidateJson(good.Replace(secondName, firstName), 1, out _), "same name twice");
            Assert.IsFalse(market.TryValidateJson(good.Replace(firstName, "\"name\":\"\""), 1, out _), "empty name");
            Assert.IsFalse(market.TryValidateJson(good.Replace(firstType, "\"typeId\":\"worker.ghost\""), 1, out _), "unknown type");
            int strength = market.Candidates[0].Stats.Strength;
            Assert.IsFalse(market.TryValidateJson(good.Replace("\"strength\":" + strength + ",", "\"strength\":101,"), 1, out _), "stat over 100");
            Assert.IsFalse(market.TryValidateJson(good.Replace("\"hireCost\":", "\"hireCost\":-"), 1, out _), "negative hire cost");

            RecruitmentMarket big = Make(1, size: 5);
            Assert.IsFalse(market.TryValidateJson(big.CaptureJson(), 1, out string error), "5 candidates on a 4-place market");
            StringAssert.Contains("more than 4", error);

            CollectionAssert.AreEqual(before, Describe(market), "checking changes nothing");
            Assert.Throws<System.InvalidOperationException>(() => market.RestoreJson("not json", 1));
            CollectionAssert.AreEqual(before, Describe(market));
        }

        [Test]
        public void BadSetup_IsRefused()
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(() => Make(1, size: 0));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => Make(1, size: WorkerRulesDefinition.MaxCandidateCount + 1));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => Make(1, refreshDays: 0));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => Make(1, refreshDays: WorkerRulesDefinition.MaxMarketRefreshDays + 1));
            Assert.Throws<System.ArgumentNullException>(() => new RecruitmentMarket(null, 4, 1, () => GameId.None, () => 1, () => 1, null, k => null, null));
        }
    }
}
