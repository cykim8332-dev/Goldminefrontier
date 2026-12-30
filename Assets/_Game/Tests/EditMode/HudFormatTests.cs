using GoldMineFrontier.UI;
using NUnit.Framework;
using UnityEngine;

namespace GoldMineFrontier.Tests.EditMode
{
    /// <summary>
    /// STEP 044: HUD texts (money, time, gold, ore amount / capacity, speed) and safe-area math (KI-003).
    /// (HUD 글자와 안전 영역 계산)
    /// </summary>
    public class HudFormatTests
    {
        [Test]
        public void Texts_UseTheCentralFormats()
        {
            Assert.AreEqual("$10,000", HudFormat.MoneyText(10_000));
            Assert.AreEqual("Day 1 06:00", HudFormat.TimeText(6 * 60));
            Assert.AreEqual("Day 3 07:05", HudFormat.TimeText(2 * 1440 + 7 * 60 + 5));
            Assert.AreEqual("Gold 0.00 g", HudFormat.GoldText(0));
            Assert.AreEqual("Gold 1,234.56 g", HudFormat.GoldText(1_234_567));
        }

        [Test]
        public void TodayGold_ShowsGoldMadeSinceMidnight()
        {
            // STEP 121: production in the top bar
            Assert.AreEqual("+0.00 g today", HudFormat.TodayGoldText(0));
            Assert.AreEqual("+12.30 g today", HudFormat.TodayGoldText(12_300));
            Assert.AreEqual("+1,234.56 g today", HudFormat.TodayGoldText(1_234_567));
        }

        [Test]
        public void Ore_ShowsAmountOverCapacity_RoundedDown()
        {
            Assert.AreEqual("Ore 0.00 / 200 t", HudFormat.OreText(0, 200_000));
            Assert.AreEqual("Ore 12.34 / 200 t", HudFormat.OreText(12_349, 200_000));
            Assert.AreEqual("Ore 1,999.99 / 2,000 t", HudFormat.OreText(1_999_999, 2_000_000));
            Assert.AreEqual("Ore 5.00 / 12.5 t", HudFormat.OreText(5_000, 12_500));
            Assert.AreEqual("Ore 0.00 / 0 t", HudFormat.OreText(0, 0));
        }

        [Test]
        public void SpeedLabels()
        {
            Assert.AreEqual("1x", HudFormat.SpeedText(1f));
            Assert.AreEqual("3x", HudFormat.SpeedText(3f));
            Assert.AreEqual("1.5x", HudFormat.SpeedText(1.5f));
            Assert.AreEqual("II", HudFormat.PauseLabel);
        }

        [Test]
        public void SafeArea_BecomesAnchors_ClampedToScreen()
        {
            // 2400 x 1080 phone with a 100 px camera hole on the left in landscape
            Assert.IsTrue(SafeAreaFitter.ComputeAnchors(new Rect(100, 0, 2300, 1080), new Vector2Int(2400, 1080), out Vector2 min, out Vector2 max));
            Assert.AreEqual(100f / 2400f, min.x, 1e-6);
            Assert.AreEqual(0f, min.y, 1e-6);
            Assert.AreEqual(1f, max.x, 1e-6);
            Assert.AreEqual(1f, max.y, 1e-6);

            Assert.IsTrue(SafeAreaFitter.ComputeAnchors(new Rect(-10, -10, 3000, 2000), new Vector2Int(2400, 1080), out min, out max));
            Assert.AreEqual(Vector2.zero, min);
            Assert.AreEqual(Vector2.one, max);

            Assert.IsFalse(SafeAreaFitter.ComputeAnchors(new Rect(0, 0, 0, 0), new Vector2Int(2400, 1080), out _, out _));
            Assert.IsFalse(SafeAreaFitter.ComputeAnchors(new Rect(0, 0, 10, 10), Vector2Int.zero, out _, out _));
        }
    }
}
