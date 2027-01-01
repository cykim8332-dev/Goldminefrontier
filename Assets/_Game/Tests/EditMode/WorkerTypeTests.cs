using System.Collections.Generic;
using System.Linq;
using GoldMineFrontier.Data;
using GoldMineFrontier.Workers;
using NUnit.Framework;
using UnityEditor;

namespace GoldMineFrontier.Tests.EditMode
{
    /// <summary>
    /// STEP 054: worker types (developer decision: the recommended table) — five valid cards with their own keys, the exact stat
    /// ranges and hire costs, and each type is the best at something: rookie the cheapest, strongman the most ore per dollar,
    /// enduring the highest endurance, veteran the best miner, technician the best with equipment.
    /// Efficiency and salary ranges follow the STEP 053 rules. Daily salary is no longer on the type card.
    /// (광부 유형 5종: 결정된 능력치 범위·채용비, 유형마다 가장 잘하는 것이 다름)
    /// </summary>
    public class WorkerTypeTests
    {
        private const string Folder = "Assets/_Game/Data/Configs/Workers/";

        private WorkerRules _rules;
        private Dictionary<string, WorkerTypeDefinition> _types;

        [SetUp]
        public void SetUp()
        {
            Assert.IsTrue(WorkerRules.TryFrom(AssetDatabase.LoadAssetAtPath<WorkerRulesDefinition>(Folder + "WorkerRules_Default.asset"), out _rules));
            _types = new Dictionary<string, WorkerTypeDefinition>();
            foreach (string name in new[] { "Rookie", "Strong", "Enduring", "Veteran", "Technician" })
            {
                var card = AssetDatabase.LoadAssetAtPath<WorkerTypeDefinition>(Folder + "WorkerType_" + name + ".asset");
                Assert.IsNotNull(card, name + " card exists");
                _types[name] = card;
            }
        }

        private static WorkerStats Lowest(WorkerTypeDefinition t) => new WorkerStats(t.Strength.Min, t.Endurance.Min, t.Skill.Min, t.Technique.Min);

        private static WorkerStats Highest(WorkerTypeDefinition t) => new WorkerStats(t.Strength.Max, t.Endurance.Max, t.Skill.Max, t.Technique.Max);

        private int Efficiency(WorkerStats stats) => WorkerAbility.MiningEfficiency(_rules, stats);

        private long Salary(WorkerStats stats)
        {
            Assert.IsTrue(WorkerAbility.TryDailySalary(_rules, stats, out long salary));
            return salary;
        }

        private static double Middle(IntRange range) => (range.Min + range.Max) / 2.0;

        private double MiddleEfficiency(WorkerTypeDefinition t) => (Efficiency(Lowest(t)) + Efficiency(Highest(t))) / 2.0;

        private double MiddleSalary(WorkerTypeDefinition t) => (Salary(Lowest(t)) + Salary(Highest(t))) / 2.0;

        [Test]
        public void FiveTypes_AreValid_WithTheirOwnKeys()
        {
            foreach (WorkerTypeDefinition t in _types.Values)
            {
                Assert.IsEmpty(t.Validate(), t.name);
                Assert.IsNotEmpty(t.Summary, t.name + " has a strengths/weaknesses line");
            }
            Assert.AreEqual(5, _types.Values.Select(t => t.DefinitionId).Distinct().Count(), "every type has its own key");
            Assert.AreEqual("worker.rookie", _types["Rookie"].DefinitionId, "the rookie key is unchanged (saves keep working)");
        }

        [TestCase("Rookie", 25, 45, 25, 45, 5, 25, 5, 25, 100)]
        [TestCase("Strong", 70, 90, 40, 60, 20, 40, 10, 30, 300)]
        [TestCase("Enduring", 40, 60, 75, 95, 20, 40, 15, 35, 250)]
        [TestCase("Veteran", 55, 75, 50, 70, 75, 95, 40, 60, 600)]
        [TestCase("Technician", 35, 55, 40, 60, 30, 50, 80, 100, 450)]
        public void Type_HasTheDecidedRanges(string name, int sMin, int sMax, int eMin, int eMax, int kMin, int kMax, int tMin, int tMax, long hire)
        {
            WorkerTypeDefinition t = _types[name];
            Assert.AreEqual(new[] { sMin, sMax, eMin, eMax, kMin, kMax, tMin, tMax },
                new[] { t.Strength.Min, t.Strength.Max, t.Endurance.Min, t.Endurance.Max, t.Skill.Min, t.Skill.Max, t.Technique.Min, t.Technique.Max });
            Assert.AreEqual(hire, t.HireCost);
        }

        [TestCase("Rookie", 650, 850, 150, 190)]
        [TestCase("Strong", 930, 1130, 190, 230)]
        [TestCase("Enduring", 790, 990, 195, 235)]
        [TestCase("Veteran", 1080, 1280, 230, 270)]
        [TestCase("Technician", 925, 1125, 212, 252)]
        public void Type_EfficiencyAndSalary_FollowTheRules(string name, int effMin, int effMax, long payMin, long payMax)
        {
            WorkerTypeDefinition t = _types[name];
            Assert.AreEqual(effMin, Efficiency(Lowest(t)), "lowest efficiency (‰)");
            Assert.AreEqual(effMax, Efficiency(Highest(t)), "highest efficiency (‰)");
            Assert.AreEqual(payMin, Salary(Lowest(t)), "lowest daily salary");
            Assert.AreEqual(payMax, Salary(Highest(t)), "highest daily salary");
        }

        [Test]
        public void EveryType_IsTheBestAtSomething()
        {
            var all = _types.Values.ToList();
            WorkerTypeDefinition rookie = _types["Rookie"], strong = _types["Strong"], enduring = _types["Enduring"],
                veteran = _types["Veteran"], technician = _types["Technician"];

            Assert.AreSame(rookie, all.OrderBy(t => t.HireCost).First(), "rookie: cheapest to hire");
            Assert.AreSame(rookie, all.OrderBy(MiddleSalary).First(), "rookie: cheapest to pay");
            Assert.AreSame(strong, all.OrderByDescending(t => Middle(t.Strength)).First(), "strongman: strongest");
            Assert.AreSame(strong, all.OrderByDescending(t => MiddleEfficiency(t) / MiddleSalary(t)).First(), "strongman: most ore per dollar of salary");
            Assert.AreSame(enduring, all.OrderByDescending(t => Middle(t.Endurance)).First(), "enduring: longest shifts (fatigue, STEP 066)");
            Assert.AreSame(veteran, all.OrderByDescending(MiddleEfficiency).First(), "veteran: best miner");
            Assert.AreSame(veteran, all.OrderByDescending(t => t.HireCost).First(), "veteran: also the most expensive");
            Assert.AreSame(technician, all.OrderByDescending(t => Middle(t.Technique)).First(), "technician: best with equipment (PHASE 09)");
        }

        [Test]
        public void EveryCandidateAnyTypeCanMake_HasValidStats()
        {
            foreach (WorkerTypeDefinition t in _types.Values)
            {
                Assert.IsTrue(Lowest(t).IsValid, t.name);
                Assert.IsTrue(Highest(t).IsValid, t.name);
                Assert.That(Efficiency(Lowest(t)), Is.InRange(_rules.LowestPermille, _rules.HighestPermille));
                Assert.That(Efficiency(Highest(t)), Is.InRange(_rules.LowestPermille, _rules.HighestPermille));
            }
        }
    }
}
