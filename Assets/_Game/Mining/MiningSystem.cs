using System;
using System.Collections.Generic;
using GoldMineFrontier.Core;
using GoldMineFrontier.Data;
using UnityEngine;

namespace GoldMineFrontier.Mining
{
    /// <summary>
    /// Mining system (STEP 046). Put it on a child of GameBootstrap; it starts with the domains (InitOrder Domains).
    /// Creates <see cref="OreVeins"/> from the vein cards listed in the Inspector (TestMine: test veins A and B).
    /// Each vein gets its own OreVein id; other systems keep only that id (PROJECT_STRUCTURE 4.6).
    /// (채굴 시스템: Inspector의 광맥 카드로 광맥 상태를 만들고, 광맥마다 고유 ID를 발급)
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MiningSystem : MonoBehaviour, IGameSystem
    {
        private const string LogCategory = "Mining";

        [Tooltip("Ore veins a new game starts with, in order. Also the cards used to load saved veins.")]
        [SerializeField] private List<OreVeinDefinition> _startingVeins = new List<OreVeinDefinition>();

        private readonly Dictionary<string, OreVeinDefinition> _cards = new Dictionary<string, OreVeinDefinition>(StringComparer.Ordinal);

        /// <summary>The running mining system, or null before start / after shutdown.</summary>
        public static MiningSystem Current { get; private set; }

        /// <summary>All ore veins (null before start).</summary>
        public OreVeins Veins { get; private set; }

        public IReadOnlyList<OreVeinDefinition> StartingVeins => _startingVeins;

        public string SystemName => "Mining";

        public int InitOrder => SystemInitOrder.Domains;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Current = null;
        }

        public void Initialize()
        {
            if (GameBootstrap.Instance == null)
            {
                throw new InvalidOperationException("MiningSystem needs the running GameBootstrap (events and ids).");
            }
            _cards.Clear();
            var errors = new List<string>();
            foreach (OreVeinDefinition card in _startingVeins)
            {
                if (card == null)
                {
                    errors.Add("A starting vein entry is empty.");
                    continue;
                }
                List<string> cardErrors = card.Validate();
                if (cardErrors.Count > 0)
                {
                    errors.Add(card.name + ": " + string.Join(" ", cardErrors));
                    continue;
                }
                if (_cards.TryGetValue(card.DefinitionId, out OreVeinDefinition other) && other != card)
                {
                    errors.Add("Two different vein cards use the key '" + card.DefinitionId + "'.");
                    continue;
                }
                _cards[card.DefinitionId] = card;
            }
            if (errors.Count > 0)
            {
                throw new InvalidOperationException("Starting veins are invalid: " + string.Join(" ", errors));
            }

            GameBootstrap bootstrap = GameBootstrap.Instance;
            Veins = new OreVeins(bootstrap.Events, _startingVeins, () => bootstrap.Ids.Next(EntityKind.OreVein), FindCard);
            Current = this;
            GameLog.Info(LogCategory, "Mining ready: " + Veins.Count + " ore veins.", this);
        }

        public void Shutdown()
        {
            if (Current == this)
            {
                Current = null;
            }
            Veins = null;
        }

        private OreVeinDefinition FindCard(string definitionId)
        {
            return definitionId != null && _cards.TryGetValue(definitionId, out OreVeinDefinition card) ? card : null;
        }
    }
}
