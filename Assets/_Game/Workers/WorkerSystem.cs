using System;
using System.Collections.Generic;
using GoldMineFrontier.Core;
using GoldMineFrontier.Data;
using UnityEngine;

namespace GoldMineFrontier.Workers
{
    /// <summary>
    /// Worker system (STEP 052). Put it on a child of GameBootstrap; it starts after the domains (InitOrder DependentDomains).
    /// Holds the <see cref="WorkerRoster"/> of hired workers (empty in a new game — hiring comes in STEP 057).
    /// The worker type cards listed in the Inspector are used to find a worker's card when loading a save.
    /// (광부 시스템: 고용 광부 명부, 광부 ID는 게임 ID 발급기)
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class WorkerSystem : MonoBehaviour, IGameSystem
    {
        private const string LogCategory = "Workers";

        [Tooltip("Every worker type card the game uses (needed to load saved workers).")]
        [SerializeField] private List<WorkerTypeDefinition> _workerTypes = new List<WorkerTypeDefinition>();

        [Tooltip("How stats turn into mining efficiency and salary (STEP 053).")]
        [SerializeField] private WorkerRulesDefinition _rules;

        private readonly Dictionary<string, WorkerTypeDefinition> _types = new Dictionary<string, WorkerTypeDefinition>(StringComparer.Ordinal);

        /// <summary>The running worker system, or null before start / after shutdown.</summary>
        public static WorkerSystem Current { get; private set; }

        /// <summary>All hired workers (null before start).</summary>
        public WorkerRoster Roster { get; private set; }

        public IReadOnlyList<WorkerTypeDefinition> WorkerTypes => _workerTypes;

        /// <summary>The worker rules card (STEP 053).</summary>
        public WorkerRulesDefinition RulesCard => _rules;

        /// <summary>Whole-number worker rules for <see cref="WorkerAbility"/> (valid after start).</summary>
        public WorkerRules Rules { get; private set; }

        public string SystemName => "Workers";

        public int InitOrder => SystemInitOrder.DependentDomains;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Current = null;
        }

        public void Initialize()
        {
            if (GameBootstrap.Instance == null)
            {
                throw new InvalidOperationException("WorkerSystem needs the running GameBootstrap (events and ids).");
            }
            _types.Clear();
            var errors = new List<string>();
            foreach (WorkerTypeDefinition type in _workerTypes)
            {
                if (type == null)
                {
                    errors.Add("A worker type entry is empty.");
                    continue;
                }
                List<string> cardErrors = type.Validate();
                if (cardErrors.Count > 0)
                {
                    errors.Add("Worker type " + type.name + ": " + string.Join(" ", cardErrors));
                    continue;
                }
                if (_types.TryGetValue(type.DefinitionId, out WorkerTypeDefinition other) && other != type)
                {
                    errors.Add("Two different worker type cards use the key '" + type.DefinitionId + "'.");
                    continue;
                }
                _types[type.DefinitionId] = type;
            }
            if (_types.Count == 0 && errors.Count == 0)
            {
                errors.Add("No worker type cards.");
            }
            if (!WorkerRules.TryFrom(_rules, out WorkerRules rules))
            {
                errors.Add(_rules == null ? "No worker rules card." : "Worker rules card " + _rules.name + ": " + string.Join(" ", _rules.Validate()));
            }
            if (errors.Count > 0)
            {
                throw new InvalidOperationException("Worker setup is invalid: " + string.Join(" ", errors));
            }

            Rules = rules;
            GameBootstrap bootstrap = GameBootstrap.Instance;
            Roster = new WorkerRoster(bootstrap.Events, () => bootstrap.Ids.Next(EntityKind.Worker), FindType);
            Current = this;
            GameLog.Info(LogCategory, "Workers ready: " + Roster.Count + " hired, " + _types.Count + " worker types.", this);
        }

        public void Shutdown()
        {
            if (Current == this)
            {
                Current = null;
            }
            Roster = null;
            Rules = default;
        }

        /// <summary>The worker type card with this key, or null.</summary>
        public WorkerTypeDefinition FindType(string definitionId)
        {
            return definitionId != null && _types.TryGetValue(definitionId, out WorkerTypeDefinition type) ? type : null;
        }
    }
}
