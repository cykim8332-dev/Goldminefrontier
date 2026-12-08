using System;
using System.Collections.Generic;
using System.Linq;
using GoldMineFrontier.Core;
using GoldMineFrontier.Data;
using GoldMineFrontier.Mining;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GoldMineFrontier.Tests.EditMode
{
    /// <summary>
    /// STEP 049: basic mining calculation — 0.5 t per worker hour on the softest rock, efficiency 100% → 40% by hardness,
    /// rounded down, limited to the ore left, the same inputs always give the same amount, minute-by-minute mining adds up
    /// exactly to the total, invalid numbers give 0, and the rules card.
    /// (기본 채굴 계산: 시간당 0.5 t, 경도 효율 100% → 40%, 내림, 남은 매장량까지, 같은 조건 = 같은 양, 분 단위 합 = 전체, 잘못된 값 0)
    /// </summary>
    public class MiningCalculatorTests
    {
        private const string RulesPath = "Assets/_Game/Data/Configs/Mining/Mining_Default.asset";
        private const string VeinFolder = "Assets/_Game/Data/Configs/OreVeins/";

        private readonly List<Object> _created = new List<Object>();
        private MiningRates _rates;

        [SetUp]
        public void SetUp()
        {
            var rules = AssetDatabase.LoadAssetAtPath<MiningDefinition>(RulesPath);
            Assert.IsNotNull(rules, RulesPath);
            Assert.IsTrue(MiningRates.TryFrom(rules, out _rates));
        }

        [TearDown]
        public void TearDown()
        {
            foreach (Object o in _created) Object.DestroyImmediate(o);
            _created.Clear();
        }

        [Test]
        public void RulesCard_HoldsTheDeveloperDecisions()
        {
            var rules = AssetDatabase.LoadAssetAtPath<MiningDefinition>(RulesPath);
            Assert.IsEmpty(rules.Validate());
            Assert.AreEqual("mining.default", rules.DefinitionId);
            Assert.AreEqual(500, rules.BaseKilogramsPerWorkerHour, "0.5 t per worker hour");
            Assert.AreEqual(500, _rates.BaseKilogramsPerWorkerHour);
            Assert.AreEqual(1000, _rates.SoftestPermille, "100%");
            Assert.AreEqual(400, _rates.HardestPermille, "40%");
        }

        [Test]
        public void RulesCard_ReportsBadValues()
        {
            var bad = ScriptableObject.CreateInstance<MiningDefinition>();
            _created.Add(bad);
            var so = new SerializedObject(bad);
            so.FindProperty("_definitionId").stringValue = "mining.bad";
            so.FindProperty("_displayName").stringValue = "Bad";
            so.ApplyModifiedPropertiesWithoutUndo();
            Assert.IsEmpty(bad.Validate(), "defaults are valid");

            so.FindProperty("_baseTonsPerWorkerHour").floatValue = 0;
            so.FindProperty("_hardestEfficiencyPercent").intValue = 100;
            so.FindProperty("_softestEfficiencyPercent").intValue = 50;
            so.ApplyModifiedPropertiesWithoutUndo();
            List<string> errors = bad.Validate();
            Assert.IsTrue(errors.Any(e => e.Contains("Base tonnes")), string.Join(" | ", errors));
            Assert.IsTrue(errors.Any(e => e.Contains("Hardest vs softest")), string.Join(" | ", errors));
            Assert.IsFalse(MiningRates.TryFrom(bad, out MiningRates rates));
            Assert.IsFalse(rates.IsValid);
            Assert.IsFalse(MiningRates.TryFrom(null, out _));
            Assert.Throws<ArgumentException>(() => new MiningRates(0, 1000, 400));
            Assert.Throws<ArgumentException>(() => new MiningRates(500, 400, 1000));
        }

        [Test]
        public void Efficiency_FallsInAStraightLine_From100To40Percent()
        {
            int[] expected = { 1000, 934, 867, 800, 734, 667, 600, 534, 467, 400 };
            for (int hardness = 1; hardness <= 10; hardness++)
            {
                Assert.AreEqual(expected[hardness - 1], MiningCalculator.EfficiencyPermille(_rates, hardness), "hardness " + hardness);
            }
            Assert.AreEqual(0, MiningCalculator.EfficiencyPermille(_rates, 0));
            Assert.AreEqual(0, MiningCalculator.EfficiencyPermille(_rates, 11));
            Assert.AreEqual(0, MiningCalculator.EfficiencyPermille(default, 3), "no rates");
        }

        [Test]
        public void HourlyAmounts_ForTheTestVeins()
        {
            Assert.AreEqual(500, MiningCalculator.Kilograms(_rates, 1, 1, 60), "1 worker, softest rock: 0.5 t");
            Assert.AreEqual(1_000, MiningCalculator.Kilograms(_rates, 1, 2, 60), "2 workers: twice as much");
            Assert.AreEqual(1_300, MiningCalculator.Kilograms(_rates, 3, 3, 60), "vein A (hardness 3), 3 workers: 1,300.5 kg rounded down");
            Assert.AreEqual(667, MiningCalculator.Kilograms(_rates, 6, 2, 60), "vein B (hardness 6), 2 workers");
            Assert.AreEqual(200, MiningCalculator.Kilograms(_rates, 10, 1, 60), "hardest rock: 40%");
            Assert.AreEqual(8, MiningCalculator.Kilograms(_rates, 1, 1, 1), "one minute: 8.33 kg rounded down");
            Assert.AreEqual(31_212, MiningCalculator.Kilograms(_rates, 3, 3, 24 * 60), "vein A full game day: 31.21 t");
            Assert.Greater(MiningCalculator.Kilograms(_rates, 3, 1, 60), MiningCalculator.Kilograms(_rates, 6, 1, 60), "harder rock mines less");
        }

        [Test]
        public void SameInputs_AlwaysGiveTheSameAmount()
        {
            long first = MiningCalculator.Kilograms(_rates, 6, 2, 12_345);
            for (int i = 0; i < 1000; i++)
            {
                Assert.AreEqual(first, MiningCalculator.Kilograms(_rates, 6, 2, 12_345));
            }
            var random = new System.Random(49);
            for (int i = 0; i < 1000; i++)
            {
                int hardness = random.Next(1, 11);
                int workers = random.Next(1, 21);
                long minutes = random.Next(1, 100_000);
                long a = MiningCalculator.Kilograms(_rates, hardness, workers, minutes);
                Assert.AreEqual(a, MiningCalculator.Kilograms(_rates, hardness, workers, minutes));
                Assert.AreEqual(500L * workers * MiningCalculator.EfficiencyPermille(_rates, hardness) * minutes / 60_000, a,
                    "matches the formula, rounded down");
            }
        }

        [Test]
        public void MinuteByMinute_AddsUpExactlyToTheTotal()
        {
            foreach (int hardness in new[] { 1, 3, 6, 10 })
            {
                for (int workers = 1; workers <= 3; workers++)
                {
                    long sum = 0;
                    for (long minute = 0; minute < 600; minute++)
                    {
                        long step = MiningCalculator.KilogramsInMinute(_rates, hardness, workers, minute);
                        Assert.GreaterOrEqual(step, 0);
                        sum += step;
                    }
                    Assert.AreEqual(MiningCalculator.Kilograms(_rates, hardness, workers, 600), sum,
                        "no fractions lost (hardness " + hardness + ", workers " + workers + ")");
                }
            }
            // Splitting the same game time differently (as 1x / 2x / 3x speed would) gives the same ore.
            long oneGo = MiningCalculator.Kilograms(_rates, 3, 3, 180);
            long inThirds = 0;
            for (long minute = 0; minute < 180; minute++) inThirds += MiningCalculator.KilogramsInMinute(_rates, 3, 3, minute);
            Assert.AreEqual(oneGo, inThirds);
        }

        [Test]
        public void InvalidNumbers_GiveZero()
        {
            Assert.AreEqual(0, MiningCalculator.Kilograms(_rates, 3, 0, 60), "no workers");
            Assert.AreEqual(0, MiningCalculator.Kilograms(_rates, 3, -1, 60));
            Assert.AreEqual(0, MiningCalculator.Kilograms(_rates, 3, OreVeinDefinition.MaxWorkersLimit + 1, 60));
            Assert.AreEqual(0, MiningCalculator.Kilograms(_rates, 0, 1, 60), "hardness below 1");
            Assert.AreEqual(0, MiningCalculator.Kilograms(_rates, 11, 1, 60), "hardness above 10");
            Assert.AreEqual(0, MiningCalculator.Kilograms(_rates, 3, 1, 0));
            Assert.AreEqual(0, MiningCalculator.Kilograms(_rates, 3, 1, -60));
            Assert.AreEqual(0, MiningCalculator.Kilograms(_rates, 3, 1, MiningCalculator.MaxMinutes + 1));
            Assert.AreEqual(0, MiningCalculator.Kilograms(_rates, 3, 1, long.MaxValue));
            Assert.AreEqual(0, MiningCalculator.Kilograms(default, 3, 1, 60), "no rates");
            Assert.AreEqual(0, MiningCalculator.KilogramsInMinute(_rates, 3, 1, -1));
            Assert.Greater(MiningCalculator.Kilograms(new MiningRates(100_000, 1000, 1000), 1, 20, MiningCalculator.MaxMinutes), 0,
                "largest allowed numbers still calculate (no overflow)");
            Assert.AreEqual(0, MiningCalculator.LimitToRemaining(-5, 100));
            Assert.AreEqual(0, MiningCalculator.LimitToRemaining(5, -1));
        }

        [Test]
        public void VeinAmounts_StopAtWhatIsLeft_AndRespectTheVein()
        {
            var cardA = AssetDatabase.LoadAssetAtPath<OreVeinDefinition>(VeinFolder + "Vein_TestA.asset");
            var cardB = AssetDatabase.LoadAssetAtPath<OreVeinDefinition>(VeinFolder + "Vein_TestB.asset");
            long next = 0;
            var veins = new OreVeins(null, new[] { new VeinSite("test_a", cardA), new VeinSite("test_b", cardB) },
                () => new GameId(EntityKind.OreVein, ++next), key => key == cardA.DefinitionId ? cardA : key == cardB.DefinitionId ? cardB : null);
            veins.TryGet(veins.VeinIds[0], out OreVeinState a);
            veins.TryGet(veins.VeinIds[1], out OreVeinState b);

            Assert.AreEqual(1_300, MiningCalculator.KilogramsFromVein(_rates, a, 3, 60), "uses vein A's hardness 3");
            Assert.AreEqual(667, MiningCalculator.KilogramsFromVein(_rates, b, 2, 60), "uses vein B's hardness 6");
            Assert.AreEqual(0, MiningCalculator.KilogramsFromVein(_rates, b, 3, 60), "vein B allows only 2 workers");
            Assert.AreEqual(0, MiningCalculator.KilogramsFromVein(_rates, null, 1, 60));

            veins.TryTakeOre(b.Id, 499_500, out _);
            Assert.AreEqual(500, MiningCalculator.KilogramsFromVein(_rates, b, 2, 60), "only the 500 kg left");
            veins.TryTakeOre(b.Id, 500, out _);
            Assert.AreEqual(0, MiningCalculator.KilogramsFromVein(_rates, b, 2, 60), "depleted vein gives nothing");

            veins.TrySetStopped(a.Id, true);
            Assert.AreEqual(0, MiningCalculator.KilogramsFromVein(_rates, a, 3, 60), "stopped vein gives nothing");
            Assert.AreEqual(800_000, a.RemainingKilograms, "calculating never changes the vein");
        }
    }
}
