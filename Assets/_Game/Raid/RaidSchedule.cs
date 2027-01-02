using System;
using System.Collections.Generic;
using GoldMineFrontier.Core;

namespace GoldMineFrontier.Raid
{
    /// <summary>
    /// Decides the raids (STEP 106) without any Unity body, so it can be tested: at each midnight <see cref="TryPlanDay"/> rolls the
    /// day's chance — none before <see cref="RaidRules.FirstDay"/>, none on the rest days after a raid day — and picks the arrival
    /// time, the side and the number of thieves. <see cref="PlanNow"/> makes a raid at once (development button). One raid a day.
    /// (습격 일정 판단: 하루 한 번 확률·3일 차부터·다음 날 휴식·도착 시각·방향·도둑 수)
    /// </summary>
    public sealed class RaidSchedule
    {
        private readonly GameRandom _random;

        public RaidSchedule(RaidRules rules, GameRandom random)
        {
            var errors = new List<string>();
            if (!rules.IsValid(errors))
            {
                throw new ArgumentException(string.Join(" ", errors), nameof(rules));
            }
            Rules = rules;
            _random = random ?? throw new ArgumentNullException(nameof(random));
        }

        public RaidRules Rules { get; }

        /// <summary>The last day a raid came (0 = none yet).</summary>
        public int LastRaidDay { get; private set; }

        /// <summary>True on a day no raid may come: before the first raid day or a rest day after a raid.</summary>
        public bool IsQuietDay(int day) => day < Rules.FirstDay || (LastRaidDay > 0 && day <= LastRaidDay + Rules.RestDays) || day == LastRaidDay;

        /// <summary>Rolls the chance of a raid for this day (call once at its midnight). False: no raid today.</summary>
        public bool TryPlanDay(int day, out RaidPlan plan)
        {
            plan = default;
            if (IsQuietDay(day) || _random.Range(1, 100) > Rules.DailyChancePercent)
            {
                return false;
            }
            long dayStart = GameClock.ToTotalMinutes(day, 0, 0);
            long arrive = dayStart + _random.Range(Rules.EarliestMinuteOfDay, Rules.LatestMinuteOfDay);
            plan = Make(day, arrive);
            return true;
        }

        /// <summary>A raid that warns now and arrives <see cref="RaidRules.WarningMinutes"/> later (development button).</summary>
        public RaidPlan PlanNow(long nowMinute) => Make(GameClock.DayOf(nowMinute), nowMinute + Rules.WarningMinutes);

        /// <summary>A raid came on this day: the next <see cref="RaidRules.RestDays"/> days stay quiet.</summary>
        public void MarkRaid(int day)
        {
            if (day > LastRaidDay)
            {
                LastRaidDay = day;
            }
        }

        public void ResetToNewGame() => LastRaidDay = 0;

        /// <summary>Puts the saved last raid day back (STEP 107 loading).</summary>
        public void RestoreLastRaidDay(int day) => LastRaidDay = day < 0 ? 0 : day;

        private RaidPlan Make(int day, long arrive)
        {
            RaidSide side = (RaidSide)_random.Range(0, 3);
            Rules.ThievesOn(day, out int fewest, out int most);
            int thieves = _random.Range(fewest, most);
            return new RaidPlan(day, arrive, side, thieves, arrive - Rules.WarningMinutes);
        }
    }
}
