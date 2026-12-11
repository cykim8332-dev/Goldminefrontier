using System;
using GoldMineFrontier.Data;

namespace GoldMineFrontier.Workers
{
    /// <summary>
    /// Experience and growth numbers (STEP 067, developer decisions), made from a valid <see cref="WorkerRulesDefinition"/>:
    /// experience per tonne mined; one skill point per <see cref="ExperiencePerSkillPoint"/> XP, at most
    /// <see cref="MaxSkillGrowth"/> above the skill the worker was hired with and never above 100 (salary does not change);
    /// next to a mentor (skill ≥ <see cref="MentorSkill"/>) on the same vein, an apprentice (skill &lt; <see cref="ApprenticeBelowSkill"/>)
    /// earns <see cref="ApprenticeExperiencePercent"/>% of the XP. default(GrowthRules) is invalid.
    /// (경험치·성장 규칙: 1t당 XP, 1,000 XP마다 숙련도 +1(채용 때보다 최대 +20), 베테랑 옆 신입 경험치 2배)
    /// </summary>
    public readonly struct GrowthRules
    {
        public GrowthRules(int experiencePerTon, int experiencePerSkillPoint, int maxSkillGrowth, int mentorSkill, int apprenticeBelowSkill,
            int apprenticeExperiencePercent, int operatorExperiencePercent = 50)
        {
            if (experiencePerTon < 1 || experiencePerSkillPoint < 1 || maxSkillGrowth < 0 || maxSkillGrowth > WorkerStats.Max
                || mentorSkill < WorkerStats.Min || mentorSkill > WorkerStats.Max || apprenticeBelowSkill < WorkerStats.Min
                || apprenticeBelowSkill > WorkerStats.Max || apprenticeExperiencePercent < 100 || apprenticeExperiencePercent > 1000
                || operatorExperiencePercent < 1 || operatorExperiencePercent > 100)
            {
                throw new ArgumentException("Growth rules are invalid.");
            }
            ExperiencePerTon = experiencePerTon;
            ExperiencePerSkillPoint = experiencePerSkillPoint;
            MaxSkillGrowth = maxSkillGrowth;
            MentorSkill = mentorSkill;
            ApprenticeBelowSkill = apprenticeBelowSkill;
            ApprenticeExperiencePercent = apprenticeExperiencePercent;
            OperatorExperiencePercent = operatorExperiencePercent;
        }

        public int ExperiencePerTon { get; }
        public int ExperiencePerSkillPoint { get; }
        public int MaxSkillGrowth { get; }
        public int MentorSkill { get; }
        public int ApprenticeBelowSkill { get; }
        public int ApprenticeExperiencePercent { get; }

        /// <summary>STEP 072: an operator's experience for its machine's ore, percent of a miner's (developer decision: 50).</summary>
        public int OperatorExperiencePercent { get; }

        public bool IsValid => ExperiencePerTon > 0;

        /// <summary>
        /// The skill a worker should have: its hiring skill + one point per <see cref="ExperiencePerSkillPoint"/> XP, at most
        /// <see cref="MaxSkillGrowth"/> more and never above 100. Never lower than the hiring skill. -1 for invalid input.
        /// </summary>
        public int SkillFor(int startSkill, long experience)
        {
            if (!IsValid || startSkill < WorkerStats.Min || startSkill > WorkerStats.Max || experience < 0)
            {
                return -1;
            }
            long grown = Math.Min(MaxSkillGrowth, experience / ExperiencePerSkillPoint);
            return (int)Math.Min(WorkerStats.Max, startSkill + grown);
        }

        /// <summary>True when a worker with this skill teaches the others on its vein.</summary>
        public bool IsMentor(int skill) => IsValid && skill >= MentorSkill;

        /// <summary>True when a worker with this skill learns faster next to a mentor.</summary>
        public bool IsApprentice(int skill) => IsValid && skill < ApprenticeBelowSkill;

        /// <summary>Rules from a card, or false (with invalid default rules) when the card is missing or invalid.</summary>
        public static bool TryFrom(WorkerRulesDefinition definition, out GrowthRules rules)
        {
            rules = default;
            if (definition == null || definition.Validate().Count > 0)
            {
                return false;
            }
            rules = new GrowthRules(definition.ExperiencePerTon, definition.ExperiencePerSkillPoint, definition.MaxSkillGrowth,
                definition.MentorSkill, definition.ApprenticeBelowSkill, definition.ApprenticeExperiencePercent, definition.OperatorExperiencePercent);
            return true;
        }
    }
}
