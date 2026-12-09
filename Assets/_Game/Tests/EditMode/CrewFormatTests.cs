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
            Assert.AreEqual("Fatigue 35%", CrewFormat.FatigueText(35));
            Assert.AreEqual("Job: Idle", CrewFormat.JobText(null));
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
    }
}
