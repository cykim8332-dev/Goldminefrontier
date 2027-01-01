using System.Collections.Generic;
using UnityEngine;

namespace GoldMineFrontier.Data
{
    /// <summary>
    /// How worker stats turn into work and pay (STEP 053, developer decisions):
    /// - Mining efficiency goes in a straight line from 50% (all mining stats 0) to 150% (all 100); an average worker (50) is 100%.
    ///   The highest value is also the efficiency cap.
    /// - Mining weights: strength 50%, skill 30%, technique 20% (endurance is used for fatigue, STEP 066).
    /// - Daily salary: base + average of the four stats × per-point pay (STEP 132: $120 + average × $2, average 50 → $220/day).
    /// - Hiring market (STEP 056): 4 candidates, a new list every game day; a hired candidate's place stays empty until then.
    /// - Hiring (STEP 057): at most 8 hired workers.
    /// - Fatigue (STEP 066): rest at 80%, back to work at 20%; an endurance-50 worker mines about 4 game hours between them and
    ///   rests 1 hour; mining slows from 50% fatigue down to -30% at 100%.
    /// - Growth (STEP 067): 100 XP per tonne mined, +1 skill per 1,000 XP up to +20 above the hiring skill (salary stays);
    ///   next to a mentor (skill 70+) on the same vein, workers below skill 50 earn twice the XP.
    /// Stats are whole numbers 0-100 (<see cref="WorkerTypeDefinition.StatMin"/>..<see cref="WorkerTypeDefinition.StatMax"/>).
    /// (광부 능력치 규칙: 채굴 효율 범위·상한, 능력치별 가중치, 급여 기준)
    /// </summary>
    [CreateAssetMenu(menuName = "Gold Mine Frontier/Worker Rules Definition", fileName = "WorkerRules_New")]
    public sealed class WorkerRulesDefinition : GameDefinition
    {
        /// <summary>No setting may let one worker mine more than this many times the base rate.</summary>
        public const int MaxEfficiencyPercent = 300;

        public const int TotalWeightPercent = 100;

        /// <summary>The hiring market never shows more candidates than this.</summary>
        public const int MaxCandidateCount = 10;

        /// <summary>The longest allowed time between two new candidate lists, game days.</summary>
        public const int MaxMarketRefreshDays = 30;

        /// <summary>No setting may allow more hired workers than this.</summary>
        public const int MaxWorkersLimit = 100;

        /// <summary>Longest work or rest period a setting may ask for, game minutes (7 days).</summary>
        public const int MaxFatigueMinutes = 7 * 24 * 60;

        [Header("Mining efficiency (percent of the base rate)")]
        [Tooltip("Efficiency when every mining stat is 0.")]
        [Range(1, 100)] [SerializeField] private int _lowestEfficiencyPercent = 50;

        [Tooltip("Efficiency when every mining stat is 100. Also the cap: nothing raises a worker above it.")]
        [Range(100, MaxEfficiencyPercent)] [SerializeField] private int _highestEfficiencyPercent = 150;

        [Header("Mining weights (percent, must add up to 100)")]
        [Range(0, 100)] [SerializeField] private int _strengthWeight = 50;
        [Range(0, 100)] [SerializeField] private int _enduranceWeight = 0;
        [Range(0, 100)] [SerializeField] private int _skillWeight = 30;
        [Range(0, 100)] [SerializeField] private int _techniqueWeight = 20;

        [Header("Daily salary (dollars)")]
        [Tooltip("Salary of a worker whose stats are all 0.")]
        [Min(0)] [SerializeField] private long _baseDailySalary = 50;

        [Tooltip("Added for every point of the worker's average stat (average of the four stats, rounded down at the end).")]
        [Min(0)] [SerializeField] private long _salaryPerStatPoint = 1;

        [Header("Hiring market (STEP 056)")]
        [Tooltip("How many candidates the hiring market shows.")]
        [Range(1, MaxCandidateCount)] [SerializeField] private int _candidateCount = 4;

