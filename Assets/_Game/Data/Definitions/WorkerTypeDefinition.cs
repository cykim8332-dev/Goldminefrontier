using System.Collections.Generic;
using UnityEngine;

namespace GoldMineFrontier.Data
{
    /// <summary>
    /// A worker archetype used to generate hiring candidates (GAME_DESIGN 5 "광부 전략", STEP 054 developer decision):
    /// stat ranges (0-100), one-time hire cost and a short strengths/weaknesses line for the hiring screen (STEP 058).
    /// Daily salary is not set here: it is calculated from the stats by the worker rules card (STEP 053/054 decision).
    /// Types: rookie (cheap), strong (mining), enduring (long shifts), veteran (best and most expensive), technician (equipment).
    /// (광부 유형 설정: 능력치 생성 범위, 채용 비용, 장단점 설명. 급여는 능력치로 계산)
    /// </summary>
    [CreateAssetMenu(menuName = "Gold Mine Frontier/Worker Type Definition", fileName = "WorkerType_New")]
    public sealed class WorkerTypeDefinition : GameDefinition
    {
        public const int StatMin = 0;
        public const int StatMax = 100;
        public const int MaxSummaryLength = 80;
        public const int MaxCandidateWeight = 100;

        [Header("Stat ranges for generated candidates (0-100)")]
        [SerializeField] private IntRange _strength = new IntRange(30, 60);
        [SerializeField] private IntRange _endurance = new IntRange(30, 60);
        [SerializeField] private IntRange _skill = new IntRange(10, 40);
        [SerializeField] private IntRange _technique = new IntRange(10, 40);

        [Header("Money")]
        [Tooltip("One-time cost to hire, dollars. Daily salary comes from the stats (worker rules card).")]
        [Min(0)] [SerializeField] private long _hireCost = 200;

        [Header("Hiring market")]
        [Tooltip("How often this type appears among candidates, compared with the other types (0 = never). STEP 055: rookie 35, strong 20, enduring 20, technician 15, veteran 10.")]
        [Range(0, MaxCandidateWeight)] [SerializeField] private int _candidateWeight = 20;

        [Header("Hiring screen")]
        [Tooltip("Short strengths / weaknesses line shown on the candidate card (English for now: the UI font has no Korean).")]
        [SerializeField] private string _summary = "Average at everything.";

        [Header("Looks")]
        [Tooltip("Miners of this type are always women (STEP 114, technician). Looks only.")]
        [SerializeField] private bool _womenOnly;

        public IntRange Strength => _strength;
        public IntRange Endurance => _endurance;
        public IntRange Skill => _skill;
        public IntRange Technique => _technique;
        public long HireCost => _hireCost;
        public string Summary => _summary;

        /// <summary>Relative chance to appear as a hiring candidate (STEP 055).</summary>
        public int CandidateWeight => _candidateWeight;

        /// <summary>True when miners of this type always look like women (STEP 114).</summary>
        public bool WomenOnly => _womenOnly;

        protected override void ValidateValues(List<string> errors)
        {
            CheckStat(errors, "Strength", _strength);
            CheckStat(errors, "Endurance", _endurance);
            CheckStat(errors, "Skill", _skill);
            CheckStat(errors, "Technique", _technique);
            DefinitionChecks.MoneyAmount(errors, "Hire cost", _hireCost);
            DefinitionChecks.InRange(errors, "Candidate weight", _candidateWeight, 0, MaxCandidateWeight);
            if (string.IsNullOrWhiteSpace(_summary))
            {
                errors.Add("Summary is empty.");
            }
            else if (_summary.Length > MaxSummaryLength)
            {
                errors.Add("Summary is longer than " + MaxSummaryLength + " characters.");
            }
        }

        private static void CheckStat(List<string> errors, string label, IntRange range)
        {
            DefinitionChecks.InRange(errors, label + " min", range.Min, StatMin, StatMax);
            DefinitionChecks.InRange(errors, label + " max", range.Max, StatMin, StatMax);
            DefinitionChecks.MinNotAboveMax(errors, label, range.Min, range.Max);
        }
    }
}
