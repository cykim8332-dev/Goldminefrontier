using GoldMineFrontier.Core;
using GoldMineFrontier.UI;
using NUnit.Framework;

namespace GoldMineFrontier.Tests.EditMode
{
    /// <summary>
    /// STEP 048: texts of the ore vein info panel (English, amounts rounded down, depleted wins over stopped).
    /// (광맥 정보 창 글자: 영어, 양은 내림, 고갈이 멈춤보다 우선)
    /// </summary>
    public class VeinInfoFormatTests
    {
        [Test]
        public void Amounts_AreMetric_AndRoundedDown()
        {
            Assert.AreEqual("798.75 / 800.00 t", VeinInfoFormat.RemainingText(798_750, 800_000));
            Assert.AreEqual("0.00 / 500.00 t", VeinInfoFormat.RemainingText(0, 500_000));
            Assert.AreEqual("0.99 / 1.00 t", VeinInfoFormat.RemainingText(999, 1_000), "999 kg shows 0.99 t (down)");
            Assert.AreEqual("1,250.00 t", VeinInfoFormat.ProducedText(1_250_000));
            Assert.AreEqual("0.00 t", VeinInfoFormat.ProducedText(9));
        }

        [Test]
        public void Grade_Levels_AndWorkers()
        {
            Assert.IsTrue(OreGrade.TryFromGramsPerTonne(4.5, out OreGrade grade));
            Assert.AreEqual("4.5 g/t", VeinInfoFormat.GradeText(grade));
            Assert.AreEqual("3 / 10", VeinInfoFormat.LevelText(3, 10));
            Assert.AreEqual("1 / 3", VeinInfoFormat.WorkersText(1, 3));
        }

        [Test]
        public void Status_AndButton()
        {
            Assert.AreEqual("Mining", VeinInfoFormat.StatusText(false, false));
            Assert.AreEqual("Stopped", VeinInfoFormat.StatusText(true, false));
            Assert.AreEqual("Depleted", VeinInfoFormat.StatusText(false, true));
            Assert.AreEqual("Depleted", VeinInfoFormat.StatusText(true, true), "depleted wins");
            Assert.AreEqual("Stop", VeinInfoFormat.StopButtonText(false));
            Assert.AreEqual("Resume", VeinInfoFormat.StopButtonText(true));
        }
    }
}
