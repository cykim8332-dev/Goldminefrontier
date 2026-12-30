namespace GoldMineFrontier.UI
{
    /// <summary>
    /// What each <see cref="EffectQuality"/> shows (STEP 124-A): High everything, Low half the bits of a burst and no steady dust, Off
    /// nothing; the Stats button goes High → Low → Off → High. (품질별 효과 규칙과 버튼 순서)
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
        public static string Label(EffectQuality quality) => "Effects: " + quality;

        /// <summary>A stored number back to a choice; anything unknown is High.</summary>
        public static EffectQuality FromStored(int value) =>
            value == (int)EffectQuality.Low ? EffectQuality.Low : value == (int)EffectQuality.Off ? EffectQuality.Off : EffectQuality.High;
    }
}
