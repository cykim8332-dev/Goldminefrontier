using System;
using System.Collections.Generic;
using System.Linq;
using GoldMineFrontier.Data;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GoldMineFrontier.Tests.EditMode
{
    /// <summary>
    /// STEP 045: ore vein cards with different properties can be made, every value has a checked range,
    /// and the two test veins are valid and really different.
    /// (광맥 설정: 특성이 다른 광맥을 만들 수 있고, 모든 값의 범위를 검사하며, 시험 광맥 2개가 서로 다름)
    /// </summary>
    public class OreVeinDefinitionTests
    {
        private const string VeinFolder = "Assets/_Game/Data/Configs/OreVeins";
        private readonly List<Object> _created = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (Object o in _created) Object.DestroyImmediate(o);
            _created.Clear();
        }

        private OreVeinDefinition MakeVein(float reserveTons, float gradeGramsPerTon, int hardness, int difficulty, int maxWorkers)
        {
            var vein = ScriptableObject.CreateInstance<OreVeinDefinition>();
            _created.Add(vein);
            var so = new SerializedObject(vein);
            so.FindProperty("_definitionId").stringValue = "vein.custom";
            so.FindProperty("_displayName").stringValue = "Custom Vein";
            so.FindProperty("_totalReserveTons").floatValue = reserveTons;
            so.FindProperty("_goldGradeGramsPerTon").floatValue = gradeGramsPerTon;
            so.FindProperty("_rockHardness").intValue = hardness;
            so.FindProperty("_miningDifficulty").intValue = difficulty;
            so.FindProperty("_maxWorkers").intValue = maxWorkers;
            so.ApplyModifiedPropertiesWithoutUndo();
            return vein;
        }

        private static string Errors(OreVeinDefinition vein) => string.Join(" | ", vein.Validate());

        private static void AssertRefused(OreVeinDefinition vein, string fragment)
        {
            List<string> errors = vein.Validate();
            Assert.IsTrue(errors.Any(e => e.Contains(fragment)),
                "Expected an error containing '" + fragment + "', got: " + string.Join(" | ", errors));
        }

        private static OreVeinDefinition LoadVein(string file)
        {
            var vein = AssetDatabase.LoadAssetAtPath<OreVeinDefinition>(VeinFolder + "/" + file);
            Assert.IsNotNull(vein, file + " is missing");
            return vein;
        }

        [Test]
        public void CustomVein_KeepsEveryProperty()
        {
            OreVeinDefinition easy = MakeVein(1200, 2.5f, 2, 1, 5);
            OreVeinDefinition rich = MakeVein(150, 25.125f, 9, 8, 1);

            Assert.IsEmpty(easy.Validate(), Errors(easy));
            Assert.IsEmpty(rich.Validate(), Errors(rich));

            Assert.AreEqual(1_200_000, easy.TotalReserveKilograms);
            Assert.AreEqual(2500, easy.GoldGrade.MilligramsPerTonne);
            Assert.AreEqual(3_000_000, easy.TotalGoldMilligrams, "1,200 t x 2.5 g/t = 3,000 g");
            Assert.AreEqual(2, easy.RockHardness);
            Assert.AreEqual(1, easy.MiningDifficulty);
            Assert.AreEqual(5, easy.MaxWorkers);

            Assert.AreEqual(150_000, rich.TotalReserveKilograms);
            Assert.AreEqual(25_125, rich.GoldGrade.MilligramsPerTonne);
            Assert.AreEqual(3_768_750, rich.TotalGoldMilligrams, "150 t x 25.125 g/t = 3,768.75 g");
            Assert.AreEqual(9, rich.RockHardness);
            Assert.AreEqual(8, rich.MiningDifficulty);
            Assert.AreEqual(1, rich.MaxWorkers);
        }

        [Test]
        public void RangeEdges_AreAccepted()
        {
            OreVeinDefinition lowest = MakeVein(OreVeinDefinition.MinReserveTons, OreVeinDefinition.MinGradeGramsPerTon,
                OreVeinDefinition.MinLevel, OreVeinDefinition.MinLevel, 1);
            OreVeinDefinition highest = MakeVein(OreVeinDefinition.MaxReserveTons, OreVeinDefinition.MaxGradeGramsPerTon,
                OreVeinDefinition.MaxHardness, OreVeinDefinition.MaxDifficulty, OreVeinDefinition.MaxWorkersLimit);

            Assert.IsEmpty(lowest.Validate(), Errors(lowest));
            Assert.IsEmpty(highest.Validate(), Errors(highest));
            Assert.AreEqual(1, lowest.GoldGrade.MilligramsPerTonne, "0.001 g/t is the smallest grade");
            Assert.AreEqual(100_000_000, highest.TotalReserveKilograms);
            Assert.AreEqual(100_000_000_000, highest.TotalGoldMilligrams, "100,000 t x 1,000 g/t = 100 t of gold");
        }

        [Test]
        public void OutOfRangeValues_AreReported()
        {
            AssertRefused(MakeVein(0.5f, 5, 3, 3, 3), "Total reserve");
            AssertRefused(MakeVein(100_001, 5, 3, 3, 3), "Total reserve");
            AssertRefused(MakeVein(-10, 5, 3, 3, 3), "Total reserve");
            AssertRefused(MakeVein(float.NaN, 5, 3, 3, 3), "Total reserve");
            AssertRefused(MakeVein(float.PositiveInfinity, 5, 3, 3, 3), "Total reserve");

            AssertRefused(MakeVein(500, 0, 3, 3, 3), "Gold grade");
            AssertRefused(MakeVein(500, 0.0004f, 3, 3, 3), "Gold grade");
            AssertRefused(MakeVein(500, 1000.5f, 3, 3, 3), "Gold grade");
            AssertRefused(MakeVein(500, float.NaN, 3, 3, 3), "Gold grade");

            AssertRefused(MakeVein(500, 5, 0, 3, 3), "Rock hardness");
            AssertRefused(MakeVein(500, 5, 11, 3, 3), "Rock hardness");
            AssertRefused(MakeVein(500, 5, 3, 0, 3), "Mining difficulty");
            AssertRefused(MakeVein(500, 5, 3, 11, 3), "Mining difficulty");
            AssertRefused(MakeVein(500, 5, 3, 3, 0), "Max workers");
            AssertRefused(MakeVein(500, 5, 3, 3, 21), "Max workers");
        }

        [Test]
        public void InvalidValues_GiveZeroAmounts_NotGarbage()
        {
            OreVeinDefinition broken = MakeVein(float.NaN, float.NaN, 3, 3, 3);
            Assert.AreEqual(0, broken.TotalReserveKilograms);
            Assert.AreEqual(0, broken.GoldGrade.MilligramsPerTonne);
            Assert.AreEqual(0, broken.TotalGoldMilligrams);
        }

        [Test]
        public void TestVeins_AreValid_AndHaveDifferentCharacter()
        {
            OreVeinDefinition a = LoadVein("Vein_TestA.asset");
            OreVeinDefinition b = LoadVein("Vein_TestB.asset");

            Assert.IsEmpty(a.Validate(), Errors(a));
            Assert.IsEmpty(b.Validate(), Errors(b));
            Assert.AreNotEqual(a.DefinitionId, b.DefinitionId);

            // A: bigger, softer, easier and fits more workers. B: smaller but richer, harder and tighter.
            Assert.Greater(a.TotalReserveKilograms, b.TotalReserveKilograms);
            Assert.Greater(b.GoldGrade.MilligramsPerTonne, a.GoldGrade.MilligramsPerTonne);
            Assert.Greater(b.RockHardness, a.RockHardness);
            Assert.Greater(b.MiningDifficulty, a.MiningDifficulty);
            Assert.Greater(a.MaxWorkers, b.MaxWorkers);

            Assert.AreEqual(12_800_000, a.TotalGoldMilligrams, "STEP 133: 3,200 t x 4 g/t = 12,800 g");
            Assert.AreEqual(18_000_000, b.TotalGoldMilligrams, "STEP 133: 2,000 t x 9 g/t = 18,000 g");
        }

        [Test]
        public void EveryVeinCard_InProject_IsValid_WithUniqueId()
        {
            string[] guids = AssetDatabase.FindAssets("t:OreVeinDefinition", new[] { "Assets/_Game" });
            Assert.GreaterOrEqual(guids.Length, 2, "the MVP has at least two veins");

            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var vein = AssetDatabase.LoadAssetAtPath<OreVeinDefinition>(path);
                Assert.IsEmpty(vein.Validate(), path + ": " + Errors(vein));
                Assert.IsTrue(vein.DefinitionId.StartsWith("vein.", StringComparison.Ordinal), path + " id should start with 'vein.'");
                Assert.IsTrue(ids.Add(vein.DefinitionId), "duplicate vein id " + vein.DefinitionId);
            }
        }
    }
}
