using System.Collections.Generic;

namespace GoldMineFrontier.Raid
{
    /// <summary>
    /// Raid numbers (STEP 106 — developer decision, test values to be balanced later): from game day 3, a 20% chance each day, 2 to 3
    /// thieves coming in together from one side outside the guard zone, a warning an hour before, arriving between 06:00 and 22:00,
    /// no raid the day after a raid. A reinforced vault (each upgrade level) makes stealing 5 game minutes longer; a door broken by a
    /// theft lets the next thief steal in 5 minutes until it is repaired for $200. STEP 133 (developer decision): raids grow with the
    /// mine — one more thief (both the fewest and the most) every 7 days, at most 2 more: days 1-7 2 to 3, days 8-14 3 to 4, from
    /// day 15 4 to 5. (습격 수치: 3일 차부터·하루 20%·도둑 2~3명(7일마다 +1, 최대 +2)·1시간 전 경고·06~22시 도착·다음 날 휴식·강화
    /// +5분/단계·망가진 문 5분·수리 $200)
    /// </summary>
    public readonly struct RaidRules
    {
        public RaidRules(int firstDay, int dailyChancePercent, int minThieves, int maxThieves, int warningMinutes, int earliestMinuteOfDay,
            int latestMinuteOfDay, int restDays, int extraStealMinutesPerLevel, int brokenDoorStealMinutes, long repairCost,
            int extraThiefEveryDays = 0, int maxExtraThieves = 0)
        {
            ExtraThiefEveryDays = extraThiefEveryDays;
            MaxExtraThieves = maxExtraThieves;
            FirstDay = firstDay;
            DailyChancePercent = dailyChancePercent;
            MinThieves = minThieves;
            MaxThieves = maxThieves;
            WarningMinutes = warningMinutes;
            EarliestMinuteOfDay = earliestMinuteOfDay;
            LatestMinuteOfDay = latestMinuteOfDay;
            RestDays = restDays;
            ExtraStealMinutesPerLevel = extraStealMinutesPerLevel;
            BrokenDoorStealMinutes = brokenDoorStealMinutes;
            RepairCost = repairCost;
        }

        public static RaidRules Default => new RaidRules(3, 20, 2, 3, 60, 6 * 60, 22 * 60, 1, 5, 5, 200, 7, 2);

        /// <summary>First game day a raid may come.</summary>
        public int FirstDay { get; }

        /// <summary>Chance of a raid each day, percent.</summary>
        public int DailyChancePercent { get; }

        public int MinThieves { get; }

        public int MaxThieves { get; }

        /// <summary>Game minutes between the warning and the thieves arriving.</summary>
        public int WarningMinutes { get; }

        /// <summary>Earliest arrival, minutes after midnight.</summary>
        public int EarliestMinuteOfDay { get; }

        /// <summary>Latest arrival, minutes after midnight.</summary>
        public int LatestMinuteOfDay { get; }

        /// <summary>Days without a raid after a raid day.</summary>
        public int RestDays { get; }

        /// <summary>Extra game minutes of stealing for each vault upgrade level.</summary>
        public int ExtraStealMinutesPerLevel { get; }

        /// <summary>Game minutes of stealing while the vault door is broken.</summary>
        public int BrokenDoorStealMinutes { get; }

        /// <summary>Price of repairing the vault door, dollars.</summary>
        public long RepairCost { get; }

        /// <summary>Every this many days one more thief comes (0 = raids never grow).</summary>
        public int ExtraThiefEveryDays { get; }

        /// <summary>At most this many more thieves than <see cref="MinThieves"/>..<see cref="MaxThieves"/>.</summary>
        public int MaxExtraThieves { get; }

        /// <summary>Thieves a raid on <paramref name="day"/> brings, fewest and most (both grow by the extra thieves).</summary>
        public void ThievesOn(int day, out int fewest, out int most)
        {
            int extra = ExtraThiefEveryDays > 0 && day > 0 ? (day - 1) / ExtraThiefEveryDays : 0;
            if (extra > MaxExtraThieves)
            {
                extra = MaxExtraThieves;
            }
            fewest = MinThieves + extra;
            most = MaxThieves + extra;
        }

        public bool IsValid(List<string> errors)
        {
            int before = errors.Count;
            if (FirstDay < 1) errors.Add("FirstDay must be 1 or more.");
            if (DailyChancePercent < 0 || DailyChancePercent > 100) errors.Add("DailyChancePercent must be 0..100.");
            if (MinThieves < 1 || MaxThieves < MinThieves) errors.Add("Thieves must be 1 or more, max not below min.");
            if (WarningMinutes < 0) errors.Add("WarningMinutes must not be negative.");
            if (EarliestMinuteOfDay < WarningMinutes || LatestMinuteOfDay < EarliestMinuteOfDay || LatestMinuteOfDay >= 24 * 60)
                errors.Add("Arrival window must fit the day after the warning.");
            if (RestDays < 0) errors.Add("RestDays must not be negative.");
            if (ExtraStealMinutesPerLevel < 0 || BrokenDoorStealMinutes < 0) errors.Add("Steal minutes must not be negative.");
            if (RepairCost < 0) errors.Add("RepairCost must not be negative.");
            if (ExtraThiefEveryDays < 0 || MaxExtraThieves < 0) errors.Add("Extra thieves must not be negative.");
            return errors.Count == before;
        }
    }
}
