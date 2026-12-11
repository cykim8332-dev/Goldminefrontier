using System;
using GoldMineFrontier.Data;

namespace GoldMineFrontier.Workers
{
    /// <summary>
    /// Fatigue numbers as whole numbers (STEP 066, developer decisions), made from a valid <see cref="WorkerRulesDefinition"/>:
    /// - A mining worker rests at <see cref="RestAt"/>% and goes back to work at <see cref="ResumeAt"/>% (the gap stops it
    ///   flipping between work and rest).
    /// - Mining from the resume point to the rest point takes <see cref="WorkMinutesFor"/> game minutes: the card's minutes at
    ///   endurance 50, half of them at endurance 0 and twice as many at 100 (straight lines in between).
    /// - Resting (or waiting Idle) from the rest point to the resume point takes the card's rest minutes.
    /// - Mining slows from <see cref="SlowdownFrom"/>% fatigue in a straight line down to -<see cref="SlowdownAtFull"/>% at 100%.
    /// Fatigue is counted in 1/<see cref="Scale"/> points so every minute adds up exactly. default(FatigueRules) is invalid.
    /// (피로 규칙: 80%에 휴식·20%에 복귀, 지구력에 따른 작업 시간, 휴식 시간, 50%부터 효율 감소)
    /// </summary>
    public readonly struct FatigueRules
    {
        /// <summary>Fine fatigue units per fatigue point.</summary>
        public const long Scale = 10_000;

        public const int AverageEndurance = 50;

        public FatigueRules(int restAt, int resumeAt, int workMinutesAtAverageEndurance, int restMinutes, int slowdownFrom, int slowdownAtFull)
        {
            if (restAt < 1 || restAt > WorkerRoster.MaxFatigue || resumeAt < WorkerRoster.MinFatigue || resumeAt >= restAt
                || workMinutesAtAverageEndurance < 1 || workMinutesAtAverageEndurance > WorkerRulesDefinition.MaxFatigueMinutes
                || restMinutes < 1 || restMinutes > WorkerRulesDefinition.MaxFatigueMinutes
                || slowdownFrom < 0 || slowdownFrom >= WorkerRoster.MaxFatigue || slowdownAtFull < 0 || slowdownAtFull > 90)
            {
                throw new ArgumentException("Fatigue rules are invalid.");
            }
            RestAt = restAt;
            ResumeAt = resumeAt;
            WorkMinutesAtAverageEndurance = workMinutesAtAverageEndurance;
            RestMinutes = restMinutes;
            SlowdownFrom = slowdownFrom;
            SlowdownAtFull = slowdownAtFull;
        }

        /// <summary>Fatigue at which a mining worker rests, percent.</summary>
        public int RestAt { get; }

        /// <summary>Fatigue at which a resting worker goes back to work, percent.</summary>
        public int ResumeAt { get; }

        public int WorkMinutesAtAverageEndurance { get; }

        public int RestMinutes { get; }

        /// <summary>Fatigue from which mining slows, percent.</summary>
        public int SlowdownFrom { get; }

        /// <summary>Slowdown at 100% fatigue, percent.</summary>
        public int SlowdownAtFull { get; }

        public bool IsValid => RestAt > 0;

        /// <summary>
        /// Game minutes of mining from the resume point to the rest point for this endurance (0..100): half the average time at 0,
        /// the average at 50, twice it at 100. 0 for invalid rules or endurance.
        /// </summary>
        public int WorkMinutesFor(int endurance)
        {
            if (!IsValid || endurance < WorkerStats.Min || endurance > WorkerStats.Max)
            {
                return 0;
            }
            long minutes = endurance <= AverageEndurance
                ? (long)WorkMinutesAtAverageEndurance * (AverageEndurance + endurance) / (2 * AverageEndurance)
                : (long)WorkMinutesAtAverageEndurance * endurance / AverageEndurance;
            return (int)Math.Max(1, minutes);
        }

        /// <summary>Fine fatigue a mining worker gains per game minute (at least 1). 0 for invalid rules or endurance.</summary>
        public long GainPerMinute(int endurance)
        {
            int minutes = WorkMinutesFor(endurance);
            return minutes <= 0 ? 0 : Math.Max(1, (RestAt - ResumeAt) * Scale / minutes);
        }

        /// <summary>Fine fatigue a resting or idle worker loses per game minute (at least 1). 0 for invalid rules.</summary>
        public long RecoveryPerMinute => IsValid ? Math.Max(1, (RestAt - ResumeAt) * Scale / RestMinutes) : 0;

        /// <summary>Mining speed left at this fatigue, permille: 1000 up to <see cref="SlowdownFrom"/>, then down to 1000 - 10 × <see cref="SlowdownAtFull"/> at 100.</summary>
        public int SpeedPermille(int fatigue)
        {
            if (!IsValid)
            {
                return 1000;
            }
            int f = Math.Max(WorkerRoster.MinFatigue, Math.Min(WorkerRoster.MaxFatigue, fatigue));
            if (f <= SlowdownFrom)
            {
                return 1000;
            }
            return 1000 - SlowdownAtFull * 10 * (f - SlowdownFrom) / (WorkerRoster.MaxFatigue - SlowdownFrom);
        }

        /// <summary>Rules from a card, or false (with invalid default rules) when the card is missing or invalid.</summary>
        public static bool TryFrom(WorkerRulesDefinition definition, out FatigueRules rules)
        {
            rules = default;
            if (definition == null || definition.Validate().Count > 0)
            {
                return false;
            }
            rules = new FatigueRules(definition.RestAtFatigue, definition.ResumeAtFatigue, definition.WorkMinutesAtAverageEndurance,
                definition.RestMinutes, definition.SlowdownFromFatigue, definition.SlowdownAtFullFatigue);
            return true;
        }
    }
}
