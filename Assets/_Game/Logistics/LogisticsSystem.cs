using System;
using System.Collections.Generic;
using System.Linq;
using GoldMineFrontier.Core;
using GoldMineFrontier.Data;
using GoldMineFrontier.Economy;
using GoldMineFrontier.Vehicles;
using UnityEngine;

namespace GoldMineFrontier.Logistics
{
    /// <summary>
    /// Logistics system (STEP 076). Put it on a child of GameBootstrap; it starts after the workers (InitOrder DependentDomains + 20).
    /// Holds the transport request list (<see cref="Requests"/>, the only place requests change) and the planner that makes requests by
    /// itself from the ore storage to the crusher hopper, one dump-truck load each (developer decisions). Nothing moves yet: trucks
    /// carry requests from STEP 078–080.
    /// (물류 시스템: 운송 요청 목록과 자동 요청 — 광석 저장소 → 쇄석기, 트럭 한 대 분량)
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class LogisticsSystem : MonoBehaviour, IGameSystem
    {
        private const string LogCategory = "Logistics";

        [Tooltip("Name of the crusher's starting storage in the InventorySystem (its raw-ore hopper).")]
        [SerializeField] private string _crusherHopperName = "쇄석기";

        [Tooltip("Most automatic requests waiting at once on the ore storage → crusher route.")]
        [Range(1, 10)] [SerializeField] private int _maxAutoRequests = 3;

        private StorageSetup _hopperSetup;

        /// <summary>The running logistics system (set after start, cleared at shutdown).</summary>
        public static LogisticsSystem Current { get; private set; }

        /// <summary>Transport requests (valid after start).</summary>
        public TransportRequests Requests { get; private set; }

        /// <summary>Automatic requests (valid after start).</summary>
        public TransportPlanner Planner { get; private set; }

        public string SystemName => "Logistics";

        public int InitOrder => SystemInitOrder.DependentDomains + 20;

        /// <summary>The crusher hopper (raw ore going in), or None.</summary>
        public GameId HopperStorageId =>
            InventorySystem.Current != null ? TransportStorages.FindHopper(InventorySystem.Current.Inventory, _crusherHopperName) : GameId.None;

        /// <summary>The ore storage requests start from, or None.</summary>
        public GameId SourceStorageId =>
            InventorySystem.Current != null
                ? TransportStorages.FindOreSource(InventorySystem.Current.Inventory, HopperStorageId, IsMachineStorage)
                : GameId.None;

        /// <summary>True for the crusher hopper (STEP 076: the top bar leaves it out of its ore total, like truck beds).</summary>
        public bool IsHopper(GameId storageId) => storageId.IsValid && storageId == HopperStorageId;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Current = null;
        }

        public void Initialize()
        {
            GameBootstrap bootstrap = GameBootstrap.Instance;
            if (bootstrap == null)
            {
                throw new InvalidOperationException("LogisticsSystem needs the running GameBootstrap (events and ids).");
            }
            var errors = new List<string>();
            InventorySystem inventory = InventorySystem.Current;
            if (inventory == null || inventory.Inventory == null)
            {
                errors.Add("Logistics needs the running InventorySystem (requests move stock between storages).");
            }
            if (VehicleSystem.Current == null || VehicleSystem.Current.Models == null)
            {
                errors.Add("Logistics needs the running VehicleSystem (one request = one dump-truck load).");
            }
            else if (TruckLoad() <= 0)
            {
                errors.Add("No dump truck model with a load capacity.");
            }
            if (inventory != null)
            {
                foreach (StartingStorage starting in inventory.StartingStorages)
                {
                    if (starting != null && starting.Name == _crusherHopperName)
                    {
                        _hopperSetup = starting.ToSetup(errors);
                    }
                }
                if (_hopperSetup == null)
                {
                    errors.Add("No starting storage named '" + _crusherHopperName + "' for the crusher hopper.");
                }
                else if (!_hopperSetup.Resources.Contains(ResourceType.RawOre))
                {
                    errors.Add("The crusher hopper '" + _crusherHopperName + "' cannot hold raw ore.");
                }
            }
            if (errors.Count > 0)
            {
                throw new InvalidOperationException("Logistics setup is invalid: " + string.Join(" ", errors));
            }
            Requests = new TransportRequests(bootstrap.Events, inventory.Inventory, () => bootstrap.Ids.Next(EntityKind.TransportRequest), EnsureHopper);
            EnsureHopper();
            Planner = new TransportPlanner(Requests, inventory.Inventory, () => SourceStorageId, () => HopperStorageId, TruckLoad,
                _maxAutoRequests, bootstrap.Events);
            Current = this;
            GameLog.Info(LogCategory, "Logistics ready: ore storage → crusher, " + ResourceUnits.Format(ResourceType.RawOre, TruckLoad())
                + " per request, up to " + _maxAutoRequests + " waiting.", this);
        }

        public void Shutdown()
        {
            if (Current == this)
            {
                Current = null;
            }
            Planner?.Dispose();
            Planner = null;
            Requests = null;
        }

        /// <summary>Adds the empty crusher hopper when the inventory has none (save from before STEP 076).</summary>
        public void EnsureHopper()
        {
            if (InventorySystem.Current != null)
            {
                TransportStorages.EnsureHopper(InventorySystem.Current.Inventory, _hopperSetup);
            }
        }

        private static bool IsMachineStorage(GameId id) =>
            VehicleSystem.Current != null && VehicleSystem.Current.Fleet != null && VehicleSystem.Current.Fleet.IsMachineStorage(id);

        // One dump truck load (developer decision), from the first dump truck card.
        private static long TruckLoad()
        {
            if (VehicleSystem.Current == null || VehicleSystem.Current.Models == null)
            {
                return 0;
            }
            foreach (EquipmentDefinition card in VehicleSystem.Current.Models.Cards)
            {
                if (card != null && card.Category == EquipmentCategory.DumpTruck && card.CapacityKilograms > 0)
                {
                    return card.CapacityKilograms;
                }
            }
            return 0;
        }
    }
}
