using GoldMineFrontier.Core;
using GoldMineFrontier.Economy;

namespace GoldMineFrontier.UI
{
    /// <summary>
    /// What each <see cref="EffectQuality"/> shows (STEP 124-A): High everything, Low half the bits of a burst and no steady dust, Off
    /// nothing; the Stats button goes High → Low → Off → High. STEP 124-B: the "+$" text of a gold sale shows at every choice, Off included.
    /// (품질별 효과 규칙과 버튼 순서, 판매 글자)
    /// </summary>
    public static class EffectRules
    {
        /// <summary>Whether the steady dust (mining, crusher) shows.</summary>
        public static bool ShowsSteadyDust(EffectQuality quality) => quality == EffectQuality.High;

        /// <summary>Bits in one burst (ore chips, gold sparkle) out of <paramref name="full"/> at High: half (rounded up) at Low, none at Off.</summary>
        public static int BurstCount(int full, EffectQuality quality)
        {
            if (full <= 0)
            {
                return 0;
            }
            switch (quality)
            {
                case EffectQuality.High:
                    return full;
                case EffectQuality.Low:
                    return (full + 1) / 2;
                default:
                    return 0;
            }
        }

        /// <summary>The next choice of the Stats button.</summary>
        public static EffectQuality Next(EffectQuality quality)
        {
            switch (quality)
            {
                case EffectQuality.High:
                    return EffectQuality.Low;
                case EffectQuality.Low:
                    return EffectQuality.Off;
                default:
                    return EffectQuality.High;
            }
        }

        /// <summary>The button text, e.g. "Effects: High".</summary>
        public static string Label(EffectQuality quality) => Loc.F("Effects: {0}", Loc.T(quality.ToString()));

        /// <summary>A stored number back to a choice; anything unknown is High.</summary>
        public static EffectQuality FromStored(int value) =>
            value == (int)EffectQuality.Low ? EffectQuality.Low : value == (int)EffectQuality.Off ? EffectQuality.Off : EffectQuality.High;

        /// <summary>Whether a money change is a gold sale that earned money (STEP 124-B): refunds, wages and buying are not.</summary>
        public static bool IsGoldSale(string reason, long delta) => reason == GoldSale.Reason && delta > 0;

        /// <summary>The floating text of a sale, e.g. "+$1,234".</summary>
        public static string SaleText(long dollars) => Money.FormatChange(dollars);
    }
}
