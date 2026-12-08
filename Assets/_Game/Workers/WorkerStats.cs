using GoldMineFrontier.Data;

namespace GoldMineFrontier.Workers
{
    /// <summary>
    /// A worker's four basic stats (STEP 052, GAME_DESIGN 5): strength, endurance, skill and technique,
    /// each a whole number from <see cref="Min"/> to <see cref="Max"/> (same scale as the worker type cards).
    /// How each stat changes work is decided in STEP 053 and 065.
    /// (광부 기본 능력치 4개: 근력·지구력·숙련도·기술력, 각 0~100 정수)
    /// </summary>
    public readonly struct WorkerStats
    {
        public const int Min = WorkerTypeDefinition.StatMin;
        public const int Max = WorkerTypeDefinition.StatMax;

        public WorkerStats(int strength, int endurance, int skill, int technique)
        {
            Strength = strength;
            Endurance = endurance;
            Skill = skill;
            Technique = technique;
        }

        /// <summary>Strength (근력): breaking hard rock.</summary>
        public int Strength { get; }

        /// <summary>Endurance (지구력): how slowly fatigue builds.</summary>
        public int Endurance { get; }

        /// <summary>Skill (숙련도): mining experience; grows with work.</summary>
        public int Skill { get; }

        /// <summary>Technique (기술력): handling equipment.</summary>
        public int Technique { get; }

        /// <summary>True when every stat is within <see cref="Min"/>..<see cref="Max"/>.</summary>
        public bool IsValid => InRange(Strength) && InRange(Endurance) && InRange(Skill) && InRange(Technique);

        public static bool InRange(int value) => value >= Min && value <= Max;

        public override string ToString() => "STR " + Strength + " / END " + Endurance + " / SKL " + Skill + " / TEC " + Technique;
    }
}
