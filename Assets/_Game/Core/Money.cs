using System;
using System.Globalization;

namespace GoldMineFrontier.Core
{
    /// <summary>
    /// Money rules for the whole game (STEP 039). Developer decision: the smallest unit is one US dollar,
    /// stored as a whole number (long). No decimal money anywhere, so there are no rounding drifts
    /// (0.1 + 0.2 problems). Settings cards (Data) hold prices as whole dollars; the Wallet (Economy, STEP 040)
    /// keeps the balance between 0 and <see cref="MaxAmount"/>; the UI shows money with <see cref="Format"/>.
    /// Lives in Core because Data, Economy, domains and UI all need the same rules.
    /// (돈 규칙: 최소 단위 1달러 정수, 최대 금액, 넘침 없는 더하기·빼기·곱하기, 금 판매 금액 내림, 화면 표시)
    /// </summary>
    public static class Money
    {
        /// <summary>Currency sign shown before amounts.</summary>
        public const string Symbol = "$";

        /// <summary>
        /// Largest amount the game allows: $999,999,999,999 (just under one trillion).
        /// Far below the long limit, so adding two allowed amounts can never overflow.
        /// </summary>
        public const long MaxAmount = 999_999_999_999;

        private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

        /// <summary>True for 0 to <see cref="MaxAmount"/> (a balance or a price).</summary>
        public static bool IsValidAmount(long amount) => amount >= 0 && amount <= MaxAmount;

        /// <summary>a + b. False (result 0) if either is not a valid amount or the sum would pass <see cref="MaxAmount"/>.</summary>
        public static bool TryAdd(long a, long b, out long result)
        {
            result = 0;
            if (!IsValidAmount(a) || !IsValidAmount(b) || a > MaxAmount - b)
            {
                return false;
            }
            result = a + b;
            return true;
        }

        /// <summary>a − b. False (result 0) if either is not a valid amount or the result would be negative.</summary>
        public static bool TrySubtract(long a, long b, out long result)
        {
            result = 0;
            if (!IsValidAmount(a) || !IsValidAmount(b) || b > a)
            {
                return false;
            }
            result = a - b;
            return true;
        }

        /// <summary>Unit price × count (e.g. 3 workers × daily wage). False if the total would pass <see cref="MaxAmount"/>.</summary>
        public static bool TryMultiply(long unitPrice, long count, out long result)
        {
            result = 0;
            if (!IsValidAmount(unitPrice) || count < 0)
            {
                return false;
            }
            if (count != 0 && unitPrice > MaxAmount / count)
            {
                return false;
            }
            result = unitPrice * count;
            return true;
        }

        /// <summary>
        /// Value of a quantity at a price per unit, rounded DOWN to whole dollars (e.g. 12.75 g of gold × $60/g = $765).
        /// Uses exact decimal math (no 114.9999 errors). The unsold fraction of a dollar is simply not paid,
        /// so selling in pieces never creates money. False for negative, NaN, infinite or too-large values.
        /// </summary>
        public static bool TryValueOf(double quantity, long pricePerUnit, out long result)
        {
            result = 0;
            if (double.IsNaN(quantity) || double.IsInfinity(quantity) || quantity < 0 || !IsValidAmount(pricePerUnit))
            {
                return false;
            }
            decimal exact;
            try
            {
                exact = (decimal)quantity * pricePerUnit;
            }
            catch (OverflowException)
            {
                return false;
            }
            decimal floored = decimal.Floor(exact);
            if (floored > MaxAmount)
            {
                return false;
            }
            result = (long)floored;
            return true;
        }

        /// <summary>Screen text: "$12,345", "-$1,200" for negative values (always English digits and commas).</summary>
        public static string Format(long amount)
        {
            string digits = Math.Abs((decimal)amount).ToString("#,0", Invariant);
            return (amount < 0 ? "-" : "") + Symbol + digits;
        }

        /// <summary>Change text with a sign: "+$500", "-$200", "$0".</summary>
        public static string FormatChange(long delta)
        {
            return delta > 0 ? "+" + Format(delta) : Format(delta);
        }

        /// <summary>
        /// Short text for tight places such as the mobile HUD: full up to $99,999, then "$123.4K", "$12.3M", "$1.2B".
        /// Always rounds DOWN, so the player never sees more money than they have.
        /// </summary>
        public static string FormatCompact(long amount)
        {
            long abs = amount == long.MinValue ? long.MaxValue : Math.Abs(amount);
            if (abs < 100_000)
            {
                return Format(amount);
            }
            string sign = amount < 0 ? "-" : "";
            if (abs >= 1_000_000_000_000)
            {
                return sign + Symbol + Truncate(abs, 1_000_000_000_000) + "T"; // only for values outside the game limit
            }
            if (abs >= 1_000_000_000)
            {
                return sign + Symbol + Truncate(abs, 1_000_000_000) + "B";
            }
            if (abs >= 1_000_000)
            {
                return sign + Symbol + Truncate(abs, 1_000_000) + "M";
            }
            return sign + Symbol + Truncate(abs, 1_000) + "K";
        }

        // abs / unit with one decimal, rounded down: 123_456 / 1000 → "123.4".
        private static string Truncate(long abs, long unit)
        {
            long tenths = abs / (unit / 10);
            return (tenths / 10).ToString(Invariant) + "." + (tenths % 10).ToString(Invariant);
        }
    }
}
