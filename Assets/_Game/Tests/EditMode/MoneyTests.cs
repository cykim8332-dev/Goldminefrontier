using System.Collections.Generic;
using GoldMineFrontier.Core;
using GoldMineFrontier.Data;
using NUnit.Framework;
using UnityEditor;

namespace GoldMineFrontier.Tests.EditMode
{
    /// <summary>
    /// STEP 039: money unit ($1 whole numbers), limits, overflow-free math, rounding down, screen text, starting money.
    /// (돈 단위·한계·넘침 없는 계산·내림·표시·시작 자금)
    /// </summary>
    public class MoneyTests
    {
        [Test]
        public void Limit_IsJustUnderOneTrillion_AndSafeFromOverflow()
        {
            Assert.AreEqual(999_999_999_999L, Money.MaxAmount);
            Assert.Less(Money.MaxAmount * 2, long.MaxValue / 1000, "two allowed amounts can never overflow a long");
            Assert.IsTrue(Money.IsValidAmount(0));
            Assert.IsTrue(Money.IsValidAmount(Money.MaxAmount));
            Assert.IsFalse(Money.IsValidAmount(-1));
            Assert.IsFalse(Money.IsValidAmount(Money.MaxAmount + 1));
        }

        [Test]
        public void Add_StaysWithinLimit()
        {
            Assert.IsTrue(Money.TryAdd(10_000, 2_500, out long sum));
            Assert.AreEqual(12_500, sum);
            Assert.IsTrue(Money.TryAdd(Money.MaxAmount - 1, 1, out sum));
            Assert.AreEqual(Money.MaxAmount, sum);
            Assert.IsFalse(Money.TryAdd(Money.MaxAmount, 1, out sum), "cannot pass the limit");
            Assert.AreEqual(0, sum);
            Assert.IsFalse(Money.TryAdd(long.MaxValue, 1, out _), "no overflow");
            Assert.IsFalse(Money.TryAdd(-5, 10, out _), "negative amounts are not money");
        }

        [Test]
        public void Subtract_NeverGoesNegative()
        {
            Assert.IsTrue(Money.TrySubtract(10_000, 10_000, out long left));
            Assert.AreEqual(0, left);
            Assert.IsFalse(Money.TrySubtract(100, 101, out left), "cannot spend more than you have");
            Assert.AreEqual(0, left);
            Assert.IsFalse(Money.TrySubtract(100, -50, out _));
        }

        [Test]
        public void Multiply_PricesTimesCount_WithLimit()
        {
            Assert.IsTrue(Money.TryMultiply(120, 3, out long wages));
            Assert.AreEqual(360, wages);
            Assert.IsTrue(Money.TryMultiply(5_000, 0, out long none));
            Assert.AreEqual(0, none);
            Assert.IsFalse(Money.TryMultiply(Money.MaxAmount, 2, out _));
            Assert.IsFalse(Money.TryMultiply(10, -1, out _));
            Assert.IsFalse(Money.TryMultiply(long.MaxValue, long.MaxValue, out _));
        }

        [Test]
        public void ValueOf_RoundsDown_WithExactMath()
        {
            Assert.IsTrue(Money.TryValueOf(12.75, 60, out long sale));
            Assert.AreEqual(765, sale);
            Assert.IsTrue(Money.TryValueOf(2.675, 60, out sale));
            Assert.AreEqual(160, sale, "160.5 is paid as $160 (rounded down)");
            Assert.IsTrue(Money.TryValueOf(1.15, 100, out sale));
            Assert.AreEqual(115, sale, "plain double math would give 114.999… → $114; decimal gives exactly $115");
            Assert.IsTrue(Money.TryValueOf(0.0, 60, out sale));
            Assert.AreEqual(0, sale);

            Assert.IsFalse(Money.TryValueOf(-1, 60, out _));
            Assert.IsFalse(Money.TryValueOf(double.NaN, 60, out _));
            Assert.IsFalse(Money.TryValueOf(double.PositiveInfinity, 60, out _));
            Assert.IsFalse(Money.TryValueOf(1e30, 60, out _), "too large is refused, not wrapped");
            Assert.IsFalse(Money.TryValueOf(1, -60, out _));
        }

