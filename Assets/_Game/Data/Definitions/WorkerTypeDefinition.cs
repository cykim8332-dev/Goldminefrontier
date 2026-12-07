using System.Collections.Generic;
using UnityEngine;

namespace GoldMineFrontier.Data
{
    /// <summary>
    /// A worker archetype used to generate hiring candidates (GAME_DESIGN 5 "광부 전략"). Detailed in STEP 052-055.
    /// Stats are 0-100. Money values are in the game's smallest currency unit (fixed in STEP 039).
    /// (광부 유형 설정: 능력치 생성 범위, 급여 범위, 채용 비용)
    /// </summary>
    [CreateAssetMenu(menuName = "Gold Mine Frontier/Worker Type Definition", fileName = "WorkerType_New")]
    public sealed class WorkerTypeDefinition : GameDefinition
    {
        public const int StatMin = 0;
        public const int StatMax = 100;

        [Header("Stat ranges for generated candidates (0-100)")]
        [SerializeField] private IntRange _strength = new IntRange(30, 60);
        [SerializeField] private IntRange _endurance = new IntRange(30, 60);
        [SerializeField] private IntRange _skill = new IntRange(10, 40);
        [SerializeField] private IntRange _technique = new IntRange(10, 40);

        [Header("Money")]
        [Tooltip("Daily salary range for generated candidates.")]
        [SerializeField] private IntRange _dailySalary = new IntRange(80, 120);

        [Tooltip("One-time cost to hire.")]
        [Min(0)] [SerializeField] private long _hireCost = 200;

        public IntRange Strength => _strength;
        public IntRange Endurance => _endurance;
        public IntRange Skill => _skill;
        public IntRange Technique => _technique;
        public IntRange DailySalary => _dailySalary;
        public long HireCost => _hireCost;

        protected override void ValidateValues(List<string> errors)
        {
            CheckStat(errors, "Strength", _strength);
            CheckStat(errors, "Endurance", _endurance);
            CheckStat(errors, "Skill", _skill);
            CheckStat(errors, "Technique", _technique);
            DefinitionChecks.NonNegative(errors, "Daily salary min", _dailySalary.Min);
            DefinitionChecks.MinNotAboveMax(errors, "Daily salary", _dailySalary.Min, _dailySalary.Max);
            DefinitionChecks.MoneyAmount(errors, "Hire cost", _hireCost);
        }

        private static void CheckStat(List<string> errors, string label, IntRange range)
        {
            DefinitionChecks.InRange(errors, label + " min", range.Min, StatMin, StatMax);
            DefinitionChecks.InRange(errors, label + " max", range.Max, StatMin, StatMax);
            DefinitionChecks.MinNotAboveMax(errors, label, range.Min, range.Max);
        }
    }
}
