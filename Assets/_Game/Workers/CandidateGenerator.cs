using System;
using System.Collections.Generic;
using GoldMineFrontier.Core;
using GoldMineFrontier.Data;

namespace GoldMineFrontier.Workers
{
    /// <summary>
    /// Makes hiring candidates (STEP 055). With the same random seed it always makes the same candidates (tests, saves).
    /// For each candidate: a type picked by the type cards' candidate weights (developer decision: rookie 35, strong 20,
    /// enduring 20, technician 15, veteran 10), each stat a whole number anywhere in the type's range (all values equally likely),
    /// a name from the name lists (first + last; a woman's for women-only types, otherwise by the lists' share of women), daily salary from the stats (STEP 053) and the type's hire cost.
    /// The id is given by the caller (EntityKind.Candidate). The market (list size, refresh, no duplicates) is STEP 056.
    /// (채용 후보 생성: 유형 빈도·유형 범위 안의 능력치·이름 목록·능력치 급여·채용비, 같은 시드 = 같은 후보)
    /// </summary>
    public sealed class CandidateGenerator
    {
        private readonly WorkerRules _rules;
        private readonly List<WorkerTypeDefinition> _types = new List<WorkerTypeDefinition>();
        private readonly List<int> _weights = new List<int>();
        private readonly WorkerNamesDefinition _names;

        /// <summary>Checks everything first; throws <see cref="ArgumentException"/> with every problem when the setup is invalid.</summary>
        public CandidateGenerator(WorkerRules rules, IEnumerable<WorkerTypeDefinition> types, WorkerNamesDefinition names)
        {
            var errors = new List<string>();
            if (!rules.IsValid)
            {
                errors.Add("No valid worker rules.");
            }
            if (names == null)
            {
                errors.Add("No name lists.");
            }
            else if (names.Validate().Count > 0)
            {
                errors.Add("Name lists " + names.name + ": " + string.Join(" ", names.Validate()));
            }
            long totalWeight = 0;
            foreach (WorkerTypeDefinition type in types ?? throw new ArgumentNullException(nameof(types)))
            {
                if (type == null || type.Validate().Count > 0)
                {
                    errors.Add("Worker type " + (type != null ? type.name : "(empty)") + " is invalid.");
                    continue;
                }
                _types.Add(type);
                _weights.Add(type.CandidateWeight);
                totalWeight += type.CandidateWeight;
            }
            if (totalWeight <= 0)
            {
                errors.Add("No worker type can appear (all candidate weights are 0).");
            }
            if (errors.Count > 0)
            {
                throw new ArgumentException("Candidate generator setup is invalid: " + string.Join(" ", errors));
            }
            _rules = rules;
            _names = names;
            TotalWeight = (int)totalWeight;
        }

        /// <summary>Types that can appear, in the order given.</summary>
        public IReadOnlyList<WorkerTypeDefinition> Types => _types;

        /// <summary>Sum of all candidate weights (a type's chance = its weight ÷ this).</summary>
        public int TotalWeight { get; }

        /// <summary>Makes one candidate with id <paramref name="candidateId"/> using <paramref name="random"/>.</summary>
        public WorkerCandidate Generate(GameRandom random, GameId candidateId)
        {
            if (random == null)
            {
                throw new ArgumentNullException(nameof(random));
            }
            if (!candidateId.IsValid || candidateId.Kind != EntityKind.Candidate)
            {
                throw new ArgumentException("A candidate needs a Candidate id, got " + candidateId + ".", nameof(candidateId));
            }
            WorkerTypeDefinition type = _types[random.PickWeighted(_weights)];
            var stats = new WorkerStats(Roll(random, type.Strength), Roll(random, type.Endurance), Roll(random, type.Skill), Roll(random, type.Technique));
            bool woman = type.WomenOnly || random.Range(0, 99) < _names.WomenPercent;
            IReadOnlyList<string> firstNames = _names.FirstNamesOf(woman);
            if (firstNames.Count == 0)
            {
                firstNames = _names.FirstNames;
            }
            string name = firstNames[random.Range(0, firstNames.Count - 1)] + " "
                + _names.LastNames[random.Range(0, _names.LastNames.Count - 1)];
            if (!WorkerAbility.TryDailySalary(_rules, stats, out long salary))
            {
                throw new InvalidOperationException("Could not price candidate stats " + stats + ".");
            }
            return new WorkerCandidate(candidateId, name, type, stats, salary, type.HireCost);
        }

        private static int Roll(GameRandom random, IntRange range) => random.Range(range.Min, range.Max);
    }
}
