using System;
using System.Collections.Generic;
using GoldMineFrontier.Core;
using GoldMineFrontier.Data;
using GoldMineFrontier.Economy;
using UnityEngine;

namespace GoldMineFrontier.Construction
{
    /// <summary>
    /// The construction system (STEP 090). Put it on a child of GameBootstrap; it starts after the domains (InitOrder Construction).
    /// Keeps the <see cref="Buildings"/> list: at start every <see cref="PlacedBuilding"/> in the scene is added (in name order, so ids
    /// are the same every run) with a new Building id, linked to its inventory storage (the starting storage built from the same card)
    /// and remembered as the new-game list. From then on the daily building costs are the cards of the buildings on this list
    /// (developer decision: gold plant $15 and guard post $5 join the $45 of the storages and the crusher). Grid, preview, building,
    /// moving and upgrades follow in STEP 091–097.
    /// (건설 시스템: 장면의 건물을 목록에 등록·ID 발급·저장소 연결, 시설 운영비를 목록 기준으로)
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ConstructionSystem : MonoBehaviour, IGameSystem
    {
        private const string LogCategory = "Construction";

        [Tooltip("Every building card the game knows (for loading saves and, later, the build menu). Cards of placed buildings are added by themselves.")]
        [SerializeField] private List<BuildingDefinition> _cards = new List<BuildingDefinition>();

        private readonly Dictionary<string, BuildingDefinition> _cardsById = new Dictionary<string, BuildingDefinition>();
        private readonly List<PlacedBuilding> _placed = new List<PlacedBuilding>();

        /// <summary>The running construction system, or null before start / after shutdown.</summary>
        public static ConstructionSystem Current { get; private set; }

        /// <summary>The buildings in the mine (null before start).</summary>
        public BuildingRegistry Buildings { get; private set; }

        /// <summary>The known building cards by definition id.</summary>
        public IReadOnlyDictionary<string, BuildingDefinition> Cards => _cardsById;

        public string SystemName => "Construction";

        public int InitOrder => SystemInitOrder.Construction;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Current = null;
        }

        public void Initialize()
        {
            if (GameBootstrap.Instance == null)
            {
                throw new InvalidOperationException("ConstructionSystem needs the running GameBootstrap (ids).");
            }
            _cardsById.Clear();
            _placed.Clear();
            _placed.AddRange(FindObjectsByType<PlacedBuilding>(FindObjectsInactive.Exclude, FindObjectsSortMode.None));
            _placed.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            var errors = new List<string>();
            foreach (BuildingDefinition card in _cards)
            {
                AddCard(card, errors);
            }
            foreach (PlacedBuilding placed in _placed)
            {
                if (placed.Card == null)
                {
                    errors.Add("Placed building \"" + placed.name + "\" has no card.");
                    continue;
                }
                AddCard(placed.Card, errors);
            }
            if (errors.Count > 0)
            {
                throw new InvalidOperationException("Building cards are invalid: " + string.Join(" ", errors));
            }

            Buildings = new BuildingRegistry(id => _cardsById.TryGetValue(id, out BuildingDefinition card) ? card : null);
            IdGenerator ids = GameBootstrap.Instance.Ids;
            var names = new List<string>();
            foreach (PlacedBuilding placed in _placed)
            {
                GameId id = ids.Next(EntityKind.Building);
                BuildingResult result = Buildings.TryAdd(id, placed.Card, placed.OriginCell, placed.Rotation, FindStorageOf(placed.Card),
                    out BuildingState building);
                if (result != BuildingResult.Success)
                {
                    throw new InvalidOperationException("Cannot add placed building \"" + placed.name + "\": " + result + ".");
                }
                placed.SetId(id);
                names.Add(building.Card.DisplayName + " " + id + " at " + building.Cell);
            }
            Buildings.RememberAsNewGame();
            Buildings.NewGameStorage = FindStorageOf;

            // The daily building costs now come from this list (it includes buildings without a storage).
            BuildingCostSource costs = InventorySystem.Current != null ? InventorySystem.Current.BuildingCosts : null;
            if (costs != null)
            {
                costs.Buildings = () => Buildings.Cards;
            }
            Current = this;
            GameLog.Info(LogCategory, Buildings.Count + " buildings registered (" + string.Join(", ", names) + "); building costs $"
                + (costs != null ? costs.CostPerDay : 0) + " a day.", this);
        }

