using System.Collections.Generic;
using GoldMineFrontier.Data;
using GoldMineFrontier.Vehicles;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace GoldMineFrontier.Tests.EditMode
{
    /// <summary>
    /// STEP 068: equipment setting data (developer decisions) — one excavator ($4,000, 2 t per hour) and one dump truck; fuel only
    /// while working and upkeep once a day; an operator below the required technique still drives, but slower (more technique is never
    /// slower); the model list refuses empty, invalid, duplicate or missing cards.
    /// (장비 설정 데이터: 굴착기·덤프트럭 카드 값, 기술력 효율, 모델 목록 검사)
    /// </summary>
    public class EquipmentModelTests
    {
        private const string Folder = "Assets/_Game/Data/Configs/Equipment/";

        private EquipmentDefinition _excavator;
        private EquipmentDefinition _truck;
        private readonly List<Object> _made = new List<Object>();

        [SetUp]
        public void SetUp()
        {
            _excavator = AssetDatabase.LoadAssetAtPath<EquipmentDefinition>(Folder + "Equipment_ExcavatorBasic.asset");
            _truck = AssetDatabase.LoadAssetAtPath<EquipmentDefinition>(Folder + "Equipment_DumpTruckBasic.asset");
            Assert.IsNotNull(_excavator, "excavator card");
            Assert.IsNotNull(_truck, "dump truck card");
        }

        [TearDown]
        public void TearDown()
        {
            foreach (Object o in _made)
            {
                Object.DestroyImmediate(o);
            }
            _made.Clear();
        }

        private EquipmentDefinition MakeCard(string id, System.Action<SerializedObject> edit = null)
        {
            var card = ScriptableObject.CreateInstance<EquipmentDefinition>();
            card.name = id;
            _made.Add(card);
            var s = new SerializedObject(card);
            s.FindProperty("_definitionId").stringValue = id;
            s.FindProperty("_displayName").stringValue = id;
            edit?.Invoke(s);
            s.ApplyModifiedPropertiesWithoutUndo();
            return card;
        }

        private static EquipmentStats Stats(EquipmentDefinition card)
        {
            Assert.IsTrue(EquipmentStats.TryFrom(card, out EquipmentStats stats), card.name + ": " + string.Join(" ", card.Validate()));
            return stats;
        }

        [Test]
        public void Cards_HaveTheDevelopersValues()
        {
            Assert.IsEmpty(_excavator.Validate());
            Assert.IsEmpty(_truck.Validate());
            EquipmentStats ex = Stats(_excavator);
            Assert.AreEqual("equipment.excavator_basic", ex.ModelId);
            Assert.AreEqual(EquipmentCategory.Excavator, ex.Category);
            Assert.AreEqual(4000, ex.PurchasePrice, "developer decision: $4,000");
            Assert.AreEqual(2000, ex.WorkKilogramsPerHour, "developer decision: 2 t per hour (4 average miners)");
            Assert.AreEqual(0, ex.CapacityKilograms, "an excavator carries nothing");
            Assert.AreEqual(12_000, ex.FuelMillilitersPerHour, "12 L per working hour");
            Assert.AreEqual(150, ex.MaintenancePerDay, "STEP 132 developer decision: $150 per day");
            Assert.AreEqual(40, ex.RequiredTechnique);
            Assert.AreEqual(100, ex.MaxDurability);
            Assert.AreEqual(100, ex.WearOutHours);
            Assert.AreEqual(1.5f, _excavator.MoveSpeed);
            Assert.AreEqual(240_000, _excavator.FuelTankMilliliters, "STEP 069: 240 L tank (about 20 working hours)");

            EquipmentStats truck = Stats(_truck);
            Assert.AreEqual("equipment.dump_truck_basic", truck.ModelId);
            Assert.AreEqual(EquipmentCategory.DumpTruck, truck.Category);
            Assert.AreEqual(3000, truck.PurchasePrice);
            Assert.AreEqual(0, truck.WorkKilogramsPerHour, "trucks carry, they do not dig");
            Assert.AreEqual(10_000, truck.CapacityKilograms, "10 t load");
            Assert.AreEqual(8_000, truck.FuelMillilitersPerHour);
            Assert.AreEqual(100, truck.MaintenancePerDay, "STEP 132 developer decision: $100 per day");
            Assert.AreEqual(30, truck.RequiredTechnique);
            Assert.AreEqual(5f, _truck.MoveSpeed);
            Assert.AreEqual(160_000, _truck.FuelTankMilliliters, "STEP 069: 160 L tank (about 20 working hours)");
        }

        [Test]
        public void Operator_BelowTheRequirementStillDrivesButSlower_MoreTechniqueIsNeverSlower()
        {
            EquipmentStats ex = Stats(_excavator); // needs 40, 50% at 0, 120% at 100
            Assert.AreEqual(500, ex.OperatorPermille(0), "technique 0 still drives, at half speed");
            Assert.AreEqual(750, ex.OperatorPermille(20));
            Assert.AreEqual(1000, ex.OperatorPermille(40), "100% at the required technique");
            Assert.AreEqual(1100, ex.OperatorPermille(70));
            Assert.AreEqual(1200, ex.OperatorPermille(100), "an expert is 20% faster");
            Assert.AreEqual(1000, ex.WorkKilogramsPerHourFor(0));
            Assert.AreEqual(2000, ex.WorkKilogramsPerHourFor(40));
            Assert.AreEqual(2400, ex.WorkKilogramsPerHourFor(100));
            Assert.AreEqual(0, ex.OperatorPermille(-1));
            Assert.AreEqual(0, ex.OperatorPermille(101));
            Assert.AreEqual(1000, Stats(_truck).OperatorPermille(30));
            Assert.AreEqual(0, Stats(_truck).WorkKilogramsPerHourFor(100), "a truck digs nothing at any technique");

            foreach (EquipmentStats stats in new[] { ex, Stats(_truck), Make(0), Make(100), Make(1), Make(99) })
            {
                int previous = 0;
                for (int t = 0; t <= 100; t++)
                {
                    int now = stats.OperatorPermille(t);
                    Assert.GreaterOrEqual(now, previous, stats.RequiredTechnique + " needed, technique " + t);
                    Assert.That(now, Is.InRange(500, 1200));
                    previous = now;
                }
                Assert.AreEqual(1000, stats.OperatorPermille(stats.RequiredTechnique), "100% exactly at the requirement");
            }
            Assert.AreEqual(1000, Make(0).OperatorPermille(0), "needs nothing: anyone runs it at 100%");
            Assert.AreEqual(1000, Make(100).OperatorPermille(100), "needs 100: only an expert reaches 100%");

            Assert.IsFalse(default(EquipmentStats).IsValid);
            Assert.AreEqual(0, default(EquipmentStats).OperatorPermille(50));
            Assert.Throws<System.ArgumentException>(() => new EquipmentStats("x", EquipmentCategory.Excavator, 0, 0, 1, 0, 0, 1, 1, 40, 50, 120), "free equipment");
            Assert.Throws<System.ArgumentException>(() => new EquipmentStats("x", EquipmentCategory.Excavator, 1, 0, 1, 0, 0, 1, 1, 101, 50, 120));
            Assert.Throws<System.ArgumentException>(() => new EquipmentStats("x", EquipmentCategory.Excavator, 1, 0, 1, 0, 0, 1, 1, 40, 120, 120), "slower-than-100% floor above 100");
        }

        private static EquipmentStats Make(int requiredTechnique) =>
            new EquipmentStats("test", EquipmentCategory.Excavator, 1000, 10, 2000, 0, 1000, 100, 100, requiredTechnique, 50, 120);

        [Test]
        public void BadCardValues_AreRefused()
        {
            Assert.IsNotEmpty(MakeCard("t.a", s => s.FindProperty("_wearOutHours").intValue = 0).Validate());
            Assert.IsNotEmpty(MakeCard("t.b", s => s.FindProperty("_efficiencyAtZeroTechniquePercent").intValue = 101).Validate());
            Assert.IsNotEmpty(MakeCard("t.c", s => s.FindProperty("_efficiencyAtFullTechniquePercent").intValue = 99).Validate());
            Assert.IsNotEmpty(MakeCard("t.d", s => s.FindProperty("_purchasePrice").longValue = 0).Validate(), "equipment is never free");
            Assert.IsNotEmpty(MakeCard("t.e", s => s.FindProperty("_maintenancePerDay").longValue = -1).Validate());
            Assert.IsNotEmpty(MakeCard("t.f", s => s.FindProperty("_fuelPerHour").floatValue = -1).Validate());
            Assert.IsNotEmpty(MakeCard("t.g", s => s.FindProperty("_moveSpeed").floatValue = 31).Validate());
            Assert.IsNotEmpty(MakeCard("t.h", s => s.FindProperty("_category").intValue = 7).Validate(), "unknown kind");
            EquipmentDefinition broken = MakeCard("t.i", s => s.FindProperty("_maxDurability").intValue = 0);
            Assert.IsFalse(EquipmentStats.TryFrom(broken, out EquipmentStats none));
            Assert.IsFalse(none.IsValid);
            Assert.IsFalse(EquipmentStats.TryFrom(null, out _));
            Assert.IsEmpty(MakeCard("t.ok").Validate(), "the default values make a valid truck card");
        }

        [Test]
        public void ModelList_ChecksTheCards_AndFindsByKey()
        {
            var errors = new List<string>();
            EquipmentModels models = EquipmentModels.TryCreate(new[] { _excavator, _truck, _excavator }, errors);
            Assert.IsNotNull(models, string.Join(" ", errors));
            Assert.AreEqual(2, models.Count, "the same card listed twice counts once");
            CollectionAssert.AreEqual(new[] { _excavator, _truck }, models.Cards, "list order");
            Assert.AreSame(_truck, models.FindCard("equipment.dump_truck_basic"));
            Assert.IsNull(models.FindCard("equipment.ghost"));
            Assert.IsNull(models.FindCard(null));
            Assert.IsTrue(models.TryGetStats("equipment.excavator_basic", out EquipmentStats ex));
            Assert.AreEqual(2000, ex.WorkKilogramsPerHour);
            Assert.IsFalse(models.TryGetStats("equipment.ghost", out EquipmentStats ghost));
            Assert.IsFalse(ghost.IsValid);

            AssertRefused(new[] { _excavator, null }, "empty");
            AssertRefused(new[] { _excavator, MakeCard(_excavator.DefinitionId) }, "use the key");
            AssertRefused(new[] { MakeCard("t.bad", s => s.FindProperty("_purchasePrice").longValue = 0) }, "t.bad");
            AssertRefused(new EquipmentDefinition[0], "No equipment cards");
            AssertRefused(null, "No equipment cards");
            Assert.Throws<System.ArgumentNullException>(() => EquipmentModels.TryCreate(new[] { _truck }, null));
        }

        private static void AssertRefused(IEnumerable<EquipmentDefinition> cards, string expected)
        {
            var errors = new List<string>();
            Assert.IsNull(EquipmentModels.TryCreate(cards, errors));
            Assert.IsNotEmpty(errors);
            StringAssert.Contains(expected, string.Join(" ", errors));
        }
    }
}
