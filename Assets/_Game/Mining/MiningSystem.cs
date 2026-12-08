using System;
using System.Collections.Generic;
using GoldMineFrontier.Core;
using GoldMineFrontier.Data;
using UnityEngine;

namespace GoldMineFrontier.Mining
{
    /// <summary>
    /// Mining system (STEP 046). Put it on a child of GameBootstrap; it starts with the domains (InitOrder Domains).
    /// Creates <see cref="OreVeins"/> from the vein sites listed in the Inspector (TestMine: test_a, test_b).
    /// Each vein gets its own OreVein id; other systems keep only that id (PROJECT_STRUCTURE 4.6).
    /// Scene vein objects (<see cref="OreVeinView"/>) find their state by the same site key (STEP 047).
    /// (채굴 시스템: Inspector의 광맥 카드로 광맥 상태를 만들고, 광맥마다 고유 ID를 발급)
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MiningSystem : MonoBehaviour, IGameSystem
    {
        private const string LogCategory = "Mining";

        [Tooltip("Ore vein sites a new game starts with, in order. Their cards are also used to load saved veins.")]
        [SerializeField] private List<VeinSite> _startingVeins = new List<VeinSite>();

        private readonly Dictionary<string, OreVeinDefinition> _cards = new Dictionary<string, OreVeinDefinition>(StringComparer.Ordinal);

        /// <summary>The running mining system, or null before start / after shutdown.</summary>
        public static MiningSystem Current { get; private set; }

        /// <summary>All ore veins (null before start).</summary>
        public OreVeins Veins { get; private set; }

        public IReadOnlyList<VeinSite> StartingVeins => _startingVeins;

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
            var siteKeys = new HashSet<string>(StringComparer.Ordinal);
            foreach (VeinSite site in _startingVeins)
            {
                if (site == null)
                {
                    errors.Add("A starting vein entry is empty.");
                    continue;
                }
                int before = errors.Count;
                site.Validate(errors);
                if (errors.Count > before)
                {
                    continue;
                }
                if (!siteKeys.Add(site.SiteKey))
                {
                    errors.Add("Two starting veins use the site key '" + site.SiteKey + "'.");
                    continue;
                }
                OreVeinDefinition card = site.Definition;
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