        [Tooltip("Game days between two new candidate lists (at midnight). Hired candidates leave an empty place until then.")]
        [Range(1, MaxMarketRefreshDays)] [SerializeField] private int _marketRefreshDays = 1;

        [Header("Hiring (STEP 057)")]
        [Tooltip("The most workers the player can have hired at once.")]
        [Range(1, MaxWorkersLimit)] [SerializeField] private int _maxWorkers = 8;

        [Header("Fatigue (STEP 066)")]
        [Tooltip("A mining worker stops to rest at this fatigue, percent.")]
        [Range(1, 100)] [SerializeField] private int _restAtFatigue = 80;

        [Tooltip("A resting worker goes back to work at this fatigue, percent (below the rest point so it does not flip back and forth).")]
        [Range(0, 99)] [SerializeField] private int _resumeAtFatigue = 20;

        [Tooltip("Game minutes an endurance-50 worker mines from the resume point to the rest point. Endurance 0 works half as long, 100 twice as long.")]
        [Range(1, MaxFatigueMinutes)] [SerializeField] private int _workMinutesAtAverageEndurance = 240;

        [Tooltip("Game minutes a worker rests from the rest point back to the resume point.")]
        [Range(1, MaxFatigueMinutes)] [SerializeField] private int _restMinutes = 60;

        [Tooltip("Fatigue from which mining slows down, percent.")]
        [Range(0, 99)] [SerializeField] private int _slowdownFromFatigue = 50;

        [Tooltip("How much slower a worker at 100% fatigue mines, percent (straight line from the point above).")]
        [Range(0, 90)] [SerializeField] private int _slowdownAtFullFatigue = 30;

        [Header("Experience and growth (STEP 067)")]
        [Tooltip("Experience a worker earns per tonne it mines.")]
        [Range(1, 100_000)] [SerializeField] private int _experiencePerTon = 100;

        [Tooltip("Experience needed for each skill point.")]
        [Range(1, 1_000_000)] [SerializeField] private int _experiencePerSkillPoint = 1000;

        [Tooltip("The most skill points a worker can grow above its skill when hired (skill never passes 100).")]
        [Range(0, 100)] [SerializeField] private int _maxSkillGrowth = 20;

        [Tooltip("A worker with at least this skill teaches the others on its vein.")]
        [Range(0, 100)] [SerializeField] private int _mentorSkill = 70;

        [Tooltip("Workers below this skill learn faster next to a mentor.")]
        [Range(0, 100)] [SerializeField] private int _apprenticeBelowSkill = 50;

        [Tooltip("Experience multiplier for an apprentice next to a mentor, percent (200 = twice).")]
        [Range(100, 1000)] [SerializeField] private int _apprenticeExperiencePercent = 200;

        [Tooltip("STEP 072: experience an operator earns for its machine's ore, percent of a miner's (50 = half).")]
        [Range(1, 100)] [SerializeField] private int _operatorExperiencePercent = 50;

        public int LowestEfficiencyPercent => _lowestEfficiencyPercent;
        public int HighestEfficiencyPercent => _highestEfficiencyPercent;
        public int StrengthWeight => _strengthWeight;
        public int EnduranceWeight => _enduranceWeight;
        public int SkillWeight => _skillWeight;
        public int TechniqueWeight => _techniqueWeight;
        public long BaseDailySalary => _baseDailySalary;
        public long SalaryPerStatPoint => _salaryPerStatPoint;
        public int CandidateCount => _candidateCount;
        public int MarketRefreshDays => _marketRefreshDays;
        public int MaxWorkers => _maxWorkers;
        public int RestAtFatigue => _restAtFatigue;
        public int ResumeAtFatigue => _resumeAtFatigue;
        public int WorkMinutesAtAverageEndurance => _workMinutesAtAverageEndurance;
        public int RestMinutes => _restMinutes;
        public int SlowdownFromFatigue => _slowdownFromFatigue;
        public int SlowdownAtFullFatigue => _slowdownAtFullFatigue;
        public int ExperiencePerTon => _experiencePerTon;
        public int ExperiencePerSkillPoint => _experiencePerSkillPoint;
        public int MaxSkillGrowth => _maxSkillGrowth;
        public int MentorSkill => _mentorSkill;
        public int ApprenticeBelowSkill => _apprenticeBelowSkill;
        public int ApprenticeExperiencePercent => _apprenticeExperiencePercent;
        public int OperatorExperiencePercent => _operatorExperiencePercent;