        [Test]
        public void ValueOf_SellingInPieces_NeverPaysMoreThanSellingAtOnce()
        {
            Money.TryValueOf(10.0, 63, out long atOnce);
            long pieces = 0;
            for (int i = 0; i < 30; i++)
            {
                Money.TryValueOf(1.0 / 3.0, 63, out long piece); // 30 pieces of 1/3 g = 10 g
                pieces += piece;
            }
            Assert.LessOrEqual(pieces, atOnce, "rounding down cannot create money");
        }

        [Test]
        public void Format_ShowsDollarsWithCommas()
        {
            Assert.AreEqual("$0", Money.Format(0));
            Assert.AreEqual("$10,000", Money.Format(10_000));
            Assert.AreEqual("$999,999,999,999", Money.Format(Money.MaxAmount));
            Assert.AreEqual("-$1,200", Money.Format(-1_200));
            Assert.AreEqual("+$500", Money.FormatChange(500));
            Assert.AreEqual("-$200", Money.FormatChange(-200));
            Assert.AreEqual("$0", Money.FormatChange(0));
        }

        [Test]
        public void Format_IgnoresDeviceLanguage()
        {
            System.Globalization.CultureInfo old = System.Threading.Thread.CurrentThread.CurrentCulture;
            try
            {
                System.Threading.Thread.CurrentThread.CurrentCulture = new System.Globalization.CultureInfo("de-DE"); // uses 10.000
                Assert.AreEqual("$10,000", Money.Format(10_000));
                Assert.AreEqual("$123.4K", Money.FormatCompact(123_456));
            }
            finally
            {
                System.Threading.Thread.CurrentThread.CurrentCulture = old;
            }
        }

        [Test]
        public void FormatCompact_ShortensLargeAmounts_RoundingDown()
        {
            Assert.AreEqual("$99,999", Money.FormatCompact(99_999));
            Assert.AreEqual("$100.0K", Money.FormatCompact(100_000));
            Assert.AreEqual("$123.4K", Money.FormatCompact(123_499));
            Assert.AreEqual("$999.9K", Money.FormatCompact(999_999), "never rounds up to $1.0M");
            Assert.AreEqual("$12.3M", Money.FormatCompact(12_399_999));
            Assert.AreEqual("$1.2B", Money.FormatCompact(1_299_999_999));
            Assert.AreEqual("$999.9B", Money.FormatCompact(Money.MaxAmount));
            Assert.AreEqual("-$2.5M", Money.FormatCompact(-2_500_000));
            Assert.AreEqual("$9223372.0T", Money.FormatCompact(long.MaxValue), "out-of-range values still format");
            Assert.DoesNotThrow(() => Money.FormatCompact(long.MinValue));
        }

        [Test]
        public void StartingMoney_IsTenThousandDollars_InTheDefaultEconomy()
        {
            var economy = AssetDatabase.LoadAssetAtPath<EconomyDefinition>("Assets/_Game/Data/Configs/Economy/Economy_Default.asset");
            Assert.IsNotNull(economy);
            Assert.AreEqual(10_000, economy.StartingMoney, "developer decision STEP 039");
            Assert.AreEqual("$10,000", Money.Format(economy.StartingMoney));
            Assert.LessOrEqual(economy.MaxMoney, Money.MaxAmount);
            Assert.IsEmpty(economy.Validate());
        }

        [Test]
        public void Definitions_RejectMoneyAboveTheLimit()
        {
            var errors = new List<string>();
            DefinitionChecks.MoneyAmount(errors, "Price", Money.MaxAmount + 1);
            DefinitionChecks.MoneyAmount(errors, "Price", -1);
            DefinitionChecks.MoneyAmount(errors, "Price", 5_000);
            Assert.AreEqual(2, errors.Count);
            StringAssert.Contains("$999,999,999,999", errors[0]);
        }
    }
}
