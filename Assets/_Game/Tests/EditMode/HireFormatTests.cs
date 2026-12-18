using GoldMineFrontier.UI;
using GoldMineFrontier.Workers;
using NUnit.Framework;
using UnityEngine;

namespace GoldMineFrontier.Tests.EditMode
{
    /// <summary>STEP 058: hiring screen texts and placeholder colors. (채용 화면 글자·임시 색)</summary>
    public class HireFormatTests
    {
        private static float Luminance(Color c) => 0.2126f * c.linear.r + 0.7152f * c.linear.g + 0.0722f * c.linear.b;

        [Test]
        public void Texts()
        {
            Assert.AreEqual("Workers 2 / 8", HireFormat.WorkerCountText(2, 8));
            Assert.AreEqual("Mining 93%", HireFormat.MiningText(935), "rounded down");
            Assert.AreEqual("Mining 150%", HireFormat.MiningText(1500));
            Assert.AreEqual("$85 / day", HireFormat.SalaryText(85));
            Assert.AreEqual("Hire $1,200", HireFormat.HireButtonText(HireResult.Success, 1200));
            Assert.AreEqual("Need $300", HireFormat.HireButtonText(HireResult.InsufficientFunds, 300));
            Assert.AreEqual("Roster full", HireFormat.HireButtonText(HireResult.RosterFull, 300));
            Assert.AreEqual("Unavailable", HireFormat.HireButtonText(HireResult.CandidateNotAvailable, 300));
            Assert.AreEqual("Hired Gus Brooks!", HireFormat.ResultText(HireResult.Success, "Gus Brooks"));
            Assert.AreEqual("Not enough money.", HireFormat.ResultText(HireResult.InsufficientFunds, "Gus Brooks"));
        }

        [Test]
        public void NextList_CountsDownToTheRefreshMidnight()
        {
            // Next list on day 2 = minute 1440.
            Assert.AreEqual("New list in 18h 00m", HireFormat.NextListText(2, 360), "day 1 06:00");
            Assert.AreEqual("New list in 5h 07m", HireFormat.NextListText(2, 1440 - 307));
            Assert.AreEqual("New list in 45m", HireFormat.NextListText(2, 1440 - 45));
            Assert.AreEqual("New list soon", HireFormat.NextListText(2, 1440));
        }

        [Test]
        public void Initials_Bars_AndColors()
        {
            Assert.AreEqual("GB", HireFormat.Initials("Gus Brooks"));
            Assert.AreEqual("MO", HireFormat.Initials("Mary-Ann O'Neil"));
            Assert.AreEqual("J", HireFormat.Initials("Jack"));
            Assert.AreEqual("?", HireFormat.Initials(" "));
            Assert.AreEqual(0f, HireFormat.StatFill(0));
            Assert.AreEqual(0.39f, HireFormat.StatFill(39), 0.0001f);
            Assert.AreEqual(1f, HireFormat.StatFill(100));
            string[] keys = { "worker.rookie", "worker.strong", "worker.enduring", "worker.veteran", "worker.technician" };
            for (int i = 0; i < keys.Length; i++)
            {
                for (int j = i + 1; j < keys.Length; j++)
                {
                    Assert.AreNotEqual(HireFormat.TypeColor(keys[i]), HireFormat.TypeColor(keys[j]), "each type has its own color");
                }
            }
            Assert.AreEqual(new Color(0.55f, 0.55f, 0.55f, 1f), HireFormat.TypeColor("worker.ghost"));
            foreach (string key in keys)
            {
                Assert.Greater(Luminance(HireFormat.TypeTextColor(key)) + 0.05f, 4.5f * (Luminance(new Color(0.16f, 0.17f, 0.19f)) + 0.05f), key + " can be read on a dark window");
            }
        }
    }
}
