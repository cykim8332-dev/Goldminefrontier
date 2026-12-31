using System;
using System.Globalization;
using GoldMineFrontier.Core;

namespace GoldMineFrontier.UI
{
    /// <summary>
    /// Texts shown in the top HUD (STEP 044). English first (GAME_DESIGN: English default, Korean localization later).
    /// Pure functions so they can be tested without a scene. Amounts are always rounded DOWN (never show more than you have).
    /// (HUD 글자 만들기: 자금·날짜·금·광석·배속. 항상 내림)
    /// </summary>
    public static class HudFormat
    {
        private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

        /// <summary>"$10,000".</summary>
        public static string MoneyText(long dollars) => Money.Format(dollars);

        /// <summary>"Day 1 06:00".</summary>
        public static string TimeText(long totalMinutes)
        {
            // STEP 126-B: "11일차 05:23" in Korean
            return Loc.F("Day {0} {1:00}:{2:00}", GameClock.DayOf(totalMinutes), GameClock.HourOf(totalMinutes), GameClock.MinuteOf(totalMinutes));
        }

        /// <summary>"Gold 1,234.56 g".</summary>
        public static string GoldText(long goldMilligrams) => Loc.T("Gold") + " " + ResourceUnits.Format(ResourceType.Gold, goldMilligrams);

        /// <summary>"+12.30 g today" — gold the plant put in the vault since midnight (STEP 121 production in the top bar).</summary>
        public static string TodayGoldText(long goldMilligrams)
        {
            return Loc.F("+{0} today", ResourceUnits.Format(ResourceType.Gold, goldMilligrams));
        }

        /// <summary>
        /// "Ore 12.35 / 200 t" — raw ore in all storages and their total capacity (developer decision).
        /// Capacity drops trailing zeros ("200", "12.5").
        /// </summary>
        public static string OreText(long oreKilograms, long capacityKilograms)
        {
            decimal amount = Math.Floor(oreKilograms / 10m) / 100m;        // 10 kg steps, rounded down
            decimal capacity = Math.Floor(capacityKilograms / 10m) / 100m;
            return Loc.T("Ore") + " " + amount.ToString("#,0.00", Invariant) + " / " + capacity.ToString("#,0.##", Invariant) + " t";
        }

        /// <summary>Speed button label: "1x", "2x", "1.5x".</summary>
        public static string SpeedText(float speed) => speed.ToString("0.##", Invariant) + "x";

        /// <summary>Pause button label (the button lights up while paused).</summary>
        public const string PauseLabel = "II";
    }
}
