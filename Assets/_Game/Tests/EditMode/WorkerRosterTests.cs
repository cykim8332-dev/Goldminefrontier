using System.Collections.Generic;
using GoldMineFrontier.Core;
using GoldMineFrontier.Data;
using GoldMineFrontier.Workers;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace GoldMineFrontier.Tests.EditMode
{
    /// <summary>
    /// STEP 052: worker basic data — each worker has its own id, name, type card, four stats, salary, experience and fatigue,
    /// managed independently; refused requests change nothing; removed ids never come back; save round trip and broken data.
    /// (광부 기본 데이터: 광부마다 ID·이름·유형·능력치·급여·경험치·피로도를 따로 관리, 거절 시 그대로, 저장)
    /// </summary>
    public class WorkerRosterTests
    {
        private WorkerTypeDefinition _rookie;
        private EventBus _bus;
        private List<WorkerChangedEvent> _events;
        private long _nextId;
        private WorkerRoster _roster;
        private readonly List<Object> _created = new List<Object>();

        private static readonly WorkerStats Strong = new WorkerStats(80, 50, 30, 20);
        private static readonly WorkerStats Steady = new WorkerStats(40, 90, 35, 25);

        [SetUp]
        public void SetUp()
        {
            _rookie = AssetDatabase.LoadAssetAtPath<WorkerTypeDefinition>("Assets/_Game/Data/Configs/Workers/WorkerType_Rookie.asset");
            Assert.IsNotNull(_rookie);
            _bus = new EventBus();
            _events = new List<WorkerChangedEvent>();
            _bus.Subscribe<WorkerChangedEvent>(e => _events.Add(e));
            _nextId = 0;
            _roster = NewRoster(_bus);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (Object o in _created) Object.DestroyImmediate(o);
            _created.Clear();
        }

        private WorkerRoster NewRoster(EventBus bus)
        {
            return new WorkerRoster(bus, () => new GameId(EntityKind.Worker, ++_nextId), key => key == _rookie.DefinitionId ? _rookie : null);
        }

        private GameId Add(string name, WorkerStats stats, long salary = 100)
        {
            Assert.AreEqual(WorkerResult.Success, _roster.TryAddWorker(_rookie, name, stats, salary, out GameId id));
            return id;
        }

        private WorkerState Worker(GameId id)
        {
            Assert.IsTrue(_roster.TryGet(id, out WorkerState worker), "worker " + id + " exists");
            return worker;
        }

        [Test]
        public void NewGame_HasNoWorkers()
        {
            Assert.AreEqual(0, _roster.Count);
            Assert.AreEqual(0, _roster.TotalDailySalary);
            Assert.AreEqual("workers.roster", _roster.SaveKey);
        }

        [Test]
        public void AddedWorker_HasAllBasicData_AndItsOwnId()
        {
            GameId a = Add("Jack Miller", Strong, 110);
            GameId b = Add("Rosa Diaz", Steady, 95);

            Assert.AreNotEqual(a, b, "every worker has its own id");
            Assert.AreEqual(EntityKind.Worker, a.Kind);
            WorkerState jack = Worker(a);
            Assert.AreEqual("Jack Miller", jack.Name);
            Assert.AreSame(_rookie, jack.Type);
            Assert.AreEqual("worker.rookie", jack.DefinitionId);
            Assert.AreEqual(80, jack.Stats.Strength);
            Assert.AreEqual(50, jack.Stats.Endurance);
            Assert.AreEqual(30, jack.Stats.Skill);
            Assert.AreEqual(20, jack.Stats.Technique);
            Assert.AreEqual(110, jack.DailySalary);
            Assert.AreEqual(0, jack.Experience, "starts without experience");
            Assert.AreEqual(WorkerRoster.MinFatigue, jack.Fatigue, "starts rested");

            Assert.AreEqual(2, _roster.Count);
            CollectionAssert.AreEqual(new[] { a, b }, _roster.WorkerIds, "in the order added");
            Assert.AreEqual(205, _roster.TotalDailySalary);
            Assert.AreEqual(2, _events.Count);
            Assert.AreEqual(WorkerChange.Added, _events[1].Change);
            Assert.AreEqual(b, _events[1].WorkerId);
        }

        [Test]
        public void ChangingOneWorker_DoesNotTouchAnother()
        {
            GameId a = Add("Jack Miller", Strong);
            GameId b = Add("Rosa Diaz", Steady);
            _events.Clear();

            Assert.AreEqual(WorkerResult.Success, _roster.TryAddExperience(a, 120));
            Assert.AreEqual(WorkerResult.Success, _roster.TryChangeFatigue(a, 35));

            Assert.AreEqual(120, Worker(a).Experience);
            Assert.AreEqual(35, Worker(a).Fatigue);
            Assert.AreEqual(0, Worker(b).Experience, "the other worker is unchanged");
            Assert.AreEqual(0, Worker(b).Fatigue);
            Assert.AreEqual(2, _events.Count);
            Assert.AreEqual(WorkerChange.ExperienceGained, _events[0].Change);
            Assert.AreEqual(120, _events[0].Experience, "event sent after the change");
            Assert.AreEqual(WorkerChange.FatigueChanged, _events[1].Change);
            Assert.AreEqual(35, _events[1].Fatigue);
        }

        [Test]
        public void Fatigue_StaysBetweenRestedAndExhausted()
        {
            GameId a = Add("Jack Miller", Strong);
            Assert.AreEqual(WorkerResult.Success, _roster.TryChangeFatigue(a, 250));
            Assert.AreEqual(WorkerRoster.MaxFatigue, Worker(a).Fatigue, "stops at 100");
            _events.Clear();
            Assert.AreEqual(WorkerResult.Success, _roster.TryChangeFatigue(a, 5));
            Assert.AreEqual(0, _events.Count, "already exhausted: no change, no event");

            Assert.AreEqual(WorkerResult.Success, _roster.TryChangeFatigue(a, -30));
            Assert.AreEqual(70, Worker(a).Fatigue);
            Assert.AreEqual(WorkerResult.Success, _roster.TryChangeFatigue(a, int.MinValue));
            Assert.AreEqual(WorkerRoster.MinFatigue, Worker(a).Fatigue, "stops at 0, never negative");
            Assert.AreEqual(WorkerResult.Success, _roster.TryChangeFatigue(a, int.MaxValue));
            Assert.AreEqual(WorkerRoster.MaxFatigue, Worker(a).Fatigue, "no overflow");
            Assert.AreEqual(WorkerResult.InvalidAmount, _roster.TryChangeFatigue(a, 0));
        }

        [Test]
        public void Experience_OnlyGrows_AndStopsAtTheLimit()
        {
            GameId a = Add("Jack Miller", Strong);
            Assert.AreEqual(WorkerResult.InvalidAmount, _roster.TryAddExperience(a, 0));
            Assert.AreEqual(WorkerResult.InvalidAmount, _roster.TryAddExperience(a, -50), "experience never goes down");
            Assert.AreEqual(0, Worker(a).Experience);

            Assert.AreEqual(WorkerResult.Success, _roster.TryAddExperience(a, 40));
            Assert.AreEqual(WorkerResult.Success, _roster.TryAddExperience(a, 2));
            Assert.AreEqual(42, Worker(a).Experience);
            Assert.AreEqual(WorkerResult.Success, _roster.TryAddExperience(a, long.MaxValue));
            Assert.AreEqual(WorkerRoster.MaxExperience, Worker(a).Experience, "stops at the limit, no overflow");
        }

        [Test]
        public void InvalidRequests_AreRefused_AndChangeNothing()
        {
            GameId a = Add("Jack Miller", Strong);
            _events.Clear();
            var badCard = ScriptableObject.CreateInstance<WorkerTypeDefinition>();
            _created.Add(badCard); // no key: invalid card

            Assert.AreEqual(WorkerResult.InvalidName, _roster.TryAddWorker(_rookie, "", Strong, 100, out GameId none));
            Assert.AreEqual(GameId.None, none);
            Assert.AreEqual(WorkerResult.InvalidName, _roster.TryAddWorker(_rookie, "   ", Strong, 100, out _));
            Assert.AreEqual(WorkerResult.InvalidName, _roster.TryAddWorker(_rookie, null, Strong, 100, out _));
            Assert.AreEqual(WorkerResult.InvalidName, _roster.TryAddWorker(_rookie, " Jack", Strong, 100, out _), "no spaces around");
            Assert.AreEqual(WorkerResult.InvalidName, _roster.TryAddWorker(_rookie, "Jack\nMiller", Strong, 100, out _));
            Assert.AreEqual(WorkerResult.InvalidName, _roster.TryAddWorker(_rookie, new string('a', WorkerRoster.MaxNameLength + 1), Strong, 100, out _));
            Assert.AreEqual(WorkerResult.InvalidType, _roster.TryAddWorker(null, "Rosa", Strong, 100, out _));
            Assert.AreEqual(WorkerResult.InvalidType, _roster.TryAddWorker(badCard, "Rosa", Strong, 100, out _));
            Assert.AreEqual(WorkerResult.InvalidStats, _roster.TryAddWorker(_rookie, "Rosa", new WorkerStats(101, 50, 50, 50), 100, out _));
            Assert.AreEqual(WorkerResult.InvalidStats, _roster.TryAddWorker(_rookie, "Rosa", new WorkerStats(50, -1, 50, 50), 100, out _));
            Assert.AreEqual(WorkerResult.InvalidSalary, _roster.TryAddWorker(_rookie, "Rosa", Strong, -1, out _));
            Assert.AreEqual(WorkerResult.InvalidSalary, _roster.TryAddWorker(_rookie, "Rosa", Strong, Money.MaxAmount + 1, out _));
            GameId stranger = new GameId(EntityKind.Worker, 999);
            Assert.AreEqual(WorkerResult.UnknownWorker, _roster.TryAddExperience(stranger, 10));
            Assert.AreEqual(WorkerResult.UnknownWorker, _roster.TryChangeFatigue(stranger, 10));
            Assert.AreEqual(WorkerResult.UnknownWorker, _roster.TryRemoveWorker(stranger));
            Assert.AreEqual(WorkerResult.UnknownWorker, _roster.TryAddExperience(new GameId(EntityKind.OreVein, a.Value), 10), "wrong id kind");

            Assert.AreEqual(1, _roster.Count, "nothing added");
            Assert.AreEqual(0, _events.Count, "no events for refused requests");
            Assert.AreEqual(0, Worker(a).Experience);
            Assert.IsTrue(WorkerRoster.IsValidName(new string('a', WorkerRoster.MaxNameLength)), "24 characters is fine");
            Assert.IsTrue(WorkerRoster.IsValidName("김철수"), "Korean names are fine");
        }

        [Test]
        public void RemovedWorker_IsGone_AndItsIdIsNeverReused()
        {
            GameId a = Add("Jack Miller", Strong);
            GameId b = Add("Rosa Diaz", Steady);
            _events.Clear();

            Assert.AreEqual(WorkerResult.Success, _roster.TryRemoveWorker(a));
            Assert.IsFalse(_roster.TryGet(a, out _), "old references fail safely");
            Assert.IsFalse(_roster.Contains(a));
            Assert.AreEqual(WorkerResult.UnknownWorker, _roster.TryAddExperience(a, 10));
            Assert.AreEqual(WorkerResult.UnknownWorker, _roster.TryRemoveWorker(a), "removing twice does nothing");
            CollectionAssert.AreEqual(new[] { b }, _roster.WorkerIds);
            Assert.AreEqual(1, _events.Count);
            Assert.AreEqual(WorkerChange.Removed, _events[0].Change);

            GameId c = Add("Sam Lee", Strong);
            Assert.AreNotEqual(a, c, "a new worker gets a new id");
        }

        [Test]
        public void SaveAndLoad_KeepsEveryWorkerExactly()
        {
            GameId a = Add("Jack Miller", Strong, 110);
            GameId b = Add("김철수", Steady, 95);
            _roster.TryAddExperience(b, 777);
            _roster.TryChangeFatigue(b, 64);
            string json = _roster.CaptureJson();

            var bus = new EventBus();
            int loadEvents = 0;
            bus.Subscribe<WorkerChangedEvent>(e => loadEvents++);
            WorkerRoster loaded = NewRoster(bus);
            Assert.IsTrue(loaded.TryValidateJson(json, _roster.SaveDataVersion, out string error), error);
            loaded.RestoreJson(json, _roster.SaveDataVersion);

            Assert.AreEqual(0, loadEvents, "loading sends no change events");
            CollectionAssert.AreEqual(new[] { a, b }, loaded.WorkerIds, "same ids, same order");
            Assert.IsTrue(loaded.TryGet(b, out WorkerState kim));
            Assert.AreEqual("김철수", kim.Name);
            Assert.AreSame(_rookie, kim.Type);
            Assert.AreEqual(Steady.Strength, kim.Stats.Strength);
            Assert.AreEqual(Steady.Endurance, kim.Stats.Endurance);
            Assert.AreEqual(Steady.Skill, kim.Stats.Skill);
            Assert.AreEqual(Steady.Technique, kim.Stats.Technique);
            Assert.AreEqual(95, kim.DailySalary);
            Assert.AreEqual(777, kim.Experience);
            Assert.AreEqual(64, kim.Fatigue);
            Assert.AreEqual(json, loaded.CaptureJson(), "saving again gives the same data");

            loaded.ResetToNewGame();
            Assert.AreEqual(0, loaded.Count, "new game: no workers");
        }

        [Test]
        public void SaveVersion3_KeepsWhoTheWorkerLooksLike_OlderSavesStillLoad()
        {
            GameId a = Add("Jack Miller", Strong);
            Assert.AreEqual(MinerPeople.None, Worker(a).Person, "chosen when it first stands in the mine");
            Assert.AreEqual(WorkerResult.Success, _roster.TrySetPerson(a, 7));
            Assert.AreEqual(WorkerResult.InvalidAmount, _roster.TrySetPerson(a, -1));
            Assert.AreEqual(WorkerResult.InvalidAmount, _roster.TrySetPerson(a, MinerPeople.MaxNumber + 1));
            Assert.AreEqual(WorkerResult.UnknownWorker, _roster.TrySetPerson(new GameId(EntityKind.Worker, 999), 1));
            Assert.AreEqual(7, Worker(a).Person);
            string json = _roster.CaptureJson();
            Assert.AreEqual(3, _roster.SaveDataVersion);

            WorkerRoster loaded = NewRoster(new EventBus());
            loaded.RestoreJson(json, 3);
            Assert.IsTrue(loaded.TryGet(a, out WorkerState back));
            Assert.AreEqual(7, back.Person, "the same face after loading");
            Assert.IsFalse(loaded.TryValidateJson(json.Replace("\"person\":7", "\"person\":-1"), 3, out _));
            Assert.IsFalse(loaded.TryValidateJson(json, 4, out _), "a newer format is refused");
            foreach (int old in new[] { 1, 2 })
            {
                string before = json.Replace(",\"person\":7", "");
                Assert.AreNotEqual(json, before);
                Assert.IsTrue(loaded.TryValidateJson(before, old, out string error), error);
                loaded.RestoreJson(before, old);
                Assert.IsTrue(loaded.TryGet(a, out back));
                Assert.AreEqual(MinerPeople.None, back.Person, "version " + old);
                Assert.AreEqual("Jack Miller", back.Name);
            }
        }

        [TestCase("{\"workers\":[{\"id\":0,\"name\":\"A\",\"typeId\":\"worker.rookie\"}]}", TestName = "Broken_IdZero")]
        [TestCase("{\"workers\":[{\"id\":1,\"name\":\"A\",\"typeId\":\"worker.rookie\"},{\"id\":1,\"name\":\"B\",\"typeId\":\"worker.rookie\"}]}", TestName = "Broken_IdTwice")]
        [TestCase("{\"workers\":[{\"id\":1,\"name\":\"\",\"typeId\":\"worker.rookie\"}]}", TestName = "Broken_EmptyName")]
        [TestCase("{\"workers\":[{\"id\":1,\"name\":\"A\",\"typeId\":\"worker.ghost\"}]}", TestName = "Broken_UnknownType")]
        [TestCase("{\"workers\":[{\"id\":1,\"name\":\"A\",\"typeId\":\"worker.rookie\",\"strength\":101}]}", TestName = "Broken_StatTooHigh")]
        [TestCase("{\"workers\":[{\"id\":1,\"name\":\"A\",\"typeId\":\"worker.rookie\",\"technique\":-5}]}", TestName = "Broken_NegativeStat")]
        [TestCase("{\"workers\":[{\"id\":1,\"name\":\"A\",\"typeId\":\"worker.rookie\",\"dailySalary\":-1}]}", TestName = "Broken_NegativeSalary")]
        [TestCase("{\"workers\":[{\"id\":1,\"name\":\"A\",\"typeId\":\"worker.rookie\",\"experience\":-1}]}", TestName = "Broken_NegativeExperience")]
        [TestCase("{\"workers\":[{\"id\":1,\"name\":\"A\",\"typeId\":\"worker.rookie\",\"fatigue\":101}]}", TestName = "Broken_FatigueTooHigh")]
        [TestCase("{\"workers\":[null]}", TestName = "Broken_NullEntry")]
        [TestCase("not json", TestName = "Broken_NotJson")]
        [TestCase("", TestName = "Broken_Empty")]
        public void BrokenSaveData_IsRefused_AndChangesNothing(string json)
        {
            GameId a = Add("Jack Miller", Strong);
            Assert.IsFalse(_roster.TryValidateJson(json, 1, out string error));
            Assert.IsNotEmpty(error);
            Assert.IsTrue(_roster.TryGet(a, out _), "the current roster is untouched");
        }

        [Test]
        public void UnknownSaveVersion_IsRefused()
        {
            string json = _roster.CaptureJson();
            Assert.IsTrue(_roster.TryValidateJson(json, 1, out _));
            Assert.IsTrue(_roster.TryValidateJson(json, 2, out _), "STEP 067: version 2 is the current one");
            Assert.IsFalse(_roster.TryValidateJson(json, 4, out string error));
            StringAssert.Contains("version", error);
        }
    }
}
