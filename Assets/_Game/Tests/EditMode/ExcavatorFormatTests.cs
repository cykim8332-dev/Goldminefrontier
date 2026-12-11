using GoldMineFrontier.UI;
using GoldMineFrontier.Vehicles;
using GoldMineFrontier.Workers;
using NUnit.Framework;

namespace GoldMineFrontier.Tests.EditMode
{
    /// <summary>
    /// STEP 071: texts of the excavator line in the vein window — status, rate in t/h (rounded down), refusal messages.
    /// (광맥 창 굴착기 줄 글자: 상태·속도·거절 문구)
    /// </summary>
    public class ExcavatorFormatTests
    {
        [Test]
        public void Status_ShowsNoneDrivingDiggingAndProblems()
        {
            Assert.AreEqual("None", ExcavatorFormat.StatusText(false, EquipmentWorkState.Working, 1_800));
            Assert.AreEqual("On the way", ExcavatorFormat.StatusText(true, EquipmentWorkState.Parked, 0));
            Assert.AreEqual("On the way", ExcavatorFormat.StatusText(true, EquipmentWorkState.Moving, 0));
            Assert.AreEqual("Digging 1.80 t/h", ExcavatorFormat.StatusText(true, EquipmentWorkState.Working, 1_800));
            Assert.AreEqual("Digging 1.33 t/h", ExcavatorFormat.StatusText(true, EquipmentWorkState.Working, 1_339), "rounded down");
            Assert.AreEqual("Out of fuel", ExcavatorFormat.StatusText(true, EquipmentWorkState.OutOfFuel, 0));
            Assert.AreEqual("Broken", ExcavatorFormat.StatusText(true, EquipmentWorkState.Broken, 0));
        }

        [Test]
        public void Refusals_HaveAReason()
        {
            Assert.IsNull(ExcavatorFormat.RefusalText(EquipmentJobResult.Success));
            StringAssert.Contains("Shop", ExcavatorFormat.RefusalText(EquipmentJobResult.NoFreeExcavator));
            StringAssert.Contains("depleted", ExcavatorFormat.RefusalText(EquipmentJobResult.VeinDepleted));
            StringAssert.Contains("already", ExcavatorFormat.RefusalText(EquipmentJobResult.VeinHasExcavator));
            StringAssert.Contains("UnknownVein", ExcavatorFormat.RefusalText(EquipmentJobResult.UnknownVein));
        }

        [Test]
        public void Status_WithOperator_AndOperatorTexts()
        {
            // STEP 072: a machine works only with its operator aboard and Driving.
            Assert.AreEqual("Needs operator", ExcavatorFormat.StatusText(true, EquipmentWorkState.Working, 0, false, false, MinerActivity.Idle));
            Assert.AreEqual("Operator walking", ExcavatorFormat.StatusText(true, EquipmentWorkState.Parked, 0, true, false, MinerActivity.Moving));
            Assert.AreEqual("Operator resting", ExcavatorFormat.StatusText(true, EquipmentWorkState.Working, 0, true, true, MinerActivity.Resting));
            Assert.AreEqual("Digging 2.40 t/h", ExcavatorFormat.StatusText(true, EquipmentWorkState.Working, 2_400, true, true, MinerActivity.Driving));
            Assert.AreEqual("Broken", ExcavatorFormat.StatusText(true, EquipmentWorkState.Broken, 0, false, false, MinerActivity.Idle), "broken wins");
            Assert.AreEqual("None", ExcavatorFormat.StatusText(false, EquipmentWorkState.Parked, 0, false, false, MinerActivity.Idle));

            Assert.AreEqual("Kim · Driving", OperatorFormat.SeatText("Kim", true, MinerActivity.Driving));
            Assert.AreEqual("Kim · Walking", OperatorFormat.SeatText("Kim", false, MinerActivity.Moving));
            Assert.AreEqual("Kim · Resting", OperatorFormat.SeatText("Kim", true, MinerActivity.Resting));
            Assert.AreEqual("TEC 45 · 104%", OperatorFormat.EfficiencyText(45, 1045));
            Assert.AreEqual("Operator for Basic Excavator", OperatorFormat.PickerTitle("Basic Excavator"));
            Assert.AreEqual("On Test Vein B", OperatorFormat.PickNote(OperatorResult.HasVeinJob, MinerActivity.Mining, "Test Vein B"));
            Assert.AreEqual("Drives another machine", OperatorFormat.PickNote(OperatorResult.AlreadyDriving, MinerActivity.Driving, null));
            Assert.AreEqual("Idle", OperatorFormat.PickNote(OperatorResult.Success, MinerActivity.Idle, null));
            StringAssert.Contains("vein job", OperatorFormat.ResultText(OperatorResult.HasVeinJob, "Kim", "Basic Excavator"));
            Assert.AreEqual("6 / 10 · 5 / 10", VeinInfoFormat.LevelsText(6, 10, 5, 10));
        }
    }
}
