using System.Collections.Generic;
using UnityEngine;

namespace GoldMineFrontier.Data
{
    /// <summary>
    /// How worker stats turn into work and pay (STEP 053, developer decisions):
    /// - Mining efficiency goes in a straight line from 50% (all mining stats 0) to 150% (all 100); an average worker (50) is 100%.
    ///   The highest value is also the efficiency cap.
    /// - Mining weights: strength 50%, skill 30%, technique 20% (endurance is used for fatigue, STEP 066).
    /// - Daily salary: $50 + average of the four stats × $1 (average 50 → $100/day).
    /// - Hiring market (STEP 056): 4 candidates, a new list every game day; a hired candidate's place stays empty until then.
    /// - Hiring (STEP 057): at most 8 hired workers.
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
        }
    }
}
