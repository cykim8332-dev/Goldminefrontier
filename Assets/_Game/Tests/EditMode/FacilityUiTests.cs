using GoldMineFrontier.Raid;
using GoldMineFrontier.UI;
using NUnit.Framework;

namespace GoldMineFrontier.Tests.EditMode
{
    /// <summary>
    /// STEP 123-B: the storage bar colours (green below 80%, yellow from 80%, red when full), the guard health bar colours (green from
    /// 60%, yellow from 30%, red below 30%) and fill, and the raid result's coloured numbers (only numbers above zero are coloured,
    /// and the words stay the same).
    /// (저장 막대 색 경계, 경비 체력 막대 색·채움, 습격 결과 숫자 색)
    /// </summary>
    public class FacilityUiTests
    {
        [Test]
        public void StorageColour_ChangesAt80PercentAndFull()
        {
            Assert.AreEqual(UiColorRole.Money, StorageFormat.Color(0, 100), "empty: green");
            Assert.AreEqual(UiColorRole.Money, StorageFormat.Color(79, 100), "79%: green");
            Assert.AreEqual(UiColorRole.Gold, StorageFormat.Color(80, 100), "80%: yellow");
            Assert.AreEqual(UiColorRole.Gold, StorageFormat.Color(99, 100), "99%: yellow");
            Assert.AreEqual(UiColorRole.Danger, StorageFormat.Color(100, 100), "full: red");
            Assert.AreEqual(UiColorRole.Gold, StorageFormat.Color(4_990_000, 5_000_000), "99.8% is not full yet");
            Assert.AreEqual(UiColorRole.Danger, StorageFormat.Color(0, 0), "no room at all: red");
        }

        [Test]
        public void HealthColour_ChangesAt30And60Percent()
        {
            Assert.AreEqual(UiColorRole.Danger, GuardFormat.HealthColor(0, 100));
            Assert.AreEqual(UiColorRole.Danger, GuardFormat.HealthColor(29, 100), "29%: red");
            Assert.AreEqual(UiColorRole.Gold, GuardFormat.HealthColor(30, 100), "30%: yellow");
            Assert.AreEqual(UiColorRole.Gold, GuardFormat.HealthColor(59, 100), "59%: yellow");
            Assert.AreEqual(UiColorRole.Money, GuardFormat.HealthColor(60, 100), "60%: green");
            Assert.AreEqual(UiColorRole.Money, GuardFormat.HealthColor(100, 100));
            Assert.AreEqual(UiColorRole.Danger, GuardFormat.HealthColor(0, 0), "no fighter: red");
        }

        [Test]
        public void HealthFill_IsTheShareLeft()
        {
            Assert.AreEqual(1f, GuardFormat.HealthFill(100, 100), 1e-6f);
            Assert.AreEqual(0.45f, GuardFormat.HealthFill(45, 100), 1e-6f);
            Assert.AreEqual(0f, GuardFormat.HealthFill(0, 0), 1e-6f);
        }

        [Test]
        public void RaidResult_ColoursOnlyNumbersAboveZero_WordsUnchanged()
        {
            var lost = new RaidSummary(3, RaidSide.West, 3, 2, 1, 100_000, 50_000, 50_000);
            string body = RaidFormat.ResultBody(lost, "#00FF00", "#FF0000");
            StringAssert.Contains("<color=#00FF00>2 caught</color>", body);
            StringAssert.Contains("<color=#FF0000>1 got away</color>", body);
            StringAssert.Contains("Lost: <color=#FF0000>", body);
            StringAssert.Contains("Recovered: <color=#00FF00>", body);
            Assert.AreEqual(RaidFormat.ResultBody(lost),
                System.Text.RegularExpressions.Regex.Replace(body, "<[^>]+>", ""), "same words as before");

            var clean = new RaidSummary(3, RaidSide.West, 2, 2, 0, 0, 0, 0);
            body = RaidFormat.ResultBody(clean, "#00FF00", "#FF0000");
            StringAssert.Contains("<color=#00FF00>2 caught</color>", body);
            Assert.IsFalse(body.Contains("#FF0000"), "nothing lost: nothing red");
            Assert.AreEqual(RaidFormat.ResultBody(clean), System.Text.RegularExpressions.Regex.Replace(body, "<[^>]+>", ""));
        }
    }
}
