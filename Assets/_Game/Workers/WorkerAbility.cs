using GoldMineFrontier.Core;

namespace GoldMineFrontier.Workers
{
    /// <summary>
    /// Turns worker stats into numbers the game uses (STEP 053). Whole numbers only, so the same stats always give the same
    /// result on every device. Stats outside 0..100 or invalid rules are never used: Try methods return false and the
    /// plain methods return 0 (no work, no pay), so a broken worker can not produce anything.
    /// - Mining score: weighted average of the stats, 0..100 (as hundredths, 0..10000).
    /// - Mining efficiency: straight line from the lowest to the highest efficiency over the score (rounded down), capped.
    /// - Daily salary: base + average of the four stats × per point (rounded down).
    /// Used by hiring (STEP 055) and actual mining (STEP 065).
    /// (능력치 → 채굴 점수·효율(상한 포함)·급여. 범위 밖 능력치는 계산에 쓰지 않음)
    /// </summary>
    public static class WorkerAbility
    {
        /// <summary>Score scale: a score of 100 is 10000 hundredths.</summary>
        public const int FullScoreHundredths = WorkerStats.Max * 100;

        /// <summary>Weighted mining score in hundredths (0..10000), or false for invalid stats or rules.</summary>
        public static bool TryMiningScore(WorkerRules rules, WorkerStats stats, out int scoreHundredths)
        {
            scoreHundredths = 0;
            if (!rules.IsValid || !stats.IsValid)
            {
                return false;
            }
            scoreHundredths = stats.Strength * rules.StrengthWeight + stats.Endurance * rules.EnduranceWeight
                + stats.Skill * rules.SkillWeight + stats.Technique * rules.TechniqueWeight;
            return true;
        }

        /// <summary>Mining efficiency in permille (lowest..highest), or false for invalid stats or rules.</summary>
        public static bool TryMiningEfficiency(WorkerRules rules, WorkerStats stats, out int permille)
        {
            permille = 0;
            if (!TryMiningScore(rules, stats, out int score))
            {
                return false;
            }
            int range = rules.HighestPermille - rules.LowestPermille;
            permille = CapEfficiency(rules, rules.LowestPermille + range * score / FullScoreHundredths);
            return true;
        }

        /// <summary>Mining efficiency in permille, or 0 (no work) for invalid stats or rules.</summary>
        public static int MiningEfficiency(WorkerRules rules, WorkerStats stats)
        {
            return TryMiningEfficiency(rules, stats, out int permille) ? permille : 0;
        }

        /// <summary>
        /// Keeps an efficiency (also after later bonuses such as growth or teamwork, STEP 067) within
        /// lowest..highest. 0 for invalid rules.
        /// </summary>
        public static int CapEfficiency(WorkerRules rules, long permille)
        {
            if (!rules.IsValid)
            {
                return 0;
            }
            if (permille > rules.HighestPermille)
            {
                return rules.HighestPermille;
            }
            return permille < rules.LowestPermille ? rules.LowestPermille : (int)permille;
        }

        /// <summary>Average of the four stats in hundredths (0..10000), or -1 for invalid stats.</summary>
        public static int AverageStatHundredths(WorkerStats stats)
        {
            if (!stats.IsValid)
            {
                return -1;
            }
            return (stats.Strength + stats.Endurance + stats.Skill + stats.Technique) * 100 / 4;
        }

        /// <summary>Daily salary in dollars (base + average stat × per point, rounded down), or false for invalid stats or rules.</summary>
        public static bool TryDailySalary(WorkerRules rules, WorkerStats stats, out long dollars)
        {
            dollars = 0;
            if (!rules.IsValid || !stats.IsValid)
            {
                return false;
            }
            long sum = stats.Strength + stats.Endurance + stats.Skill + stats.Technique;
            long salary = rules.BaseDailySalary + sum * rules.SalaryPerStatPoint / 4;
            if (!Money.IsValidAmount(salary))
            {
                return false;
            }
            dollars = salary;
            return true;
        }
    }
}
