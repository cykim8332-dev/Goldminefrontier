using System;
using GoldMineFrontier.Core;
using GoldMineFrontier.Data;

namespace GoldMineFrontier.Workers
{
    /// <summary>
    /// Worker rules as whole numbers (STEP 053), made from a valid <see cref="WorkerRulesDefinition"/> card:
    /// efficiency range in permille, mining weights in percent (adding up to 100) and the salary basis in dollars.
    /// default(WorkerRules) is invalid and gives 0 / false in every calculation.
    /// (광부 규칙의 정수 값: 효율 범위 ‰, 가중치 %, 급여 기준 $)
    /// </summary>
    public readonly struct WorkerRules
    {
        public WorkerRules(int lowestPermille, int highestPermille, int strengthWeight, int enduranceWeight, int skillWeight,
            int techniqueWeight, long baseDailySalary, long salaryPerStatPoint)
        {
            if (lowestPermille <= 0 || highestPermille < lowestPermille || highestPermille > WorkerRulesDefinition.MaxEfficiencyPercent * 10
                || strengthWeight < 0 || enduranceWeight < 0 || skillWeight < 0 || techniqueWeight < 0
                || strengthWeight + enduranceWeight + skillWeight + techniqueWeight != WorkerRulesDefinition.TotalWeightPercent
                || !Money.IsValidAmount(baseDailySalary) || salaryPerStatPoint < 0 || salaryPerStatPoint > 1_000_000)
            {
                throw new ArgumentException("Worker rules are invalid.");
            }
            LowestPermille = lowestPermille;
            HighestPermille = highestPermille;
            StrengthWeight = strengthWeight;
            EnduranceWeight = enduranceWeight;
            SkillWeight = skillWeight;
            TechniqueWeight = techniqueWeight;
            BaseDailySalary = baseDailySalary;
            SalaryPerStatPoint = salaryPerStatPoint;
        }

        /// <summary>Efficiency when every mining stat is 0, permille.</summary>
        public int LowestPermille { get; }

        /// <summary>Efficiency when every mining stat is 100, permille — also the cap.</summary>
        public int HighestPermille { get; }

        public int StrengthWeight { get; }
        public int EnduranceWeight { get; }
        public int SkillWeight { get; }
        public int TechniqueWeight { get; }
        public long BaseDailySalary { get; }
        public long SalaryPerStatPoint { get; }

        public bool IsValid => LowestPermille > 0;

        /// <summary>Rules from a card, or false (with invalid default rules) when the card is missing or invalid.</summary>
        public static bool TryFrom(WorkerRulesDefinition definition, out WorkerRules rules)
        {
            rules = default;
            if (definition == null || definition.Validate().Count > 0)
            {
                return false;
            }
            rules = new WorkerRules(definition.LowestEfficiencyPercent * 10, definition.HighestEfficiencyPercent * 10,
                definition.StrengthWeight, definition.EnduranceWeight, definition.SkillWeight, definition.TechniqueWeight,
                definition.BaseDailySalary, definition.SalaryPerStatPoint);
            return true;
        }
    }
}
