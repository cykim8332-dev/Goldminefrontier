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
    }
}
