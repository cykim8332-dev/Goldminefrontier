using System;
using System.Collections.Generic;
using System.Linq;
using GoldMineFrontier.Data;
using GoldMineFrontier.Workers;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GoldMineFrontier.Tests.EditMode
{
    /// <summary>
    /// STEP 053: worker stat ranges and checks — the rules card (developer decisions: efficiency 50%..150%, weights strength 50 /
    /// skill 30 / technique 20, salary $50 + average stat × $1), efficiency always within the range (cap), the same stats always
    /// give the same result, better stats never mine less, and stats outside 0..100 are never used (no work, no pay).
    /// (광부 능력치 범위·검증: 규칙 카드, 효율 범위·상한, 같은 능력치 = 같은 결과, 범위 밖 능력치는 계산에 안 씀)
    /// </summary>
    public class WorkerAbilityTests
    {
        private WorkerRules _rules;
        private readonly List<Object> _created = new List<Object>();

        [SetUp]
        public void SetUp()
        {
            var card = AssetDatabase.LoadAssetAtPath<WorkerRulesDefinition>("Assets/_Game/Data/Configs/Workers/WorkerRules_Default.asset");
            Assert.IsNotNull(card, "rules card exists");
            Assert.IsTrue(WorkerRules.TryFrom(card, out _rules));
        }

        [TearDown]
        public void TearDown()
        {
            foreach (Object o in _created) Object.DestroyImmediate(o);
            _created.Clear();
        }

        private static WorkerStats All(int value) => new WorkerStats(value, value, value, value);

        [Test]
        public void RulesCard_HoldsTheDevelopersDecisions()
        {
            var card = AssetDatabase.LoadAssetAtPath<WorkerRulesDefinition>("Assets/_Game/Data/Configs/Workers/WorkerRules_Default.asset");
            Assert.AreEqual("worker.rules", card.DefinitionId);
            Assert.IsEmpty(card.Validate());
            Assert.AreEqual(500, _rules.LowestPermille, "stats 0: 50%");
            Assert.AreEqual(1500, _rules.HighestPermille, "stats 100: 150% (also the cap)");
            Assert.AreEqual(50, _rules.StrengthWeight);
            Assert.AreEqual(0, _rules.EnduranceWeight, "endurance is for fatigue (STEP 066)");
            Assert.AreEqual(30, _rules.SkillWeight);
            Assert.AreEqual(20, _rules.TechniqueWeight);
            Assert.AreEqual(120, _rules.BaseDailySalary, "STEP 132 developer decision");
            Assert.AreEqual(2, _rules.SalaryPerStatPoint, "STEP 132 developer decision");
        }

        [Test]
        public void Efficiency_FollowsTheWeights()
        {
            Assert.AreEqual(500, WorkerAbility.MiningEfficiency(_rules, All(0)), "all 0: 50%");
            Assert.AreEqual(1000, WorkerAbility.MiningEfficiency(_rules, All(50)), "average worker: 100% = base 0.5 t/h");
            Assert.AreEqual(1500, WorkerAbility.MiningEfficiency(_rules, All(100)), "all 100: 150%");
            Assert.AreEqual(1000, WorkerAbility.MiningEfficiency(_rules, new WorkerStats(100, 0, 0, 0)), "strength alone: half of the range");
            Assert.AreEqual(800, WorkerAbility.MiningEfficiency(_rules, new WorkerStats(0, 0, 100, 0)), "skill alone: 30%");
            Assert.AreEqual(700, WorkerAbility.MiningEfficiency(_rules, new WorkerStats(0, 0, 0, 100)), "technique alone: 20%");
            Assert.AreEqual(WorkerAbility.MiningEfficiency(_rules, new WorkerStats(60, 0, 40, 30)),
                WorkerAbility.MiningEfficiency(_rules, new WorkerStats(60, 100, 40, 30)), "endurance does not change mining");
            Assert.IsTrue(WorkerAbility.TryMiningScore(_rules, new WorkerStats(80, 50, 30, 20), out int score));
            Assert.AreEqual(80 * 50 + 30 * 30 + 20 * 20, score, "weighted score in hundredths (53.00)");
            Assert.AreEqual(500 + 1000 * score / 10000, WorkerAbility.MiningEfficiency(_rules, new WorkerStats(80, 50, 30, 20)), "rounded down");
        }

        [Test]
        public void EveryValidWorker_StaysWithinTheRange_AndBetterStatsNeverMineLess()
        {
            var random = new System.Random(53);
            for (int i = 0; i < 20_000; i++)
            {
                var stats = new WorkerStats(random.Next(0, 101), random.Next(0, 101), random.Next(0, 101), random.Next(0, 101));
                int efficiency = WorkerAbility.MiningEfficiency(_rules, stats);
                Assert.That(efficiency, Is.InRange(500, 1500), stats.ToString());
                Assert.AreEqual(efficiency, WorkerAbility.MiningEfficiency(_rules, stats), "same stats, same result");

                if (stats.Strength < 100)
                {
                    var stronger = new WorkerStats(stats.Strength + 1, stats.Endurance, stats.Skill, stats.Technique);
                    Assert.GreaterOrEqual(WorkerAbility.MiningEfficiency(_rules, stronger), efficiency, "more strength never mines less");
                }
                if (stats.Skill < 100)
                {
                    var skilled = new WorkerStats(stats.Strength, stats.Endurance, stats.Skill + 1, stats.Technique);
                    Assert.GreaterOrEqual(WorkerAbility.MiningEfficiency(_rules, skilled), efficiency, "more skill never mines less");
                }
                Assert.IsTrue(WorkerAbility.TryDailySalary(_rules, stats, out long salary));
                Assert.That(salary, Is.InRange(120L, 320L), "salary $120..$320");
            }
        }

        [Test]
        public void Cap_KeepsLaterBonusesWithinTheRange()
        {
            Assert.AreEqual(1500, WorkerAbility.CapEfficiency(_rules, 2_000), "bonuses (STEP 067) cannot pass 150%");
            Assert.AreEqual(1500, WorkerAbility.CapEfficiency(_rules, long.MaxValue));
            Assert.AreEqual(500, WorkerAbility.CapEfficiency(_rules, 100), "nor drop below 50%");
            Assert.AreEqual(500, WorkerAbility.CapEfficiency(_rules, long.MinValue));
            Assert.AreEqual(1234, WorkerAbility.CapEfficiency(_rules, 1234));
            Assert.AreEqual(0, WorkerAbility.CapEfficiency(default, 1000), "no rules: no work");
        }

        [TestCase(101, 50, 50, 50)]
        [TestCase(50, -1, 50, 50)]
        [TestCase(50, 50, 500, 50)]
        [TestCase(50, 50, 50, int.MinValue)]
        [TestCase(int.MaxValue, int.MaxValue, int.MaxValue, int.MaxValue)]
        public void InvalidStats_AreNeverUsed(int strength, int endurance, int skill, int technique)
        {
            var stats = new WorkerStats(strength, endurance, skill, technique);
            Assert.IsFalse(stats.IsValid);
            Assert.IsFalse(WorkerAbility.TryMiningScore(_rules, stats, out int score));
            Assert.AreEqual(0, score);
            Assert.IsFalse(WorkerAbility.TryMiningEfficiency(_rules, stats, out int efficiency));
            Assert.AreEqual(0, efficiency);
            Assert.AreEqual(0, WorkerAbility.MiningEfficiency(_rules, stats), "a broken worker produces nothing");
            Assert.IsFalse(WorkerAbility.TryDailySalary(_rules, stats, out long salary));
            Assert.AreEqual(0, salary);
            Assert.AreEqual(-1, WorkerAbility.AverageStatHundredths(stats));
        }

        [Test]
        public void MissingRules_AreNeverUsed()
        {
            Assert.IsFalse(default(WorkerRules).IsValid);
            Assert.AreEqual(0, WorkerAbility.MiningEfficiency(default, All(50)));
            Assert.IsFalse(WorkerAbility.TryDailySalary(default, All(50), out _));
            Assert.IsFalse(WorkerRules.TryFrom(null, out WorkerRules none));
            Assert.IsFalse(none.IsValid);
        }

        [Test]
        public void Salary_IsBasePlusAverageStat()
        {
            Assert.IsTrue(WorkerAbility.TryDailySalary(_rules, All(0), out long low));
            Assert.AreEqual(120, low, "all 0: $120");
            Assert.IsTrue(WorkerAbility.TryDailySalary(_rules, All(50), out long mid));
            Assert.AreEqual(220, mid, "average 50: $220");
            Assert.IsTrue(WorkerAbility.TryDailySalary(_rules, All(100), out long high));
            Assert.AreEqual(320, high, "all 100: $320");
            Assert.IsTrue(WorkerAbility.TryDailySalary(_rules, new WorkerStats(30, 60, 10, 40), out long rookie));
            Assert.AreEqual(190, rookie, "average 35: $190");
            Assert.IsTrue(WorkerAbility.TryDailySalary(_rules, new WorkerStats(31, 60, 10, 40), out long roundedDown));
            Assert.AreEqual(190, roundedDown, "average 35.25: $190.50 rounded down to $190");
            Assert.AreEqual(3525, WorkerAbility.AverageStatHundredths(new WorkerStats(31, 60, 10, 40)));
        }

        [Test]
        public void BrokenRulesCards_AreReported()
        {
            WorkerRulesDefinition card = Make(s =>
            {
                s.FindProperty("_strengthWeight").intValue = 60; // total 110
            });
            Assert.IsTrue(card.Validate().Any(e => e.Contains("add up to 100")));
            Assert.IsFalse(WorkerRules.TryFrom(card, out _));

            card = Make(s =>
            {
                s.FindProperty("_lowestEfficiencyPercent").intValue = 0;
                s.FindProperty("_highestEfficiencyPercent").intValue = 400;
                s.FindProperty("_baseDailySalary").longValue = -5;
            });
            List<string> errors = card.Validate();
            Assert.IsTrue(errors.Any(e => e.Contains("Lowest efficiency")), string.Join(" | ", errors));
            Assert.IsTrue(errors.Any(e => e.Contains("Highest efficiency")), string.Join(" | ", errors));
            Assert.IsTrue(errors.Any(e => e.Contains("Base daily salary")), string.Join(" | ", errors));
            Assert.IsFalse(WorkerRules.TryFrom(card, out _));

            Assert.Throws<ArgumentException>(() => new WorkerRules(500, 1500, 50, 0, 30, 30, 50, 1), "weights must add up to 100");
        }

        private WorkerRulesDefinition Make(Action<SerializedObject> edit)
        {
            var card = ScriptableObject.CreateInstance<WorkerRulesDefinition>();
            _created.Add(card);
            var so = new SerializedObject(card);
            so.FindProperty("_definitionId").stringValue = "worker.rules_test";
            so.FindProperty("_displayName").stringValue = "Test Rules";
            edit(so);
            so.ApplyModifiedPropertiesWithoutUndo();
            return card;
        }
    }
}
