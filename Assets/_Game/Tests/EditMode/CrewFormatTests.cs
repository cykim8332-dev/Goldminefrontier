using GoldMineFrontier.UI;
using GoldMineFrontier.Workers;
using NUnit.Framework;

namespace GoldMineFrontier.Tests.EditMode
{
    /// <summary>STEP 059: crew screen texts. (광부 목록 화면 글자)</summary>
    public class CrewFormatTests
    {
        [Test]
        public void Texts_ReadAsExpected()
        {
            Assert.AreEqual("Payroll $170 / day", CrewFormat.PayrollText(170));
            Assert.AreEqual("Payroll $0 / day", CrewFormat.PayrollText(0));
            Assert.AreEqual("XP 1,250", CrewFormat.ExperienceText(1250));
            Assert.AreEqual("Mined 12.34 t", CrewFormat.MinedText(12_345), "STEP 067: rounded down");
            Assert.AreEqual("Mined 0.00 t", CrewFormat.MinedText(0));
            Assert.AreEqual("Fatigue 35%", CrewFormat.FatigueText(35));
            Assert.AreEqual("Job: None", CrewFormat.JobText(null));
            Assert.AreEqual("Job: Mining Test Vein A", CrewFormat.JobText("Mining Test Vein A"));
        }

        [Test]
        public void ConfirmAndResult_NameTheWorker()
        {
            Assert.AreEqual("Fire Cora Garrett?\nThe hire cost is not paid back.", CrewFormat.ConfirmText("Cora Garrett", null));
            StringAssert.EndsWith("\nThey will stop: Mining Vein A.", CrewFormat.ConfirmText("Cora Garrett", "Mining Vein A"));
            Assert.AreEqual("Cora Garrett has left the mine.", CrewFormat.ResultText(DismissResult.Success, "Cora Garrett"));
            Assert.AreEqual("That worker is no longer hired.", CrewFormat.ResultText(DismissResult.UnknownWorker, "x"));
            StringAssert.Contains("LinksRemain", CrewFormat.ResultText(DismissResult.LinksRemain, "x"));
        }

        [Test]
        public void PayrollTexts_ReadAsExpected()
        {
            Assert.AreEqual("Payroll $280 / day", CrewFormat.PayrollText(280, 0));
            Assert.AreEqual("Payroll $280 / day  <color=" + CrewFormat.UnpaidColor + ">Owed $120</color>", CrewFormat.PayrollText(280, 120));
            Assert.AreEqual("Next pay in 17h 30m", CrewFormat.NextPayText(390), "06:30 on day 1");
            Assert.AreEqual("Next pay in 1m", CrewFormat.NextPayText(1439));
            Assert.AreEqual("Next pay in 24h 00m", CrewFormat.NextPayText(1440), "right after midnight");
            Assert.AreEqual("Next pay in 23h 59m", CrewFormat.NextPayText(1440 * 3 + 1));
            Assert.AreEqual("", CrewFormat.OwedText(0));
            Assert.AreEqual("Unpaid: $89 owed. Not working until paid.", CrewFormat.OwedText(89));
            Assert.AreEqual("Paid wages $280", CrewFormat.PaidNotice(new PayrollPaidEvent(1, 280, 3, 0, 0)));
            Assert.IsNull(CrewFormat.PaidNotice(new PayrollPaidEvent(1, 0, 0, 0, 0)), "no notice without workers");
            Assert.AreEqual("Not enough money for wages: 1 worker unpaid, $95 owed", CrewFormat.PaidNotice(new PayrollPaidEvent(1, 80, 1, 1, 95)));
            Assert.AreEqual("Not enough money for wages: 2 workers unpaid, $190 owed", CrewFormat.PaidNotice(new PayrollPaidEvent(1, 0, 0, 2, 190)));
        }
    }
}
