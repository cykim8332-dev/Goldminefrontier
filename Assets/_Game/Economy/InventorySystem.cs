using System;
using System.Collections.Generic;
using GoldMineFrontier.Core;
using GoldMineFrontier.Data;
using UnityEngine;

namespace GoldMineFrontier.Economy
{
    /// <summary>
    /// Central inventory system (STEP 042). Put it on a child of GameBootstrap; it starts right after the economy
    /// (InitOrder Economy + 10). Creates the <see cref="Inventory"/> with the storages listed in the Inspector
    /// (TestMine: gold vault, ore storage, fuel tank — developer decision). Other systems change stock only through
    /// <see cref="Inventory"/> (rule 33), using <see cref="NewTransactionId"/> for each request.
    /// (중앙 재고 시스템: Inspector의 시작 저장소로 재고를 만들고, 거래 번호를 발급)
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class InventorySystem : MonoBehaviour, IGameSystem
    {
        private const string LogCategory = "Inventory";

        [Tooltip("Storages a new game starts with.")]
        [SerializeField] private List<StartingStorage> _startingStorages = new List<StartingStorage>();

        /// <summary>The running inventory system, or null before start / after shutdown.</summary>
        public static InventorySystem Current { get; private set; }

        /// <summary>All stock (null before start).</summary>
        public Inventory Inventory { get; private set; }

        public IReadOnlyList<StartingStorage> StartingStorages => _startingStorages;

        private BuildingCostSource _buildingCosts;

        /// <summary>Building operating costs per day (STEP 087; null before start).</summary>
        public BuildingCostSource BuildingCosts => _buildingCosts;

        // The buildings of the storages in use (cards of the starting storages).
        private IEnumerable<BuildingDefinition> BuildingsInUse()
        {
            foreach (StartingStorage starting in _startingStorages)
            {
                if (starting != null && starting.Building != null)
                {
                    yield return starting.Building;
                }
            }
        }

        public string SystemName => "Inventory";

        public int InitOrder => SystemInitOrder.Economy + 10;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Current = null;
        }

        public void Initialize()
        {
            if (GameBootstrap.Instance == null)
            {
                throw new InvalidOperationException("InventorySystem needs the running GameBootstrap (events and ids).");
            }
            var errors = new List<string>();
            var setups = new List<StorageSetup>();
            foreach (StartingStorage starting in _startingStorages)
            {
                if (starting == null)
                {
                    errors.Add("A starting storage entry is empty.");
                    continue;
                }
                StorageSetup setup = starting.ToSetup(errors);
                if (setup != null)
                {
                    setups.Add(setup);
                }
            }
            if (errors.Count > 0)
            {
                throw new InvalidOperationException("Starting storages are invalid: " + string.Join(" ", errors));
            }
            GameBootstrap bootstrap = GameBootstrap.Instance;
            Inventory = new Inventory(bootstrap.Events, setups, () => bootstrap.Ids.Next(EntityKind.Storage));
            GameBootstrap.Instance?.Saves.Register(Inventory); // STEP 107: part of the save file
            // STEP 087: the buildings' daily operating costs go to the central ledger
            _buildingCosts = new BuildingCostSource(BuildingsInUse);
            EconomySystem.Current?.OperatingCosts?.AddSource(_buildingCosts);
            Current = this;
            GameLog.Info(LogCategory, "Inventory ready: " + Inventory.StorageCount + " storages.", this);
        }

        public void Shutdown()
        {
            EconomySystem.Current?.OperatingCosts?.RemoveSource(_buildingCosts);
            _buildingCosts = null;
            if (Current == this)
            {
                Current = null;
            }
            Inventory = null;
        }

        /// <summary>A new, never-used transaction id for one stock change (keep it to retry the same request).</summary>
        public GameId NewTransactionId()
        {
            if (GameBootstrap.Instance == null)
            {
                throw new InvalidOperationException("Transaction ids need the running GameBootstrap.");
            }
            return GameBootstrap.Instance.Ids.Next(EntityKind.Transaction);
        }

        /// <summary>A new, never-used id for an ore batch (STEP 050).</summary>
        public GameId NewBatchId()
        {
            if (GameBootstrap.Instance == null)
            {
                throw new InvalidOperationException("Batch ids need the running GameBootstrap.");
            }
            return GameBootstrap.Instance.Ids.Next(EntityKind.OreBatch);
        }

        /// <summary>First storage that holds <paramref name="type"/> (e.g. the gold vault), or None.</summary>
        public GameId FindStorageFor(ResourceType type)
        {
            if (Inventory == null)
            {
                return GameId.None;
            }
            for (int i = 0; i < Inventory.StorageCount; i++)
            {
                GameId id = Inventory.StorageIdAt(i);
                if (Inventory.Holds(id, type))
                {
                    return id;
                }
            }
            return GameId.None;
        }
    }
}
