using System;
using System.Globalization;

namespace GoldMineFrontier.Core
{
    /// <summary>
    /// Units, precision and rounding for every resource (STEP 041). Like money, amounts are WHOLE numbers (long)
    /// in a small base unit, so adding and moving never drifts:
    /// ore = kilograms, gold = milligrams, fuel = milliliters. Screen units are metric (developer decision):
    /// tonnes "12.35 t", grams "1,234.56 g", liters "12.3 L" — each is 1000 base units.
    /// Rounding: anything that CREATES or PAYS OUT resources rounds DOWN (resources are never duplicated);
    /// only designer numbers from settings cards are converted to the nearest base unit.
    /// Lives in Core because Data, Economy, Mining, Processing, Vehicles and UI all use it.
    /// (자원 단위 규칙: 내부는 정수(kg·mg·mL), 화면은 t·g·L, 생산·지급은 내림, 설정값 변환만 반올림)
    /// </summary>
    public static class ResourceUnits
    {
        /// <summary>Base units in one display unit (kg per t, mg per g, mL per L).</summary>
        public const long BasePerDisplayUnit = 1000;

        /// <summary>
        /// Largest amount of one resource in one place: 10^15 base units (a trillion tonnes of ore, a trillion grams of gold).
        /// Far below the long limit, so adding two allowed amounts never overflows.
        /// </summary>
        public const long MaxAmount = 1_000_000_000_000_000;

        private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

        /// <summary>Key used in events and save files ("ore", "crushed_ore", "gold", "fuel"). Never change.</summary>
        public static string Key(ResourceType type)
        {
            switch (type)
            {
                case ResourceType.RawOre: return "ore";
                case ResourceType.CrushedOre: return "crushed_ore";
                case ResourceType.Gold: return "gold";
                case ResourceType.Fuel: return "fuel";
                default: return "none";
            }
        }

        /// <summary>Base (stored) unit name: "kg", "mg", "mL".</summary>
        public static string BaseUnit(ResourceType type)
        {
            switch (type)
            {
                case ResourceType.RawOre:
                case ResourceType.CrushedOre: return "kg";
                case ResourceType.Gold: return "mg";
                case ResourceType.Fuel: return "mL";
                default: throw new ArgumentException("No unit for " + type + ".", nameof(type));
            }
        }

        /// <summary>Screen unit name: "t", "g", "L".</summary>
        public static string DisplayUnit(ResourceType type)
        {
            switch (type)
            {
                case ResourceType.RawOre:
                case ResourceType.CrushedOre: return "t";
                case ResourceType.Gold: return "g";
                case ResourceType.Fuel: return "L";
                default: throw new ArgumentException("No unit for " + type + ".", nameof(type));
            }
        }

        /// <summary>Decimals shown on screen: tonnes 2 (10 kg), grams 2 (10 mg), liters 1 (100 mL).</summary>
        public static int DisplayDecimals(ResourceType type) => type == ResourceType.Fuel ? 1 : 2;

        /// <summary>True for 0 to <see cref="MaxAmount"/>.</summary>
        public static bool IsValidAmount(long amount) => amount >= 0 && amount <= MaxAmount;

        /// <summary>
        /// Settings-card number in display units (e.g. 800.5 t) → base units, NEAREST (800,500 kg).
        /// False for negative, NaN, infinite or too-large values.
        /// </summary>
        public static bool TryFromDisplayNearest(double displayValue, out long baseAmount)
        {
            return TryConvert(displayValue, true, out baseAmount);
        }

        /// <summary>Calculated quantity in display units → base units, rounded DOWN (never creates resources).</summary>
        public static bool TryFromDisplayDown(double displayValue, out long baseAmount)
        {
            return TryConvert(displayValue, false, out baseAmount);
        }

        /// <summary>Base units → display units (for calculations and charts, not for storing).</summary>
        public static double ToDisplay(long baseAmount) => (double)baseAmount / BasePerDisplayUnit;

        /// <summary>a + b within <see cref="MaxAmount"/>. False (result 0) otherwise.</summary>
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

        /// <summary>a − b, never below 0. False (result 0) otherwise.</summary>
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

        /// <summary>
        /// Screen text rounded DOWN to the shown decimals: "12.35 t", "1,234.56 g", "12.3 L"
        /// (English digits and commas on every device).
        /// </summary>
        public static string Format(ResourceType type, long baseAmount)
        {
            int decimals = DisplayDecimals(type);
            long step = decimals == 2 ? 10 : 100; // base units per last shown digit
            decimal shown = Math.Floor((decimal)baseAmount / step) * step / BasePerDisplayUnit;
            string pattern = decimals == 2 ? "#,0.00" : "#,0.0";
            return shown.ToString(pattern, Invariant) + " " + DisplayUnit(type);
        }

        private static bool TryConvert(double displayValue, bool nearest, out long baseAmount)
        {
            baseAmount = 0;
            if (double.IsNaN(displayValue) || double.IsInfinity(displayValue) || displayValue < 0)
            {
                return false;
            }
            decimal exact;
            try
            {
                exact = (decimal)displayValue * BasePerDisplayUnit;
            }
            catch (OverflowException)
            {
                return false;
            }
            decimal rounded = nearest ? decimal.Round(exact, MidpointRounding.AwayFromZero) : decimal.Floor(exact);
            if (rounded > MaxAmount)
            {
                return false;
            }
            baseAmount = (long)rounded;
            return true;
        }
    }
}
