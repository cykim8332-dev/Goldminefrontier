using System.Collections.Generic;
using GoldMineFrontier.Core;
using GoldMineFrontier.Data;
using GoldMineFrontier.UI;
using GoldMineFrontier.Workers;
using NUnit.Framework;
using UnityEditor;

namespace GoldMineFrontier.Tests.EditMode
{
    /// <summary>
    /// STEP 122-A: the crew list order — best miner, highest wage or most tired first; equal workers keep the hiring order; the roster
    /// itself never changes. (Crew 목록 정렬: 큰 순서, 같으면 고용 순서, 명단은 그대로)
    /// </summary>
    public class CrewSortTests
    {
        private const string Folder = "Assets/_Game/Data/Configs/Workers/";
        private WorkerTypeDefinition _rookie;
        private WorkerRules _rules;
        private WorkerRoster _roster;
        private long _nextId;
        private GameId _a, _b, _c, _d;

        [SetUp]
        public void SetUp()
        {
            _rookie = AssetDatabase.LoadAssetAtPath<WorkerTypeDefinition>(Folder + "WorkerType_Rookie.asset");
            Assert.IsNotNull(_rookie);
            Assert.IsTrue(WorkerRules.TryFrom(AssetDatabase.LoadAssetAtPath<WorkerRulesDefinition>(Folder + "WorkerRules_Default.asset"), out _rules));
            _nextId = 0;
            _roster = new WorkerRoster(new EventBus(), () => new GameId(EntityKind.Worker, ++_nextId), key => key == _rookie.DefinitionId ? _rookie : null);
            _a = Add("Ann Able", new WorkerStats(30, 30, 30, 30), 80, 10);
            _b = Add("Ben Best", new WorkerStats(90, 80, 70, 20), 120, 60);
            _c = Add("Cal Cool", new WorkerStats(30, 30, 30, 30), 120, 85);
            _d = Add("Dot Dull", new WorkerStats(10, 10, 10, 10), 60, 60);
        }

        private GameId Add(string name, WorkerStats stats, long salary, int fatigue)
        {
            Assert.AreEqual(WorkerResult.Success, _roster.TryAddWorker(_rookie, name, stats, salary, out GameId id));
            Assert.AreEqual(WorkerResult.Success, _roster.TryChangeFatigue(id, fatigue));
            return id;
        }

        private List<GameId> Order(CrewSortKey key)
        {
            var result = new List<GameId>();
            CrewSort.Order(_roster, _rules, key, result);
            return result;
        }

        [Test]
        public void Hired_KeepsTheHiringOrder()
        {
            CollectionAssert.AreEqual(new[] { _a, _b, _c, _d }, Order(CrewSortKey.Hired));
        }

        [Test]
        public void Mining_BestFirst_EqualKeepHiringOrder()
        {
            CollectionAssert.AreEqual(new[] { _b, _a, _c, _d }, Order(CrewSortKey.Mining), "A and C mine the same: A was hired first");
        }

        [Test]
        public void Wage_HighestFirst_EqualKeepHiringOrder()
        {
            CollectionAssert.AreEqual(new[] { _b, _c, _a, _d }, Order(CrewSortKey.Wage));
        }

        [Test]
        public void Fatigue_MostTiredFirst_EqualKeepHiringOrder()
        {
            CollectionAssert.AreEqual(new[] { _c, _b, _d, _a }, Order(CrewSortKey.Fatigue));
        }

        [Test]
        public void Sorting_DoesNotChangeTheRoster()
        {
            Order(CrewSortKey.Fatigue);
            CollectionAssert.AreEqual(new[] { _a, _b, _c, _d }, _roster.WorkerIds);
        }

        [Test]
        public void NoRoster_GivesAnEmptyList()
        {
            var result = new List<GameId> { _a };
            CrewSort.Order(null, _rules, CrewSortKey.Mining, result);
            Assert.AreEqual(0, result.Count);
        }
    }
}