        protected override void ValidateValues(List<string> errors)
        {
            DefinitionChecks.InRange(errors, "Lowest efficiency (%)", _lowestEfficiencyPercent, 1, 100);
            DefinitionChecks.InRange(errors, "Highest efficiency (%)", _highestEfficiencyPercent, 100, MaxEfficiencyPercent);
            DefinitionChecks.InRange(errors, "Strength weight (%)", _strengthWeight, 0, 100);
            DefinitionChecks.InRange(errors, "Endurance weight (%)", _enduranceWeight, 0, 100);
            DefinitionChecks.InRange(errors, "Skill weight (%)", _skillWeight, 0, 100);
            DefinitionChecks.InRange(errors, "Technique weight (%)", _techniqueWeight, 0, 100);
            int total = _strengthWeight + _enduranceWeight + _skillWeight + _techniqueWeight;
            if (total != TotalWeightPercent)
            {
                errors.Add("Mining weights must add up to " + TotalWeightPercent + "%, got " + total + "%.");
            }
            DefinitionChecks.MoneyAmount(errors, "Base daily salary", _baseDailySalary);
            DefinitionChecks.MoneyAmount(errors, "Salary per stat point", _salaryPerStatPoint);
            DefinitionChecks.InRange(errors, "Salary per stat point", _salaryPerStatPoint, 0, 1_000_000);
            DefinitionChecks.InRange(errors, "Candidate count", _candidateCount, 1, MaxCandidateCount);
            DefinitionChecks.InRange(errors, "Market refresh (days)", _marketRefreshDays, 1, MaxMarketRefreshDays);
            DefinitionChecks.InRange(errors, "Max workers", _maxWorkers, 1, MaxWorkersLimit);
            DefinitionChecks.InRange(errors, "Rest at fatigue (%)", _restAtFatigue, 1, 100);
            DefinitionChecks.InRange(errors, "Resume at fatigue (%)", _resumeAtFatigue, 0, 99);
            if (_resumeAtFatigue >= _restAtFatigue)
            {
                errors.Add("Resume at fatigue (" + _resumeAtFatigue + "%) must be below rest at fatigue (" + _restAtFatigue + "%).");
            }
            DefinitionChecks.InRange(errors, "Work minutes (endurance 50)", _workMinutesAtAverageEndurance, 1, MaxFatigueMinutes);
            DefinitionChecks.InRange(errors, "Rest minutes", _restMinutes, 1, MaxFatigueMinutes);
            DefinitionChecks.InRange(errors, "Slowdown from fatigue (%)", _slowdownFromFatigue, 0, 99);
            DefinitionChecks.InRange(errors, "Slowdown at full fatigue (%)", _slowdownAtFullFatigue, 0, 90);
            DefinitionChecks.InRange(errors, "Experience per tonne", _experiencePerTon, 1, 100_000);
            DefinitionChecks.InRange(errors, "Experience per skill point", _experiencePerSkillPoint, 1, 1_000_000);
            DefinitionChecks.InRange(errors, "Max skill growth", _maxSkillGrowth, 0, 100);
            DefinitionChecks.InRange(errors, "Mentor skill", _mentorSkill, 0, 100);
            DefinitionChecks.InRange(errors, "Apprentice below skill", _apprenticeBelowSkill, 0, 100);
            DefinitionChecks.InRange(errors, "Apprentice experience (%)", _apprenticeExperiencePercent, 100, 1000);
            DefinitionChecks.InRange(errors, "Operator experience (%)", _operatorExperiencePercent, 1, 100);
        }
    }
}
