using System;
using System.Collections.Generic;
using System.Linq;
using GoldMineFrontier.Data;
using GoldMineFrontier.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GoldMineFrontier.Tests.EditMode
{
    /// <summary>
    /// STEP 025: config definitions accept good values and report bad ones; project assets stay valid.
    /// (설정 카드: 올바른 값은 통과, 잘못된 값은 이유와 함께 보고, 프로젝트의 카드 전체가 유효)
    /// </summary>
    public class DefinitionTests
    {
        private readonly List<Object> _created = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (Object o in _created) Object.DestroyImmediate(o);
            _created.Clear();
        }

        // Creates an in-memory definition with a valid id/name, then applies field overrides.
        private T Make<T>(string id = "test.item", Action<SerializedObject> edit = null) where T : GameDefinition
        {
            var def = ScriptableObject.CreateInstance<T>();
            _created.Add(def);
            var so = new SerializedObject(def);
            so.FindProperty("_definitionId").stringValue = id;
            so.FindProperty("_displayName").stringValue = "Test";
            edit?.Invoke(so);
            so.ApplyModifiedPropertiesWithoutUndo();
            return def;
        }

        private static void AssertHasError(GameDefinition def, string fragment)
        {
            List<string> errors = def.Validate();
            Assert.IsTrue(errors.Any(e => e.Contains(fragment)),
                "Expected an error containing '" + fragment + "', got: " + string.Join(" | ", errors));
        }

        [Test]
        public void DefaultValues_AreValid_ForEveryDefinitionType()
        {
            Assert.IsEmpty(Make<OreVeinDefinition>().Validate());
            Assert.IsEmpty(Make<WorkerTypeDefinition>().Validate());
            Assert.IsEmpty(Make<EquipmentDefinition>().Validate());
            Assert.IsEmpty(Make<EconomyDefinition>().Validate());
            Assert.IsEmpty(Make<MiningDefinition>().Validate());
            Assert.IsEmpty(Make<WorkerRulesDefinition>().Validate());
            // A gold vault must store something, so give it capacity.
            Assert.IsEmpty(Make<BuildingDefinition>(edit: s => s.FindProperty("_storageCapacity").floatValue = 100).Validate());
        }

        [TestCase("")]
        [TestCase("NoDots")]
        [TestCase("Vein.TestA")]
        [TestCase("vein. a")]
        public void BadDefinitionId_IsReported(string id)
        {
            AssertHasError(Make<OreVeinDefinition>(id), "Definition id");
        }

        [Test]
        public void EmptyDisplayName_IsReported()
        {
            AssertHasError(Make<OreVeinDefinition>(edit: s => s.FindProperty("_displayName").stringValue = " "), "Display name");
        }

        [Test]
        public void OreVein_BadValues_AreReported()
        {
            AssertHasError(Make<OreVeinDefinition>(edit: s => s.FindProperty("_totalReserveTons").floatValue = -5), "Total reserve");
            AssertHasError(Make<OreVeinDefinition>(edit: s => s.FindProperty("_goldGradeGramsPerTon").floatValue = 0), "Gold grade");
            AssertHasError(Make<OreVeinDefinition>(edit: s => s.FindProperty("_rockHardness").intValue = 11), "Rock hardness");
            AssertHasError(Make<OreVeinDefinition>(edit: s => s.FindProperty("_maxWorkers").intValue = 0), "Max workers");
        }

        [Test]
        public void WorkerType_BadValues_AreReported()
        {
            AssertHasError(Make<WorkerTypeDefinition>(edit: s =>
            {
                s.FindProperty("_strength._min").intValue = 80;
                s.FindProperty("_strength._max").intValue = 20;
            }), "Strength: minimum 80 is larger than maximum 20");
            AssertHasError(Make<WorkerTypeDefinition>(edit: s => s.FindProperty("_skill._max").intValue = 150), "Skill max");
            AssertHasError(Make<WorkerTypeDefinition>(edit: s => s.FindProperty("_summary").stringValue = " "), "Summary is empty");
            AssertHasError(Make<WorkerTypeDefinition>(edit: s => s.FindProperty("_summary").stringValue = new string('x', 81)), "Summary is longer");
            AssertHasError(Make<WorkerTypeDefinition>(edit: s => s.FindProperty("_hireCost").longValue = -10), "Hire cost");
        }

        [Test]
        public void Equipment_BadValues_AreReported()
        {
            AssertHasError(Make<EquipmentDefinition>(edit: s => s.FindProperty("_capacityTons").floatValue = 0), "Dump truck capacity");
            AssertHasError(Make<EquipmentDefinition>(edit: s => s.FindProperty("_moveSpeed").floatValue = 0), "Move speed");
            AssertHasError(Make<EquipmentDefinition>(edit: s => s.FindProperty("_category").enumValueIndex = (int)EquipmentCategory.Excavator), "Excavator work");
            AssertHasError(Make<EquipmentDefinition>(edit: s => s.FindProperty("_maxDurability").intValue = 0), "Max durability");
            AssertHasError(Make<EquipmentDefinition>(edit: s => s.FindProperty("_purchasePrice").longValue = -1), "Purchase price");
        }

        [Test]
        public void Equipment_ExcavatorWithoutCapacity_IsValid()
        {
            var excavator = Make<EquipmentDefinition>(edit: s =>
            {
                s.FindProperty("_category").enumValueIndex = (int)EquipmentCategory.Excavator;
                s.FindProperty("_capacityTons").floatValue = 0;
                s.FindProperty("_workTonsPerHour").floatValue = 2;
            });
            Assert.IsEmpty(excavator.Validate());
        }

        [Test]
        public void Building_BadValues_AreReported()
        {
            AssertHasError(Make<BuildingDefinition>(), "GoldVault storage capacity");
            AssertHasError(Make<BuildingDefinition>(edit: s =>
            {
                s.FindProperty("_storageCapacity").floatValue = 100;
                s.FindProperty("_footprintCells").vector2IntValue = new Vector2Int(0, 2);
            }), "Footprint X");
            AssertHasError(Make<BuildingDefinition>(edit: s =>
            {
                s.FindProperty("_storageCapacity").floatValue = 100;
                s.FindProperty("_buildCost").longValue = -1;
            }), "Build cost");
        }

        [Test]
        public void Economy_BadValues_AreReported()
        {
            AssertHasError(Make<EconomyDefinition>(edit: s => s.FindProperty("_goldRecoveryRate").floatValue = 1.5f), "Gold recovery rate");
            AssertHasError(Make<EconomyDefinition>(edit: s => s.FindProperty("_goldPricePerGram").longValue = 0), "Gold price");
            AssertHasError(Make<EconomyDefinition>(edit: s =>
            {
                s.FindProperty("_startingMoney").longValue = 500;
                s.FindProperty("_maxMoney").longValue = 100;
            }), "Starting money vs max money");
        }

        [Test]
        public void Audit_FindsDuplicateDefinitionIds()
        {
            var a = Make<OreVeinDefinition>("vein.same");
            var b = Make<OreVeinDefinition>("vein.same");
            List<string> problems = DefinitionAudit.Run(new GameDefinition[] { a, b });
            Assert.IsTrue(problems.Any(p => p.Contains("Duplicate definition id 'vein.same'")), string.Join(" | ", problems));
        }

        [Test]
        public void AllDefinitionAssetsInProject_AreValid_AndIdsUnique()
        {
            List<GameDefinition> all = DefinitionAudit.FindAll();
            Assert.GreaterOrEqual(all.Count, 6, "MVP sample definitions are missing.");
            List<string> problems = DefinitionAudit.Run(all);
            Assert.IsEmpty(problems, string.Join("\n", problems));
        }
    }
}
