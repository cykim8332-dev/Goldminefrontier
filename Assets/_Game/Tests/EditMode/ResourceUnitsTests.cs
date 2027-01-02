using GoldMineFrontier.Core;
using GoldMineFrontier.Data;
using NUnit.Framework;
using UnityEditor;

namespace GoldMineFrontier.Tests.EditMode
{
    /// <summary>
    /// STEP 041: resource types, base units (kg / mg / mL), limits, rounding rules, metric screen text, ore grade.
    /// (자원 종류·기본 단위·한계·반올림 규칙·미터법 표시·광석 품위)
    /// </summary>
    public class ResourceUnitsTests
    {
        [Test]
        public void Types_HaveStableNumbersAndKeys()
        {
            Assert.AreEqual(1, (int)ResourceType.RawOre);
            Assert.AreEqual(2, (int)ResourceType.CrushedOre);
            Assert.AreEqual(3, (int)ResourceType.Gold);
            Assert.AreEqual(4, (int)ResourceType.Fuel);
            Assert.AreEqual("ore", ResourceUnits.Key(ResourceType.RawOre));
            Assert.AreEqual("crushed_ore", ResourceUnits.Key(ResourceType.CrushedOre));
            Assert.AreEqual("gold", ResourceUnits.Key(ResourceType.Gold));
            Assert.AreEqual("fuel", ResourceUnits.Key(ResourceType.Fuel));
        }

        [Test]
        public void Units_AreMetric_WithThousandBasePerDisplay()
        {
            Assert.AreEqual("kg", ResourceUnits.BaseUnit(ResourceType.RawOre));
            Assert.AreEqual("kg", ResourceUnits.BaseUnit(ResourceType.CrushedOre));
            Assert.AreEqual("mg", ResourceUnits.BaseUnit(ResourceType.Gold));
            Assert.AreEqual("mL", ResourceUnits.BaseUnit(ResourceType.Fuel));
            Assert.AreEqual("t", ResourceUnits.DisplayUnit(ResourceType.RawOre));
            Assert.AreEqual("g", ResourceUnits.DisplayUnit(ResourceType.Gold));
            Assert.AreEqual("L", ResourceUnits.DisplayUnit(ResourceType.Fuel));
            Assert.AreEqual(1000, ResourceUnits.BasePerDisplayUnit);
            Assert.Throws<System.ArgumentException>(() => ResourceUnits.BaseUnit(ResourceType.None));
        }

        [Test]
        public void Limit_IsSafeFromOverflow()
        {
            Assert.Less(ResourceUnits.MaxAmount * 2, long.MaxValue / 1000);
            Assert.IsTrue(ResourceUnits.IsValidAmount(0));
            Assert.IsTrue(ResourceUnits.IsValidAmount(ResourceUnits.MaxAmount));
            Assert.IsFalse(ResourceUnits.IsValidAmount(-1));
            Assert.IsFalse(ResourceUnits.IsValidAmount(ResourceUnits.MaxAmount + 1));
        }

        [Test]
        public void AddAndSubtract_StayInRange_AndNeverGoNegative()
        {
            Assert.IsTrue(ResourceUnits.TryAdd(1500, 2500, out long sum));
            Assert.AreEqual(4000, sum);
            Assert.IsFalse(ResourceUnits.TryAdd(ResourceUnits.MaxAmount, 1, out sum));
            Assert.AreEqual(0, sum);
            Assert.IsFalse(ResourceUnits.TryAdd(-1, 5, out sum));
            Assert.IsTrue(ResourceUnits.TrySubtract(4000, 4000, out long rest));
            Assert.AreEqual(0, rest);
            Assert.IsFalse(ResourceUnits.TrySubtract(10, 11, out rest), "cannot take more than is there");
            Assert.AreEqual(0, rest);
        }

        [Test]
        public void SettingsValues_ConvertToNearest_CalculatedValues_RoundDown()
        {
            Assert.IsTrue(ResourceUnits.TryFromDisplayNearest(800.5, out long kg));
            Assert.AreEqual(800_500, kg);
            Assert.IsTrue(ResourceUnits.TryFromDisplayNearest(0.0015, out kg));
            Assert.AreEqual(2, kg, "half rounds away from zero");
            Assert.IsTrue(ResourceUnits.TryFromDisplayNearest(1.1, out kg));
            Assert.AreEqual(1100, kg, "no float drift (1.1 t is 1,100 kg, not 1,099)");
            Assert.IsTrue(ResourceUnits.TryFromDisplayDown(0.0019, out kg));
            Assert.AreEqual(1, kg, "calculated amounts never round up");
            Assert.IsFalse(ResourceUnits.TryFromDisplayNearest(-0.1, out _));
            Assert.IsFalse(ResourceUnits.TryFromDisplayNearest(double.NaN, out _));
            Assert.IsFalse(ResourceUnits.TryFromDisplayNearest(double.PositiveInfinity, out _));
            Assert.IsFalse(ResourceUnits.TryFromDisplayNearest(1e13, out _), "above the limit");
            Assert.AreEqual(12.345, ResourceUnits.ToDisplay(12_345), 1e-9);
        }

