using GoldMineFrontier.Economy;
using GoldMineFrontier.UI;
using NUnit.Framework;

namespace GoldMineFrontier.Tests.EditMode
{
    /// <summary>
    /// STEP 124-B: the "+$" text of a gold sale (its words, only for a sale that earned money, never for a refund, wage or purchase) and how
    /// the floating text fades (solid, then gone). (판매 글자 규칙, 떠오르는 글자 사라짐)
    /// </summary>
    public class ActionEffectsTests
    {
        [Test]
        public void SaleText_IsPlusDollars_WithCommas()
        {
            Assert.AreEqual("+$1,234", EffectRules.SaleText(1234));
            Assert.AreEqual("+$5", EffectRules.SaleText(5));
            Assert.AreEqual("+$1,000,000", EffectRules.SaleText(1_000_000));
        }

        [Test]
        public void OnlyAGoldSaleThatEarns_ShowsTheText()
        {
            Assert.IsTrue(EffectRules.IsGoldSale(GoldSale.Reason, 600));
            Assert.IsFalse(EffectRules.IsGoldSale(GoldSale.Reason, 0), "nothing earned");
            Assert.IsFalse(EffectRules.IsGoldSale(GoldSale.RefundReason, 600), "a refund is not a sale");
            Assert.IsFalse(EffectRules.IsGoldSale("wage", -50));
            Assert.IsFalse(EffectRules.IsGoldSale("purchase.equipment", -3000));
            Assert.IsFalse(EffectRules.IsGoldSale(null, 600));
        }

        [Test]
        public void FloatingText_StaysSolid_ThenFadesToNothing()
        {
            Assert.AreEqual(1f, FloatingText.AlphaAt(0f));
            Assert.AreEqual(1f, FloatingText.AlphaAt(FloatingText.SolidPart));
            Assert.AreEqual(0.5f, FloatingText.AlphaAt(0.8f), 0.001f);
            Assert.AreEqual(0f, FloatingText.AlphaAt(1f));
            Assert.AreEqual(0f, FloatingText.AlphaAt(2f), "never below nothing");
            Assert.Greater(FloatingText.Seconds, 0.5f, "long enough to read");
        }

        [Test]
        public void NewBursts_FollowTheQuality()
        {
            Assert.AreEqual(25, EffectRules.BurstCount(25, EffectQuality.High), "building dust");
            Assert.AreEqual(13, EffectRules.BurstCount(25, EffectQuality.Low));
            Assert.AreEqual(0, EffectRules.BurstCount(25, EffectQuality.Off));
            Assert.AreEqual(4, EffectRules.BurstCount(8, EffectQuality.Low), "hit spark");
            Assert.AreEqual(5, EffectRules.BurstCount(10, EffectQuality.Low), "falling dust");
        }
    }
}