        public void Shutdown()
        {
            BuildingCostSource costs = InventorySystem.Current != null ? InventorySystem.Current.BuildingCosts : null;
            if (costs != null)
            {
                costs.Buildings = null; // back to the starting storages' cards
            }
            if (Current == this)
            {
                Current = null;
            }
            Buildings = null;
            _placed.Clear();
        }

        /// <summary>The placed building object of a building id, or null.</summary>
        public PlacedBuilding FindPlaced(GameId id)
        {
            foreach (PlacedBuilding placed in _placed)
            {
                if (placed != null && placed.Id == id)
                {
                    return placed;
                }
            }
            return null;
        }

        /// <summary>
        /// Links a placed building object that appeared after start (the scene loaded again) to the building on the list with the same
        /// card, cell and facing. False when there is none (it stays without an id and a warning is logged).
        /// </summary>
        internal bool Bind(PlacedBuilding placed)
        {
            if (Buildings == null || placed == null || placed.Card == null)
            {
                return false;
            }
            _placed.RemoveAll(p => p == null);
            RefreshStorages();
            Vector2Int cell = placed.OriginCell;
            foreach (BuildingState building in Buildings.Buildings)
            {
                if (building.Card == placed.Card && building.Cell == cell && building.Rotation == placed.Rotation && FindPlaced(building.Id) == null)
                {
                    placed.SetId(building.Id);
                    _placed.Add(placed);
                    return true;
                }
            }
            GameLog.Warning(LogCategory, "Placed building \"" + placed.name + "\" is not on the building list (" + placed.Card.DisplayName
                + " at " + cell + ").", placed);
            return false;
        }

        internal void Unbind(PlacedBuilding placed) => _placed.Remove(placed);

        /// <summary>
        /// Links again every storing building whose storage is gone from the inventory (the inventory started a new game and made its
        /// storages with new ids) to the storage built from its card.
        /// </summary>
        public void RefreshStorages()
        {
            Inventory stock = InventorySystem.Current != null ? InventorySystem.Current.Inventory : null;
            if (Buildings == null || stock == null)
            {
                return;
            }
            foreach (BuildingState building in Buildings.Buildings)
            {
                if (building.Card.StoredResources.Count > 0 && !stock.HasStorage(building.StorageId))
                {
                    building.StorageId = FindStorageOf(building.Card);
                }
            }
        }

        private void AddCard(BuildingDefinition card, List<string> errors)
        {
            if (card == null)
            {
                errors.Add("A building card entry is empty.");
                return;
            }
            if (_cardsById.TryGetValue(card.DefinitionId, out BuildingDefinition known))
            {
                if (known != card)
                {
                    errors.Add("Two building cards use the id \"" + card.DefinitionId + "\".");
                }
                return;
            }
            foreach (string error in card.Validate())
            {
                errors.Add(card.name + ": " + error);
            }
            _cardsById[card.DefinitionId] = card;
        }

        // The storage the inventory built from this card (its starting storage, matched by name), or None.
        private static GameId FindStorageOf(BuildingDefinition card)
        {
            InventorySystem inventory = InventorySystem.Current;
            if (inventory == null || inventory.Inventory == null || card.StoredResources.Count == 0)
            {
                return GameId.None;
            }
            foreach (StartingStorage starting in inventory.StartingStorages)
            {
                if (starting == null || starting.Building != card)
                {
                    continue;
                }
                foreach (GameId storage in inventory.Inventory.StorageIds)
                {
                    if (inventory.Inventory.GetName(storage) == starting.Name)
                    {
                        return storage;
                    }
                }
            }
            return GameId.None;
        }
    }
}