        [Test]
        public void Format_IsMetric_RoundedDown_InvariantDigits()
        {
            Assert.AreEqual("12.35 t", ResourceUnits.Format(ResourceType.RawOre, 12_359));
            Assert.AreEqual("0.00 t", ResourceUnits.Format(ResourceType.CrushedOre, 9));
            Assert.AreEqual("1,234.56 g", ResourceUnits.Format(ResourceType.Gold, 1_234_567));
            Assert.AreEqual("12.3 L", ResourceUnits.Format(ResourceType.Fuel, 12_399));
            Assert.AreEqual("1,000,000,000,000.00 t", ResourceUnits.Format(ResourceType.RawOre, ResourceUnits.MaxAmount));
        }

        [Test]
        public void Grade_StoresMilligramsPerTonne_FromSettings()
        {
            Assert.IsTrue(OreGrade.TryFromGramsPerTonne(4.5, out OreGrade grade));
            Assert.AreEqual(4500, grade.MilligramsPerTonne);
            Assert.AreEqual(4.5, grade.GramsPerTonne, 1e-9);
            Assert.AreEqual("4.5 g/t", grade.ToString());
            Assert.IsTrue(OreGrade.TryFromGramsPerTonne(9.1254, out grade));
            Assert.AreEqual("9.125 g/t", grade.ToString());
            Assert.IsFalse(OreGrade.TryFromGramsPerTonne(-1, out _));
            Assert.IsFalse(OreGrade.TryFromGramsPerTonne(double.NaN, out _));
            Assert.IsFalse(OreGrade.TryFromMilligramsPerTonne(OreGrade.MaxMilligramsPerTonne + 1, out _));
            Assert.AreEqual(OreGrade.Zero, default(OreGrade));
        }

        [Test]
        public void Grade_GoldInOre_IsKilogramsTimesGramsPerTonne_RoundedDown()
        {
            OreGrade.TryFromGramsPerTonne(4, out OreGrade four);
            Assert.IsTrue(four.TryGoldIn(1, out long mg));
            Assert.AreEqual(4, mg, "1 kg of 4 g/t ore holds 4 mg of gold");
            Assert.IsTrue(four.TryGoldIn(800_000, out mg));
            Assert.AreEqual(3_200_000, mg, "800 t × 4 g/t = 3,200 g");
            OreGrade.TryFromGramsPerTonne(4.5, out OreGrade fourHalf);
            Assert.IsTrue(fourHalf.TryGoldIn(1, out mg));
            Assert.AreEqual(4, mg, "4.5 mg rounds down to 4 mg (gold is never created)");
            Assert.IsFalse(four.TryGoldIn(-1, out _));
        }

        [Test]
        public void Grade_FromContent_RoundsDown_AndKeepsMixesExact()
        {
            Assert.IsTrue(OreGrade.TryFromContent(1000, 4000, out OreGrade grade));
            Assert.AreEqual(4000, grade.MilligramsPerTonne);
            // Mix 1 t at 4 g/t with 2 t at 9 g/t: 22,000 mg in 3,000 kg = 7.333... g/t → 7.333
            Assert.IsTrue(OreGrade.TryFromContent(3000, 4000 + 18000, out grade));
            Assert.AreEqual(7333, grade.MilligramsPerTonne);
            Assert.IsTrue(OreGrade.TryFromContent(0, 0, out grade));
            Assert.AreEqual(OreGrade.Zero, grade);
            Assert.IsFalse(OreGrade.TryFromContent(0, 5, out _), "gold without ore is impossible");
            Assert.IsFalse(OreGrade.TryFromContent(1, 2_000_000, out _), "above pure gold");
        }

        [Test]
        public void Definitions_ExposeBaseUnits()
        {
            var vein = AssetDatabase.LoadAssetAtPath<OreVeinDefinition>("Assets/_Game/Data/Configs/OreVeins/Vein_TestA.asset");
            Assert.IsNotNull(vein);
            Assert.AreEqual(3_200_000, vein.TotalReserveKilograms, "STEP 133: 3,200 t");
            Assert.AreEqual(4000, vein.GoldGrade.MilligramsPerTonne);
            Assert.IsTrue(vein.GoldGrade.TryGoldIn(vein.TotalReserveKilograms, out long goldMg));
            Assert.AreEqual(12_800_000, goldMg, "test vein A holds 12,800 g of gold (STEP 133)");
            Assert.IsEmpty(vein.Validate());

            foreach (string guid in AssetDatabase.FindAssets("t:EquipmentDefinition", new[] { "Assets/_Game/Data/Configs" }))
            {
                var equipment = AssetDatabase.LoadAssetAtPath<EquipmentDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                Assert.AreEqual((long)System.Math.Round((decimal)equipment.CapacityTons * 1000m), equipment.CapacityKilograms, equipment.name);
                Assert.AreEqual((long)System.Math.Round((decimal)equipment.FuelPerHour * 1000m), equipment.FuelPerHourMilliliters, equipment.name);
            }
        }
    }
}
