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
    /// carry requests from STEP 078–080. STEP 077: work spot reservations (<see cref="Reservations"/>) and the gate that makes test-drive
    /// trucks reserve the loading / unloading spot on the route or line up behind it (plugged into VehicleSystem.RouteSpots, where the workers' test drives find it). STEP 078: <see cref="Loading"/> loads trucks at the loading spot. STEP 079: <see cref="Unloading"/> unloads them into the crusher hopper at the unloading spot.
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

        [Tooltip("Raw ore loaded into a truck per game minute at the loading spot, kg (STEP 078: 1,000 kg = a 10 t truck in 10 minutes).")]
        [Range(100, 10000)] [SerializeField] private int _loadKilogramsPerMinute = 1000;

        [Tooltip("Raw ore unloaded from a truck into the crusher hopper per game minute at the unloading spot, kg (STEP 079: 2,000 kg = 10 t in 5 minutes).")]
        [Range(100, 10000)] [SerializeField] private int _unloadKilogramsPerMinute = 2000;

        private TruckRoute _route;

        private StorageSetup _hopperSetup;

        /// <summary>The running logistics system (set after start, cleared at shutdown).</summary>
        public static LogisticsSystem Current { get; private set; }

        /// <summary>Transport requests (valid after start).</summary>
        public TransportRequests Requests { get; private set; }

        /// <summary>Automatic requests (valid after start).</summary>
        public TransportPlanner Planner { get; private set; }

        /// <summary>Work spot reservations and lines (STEP 077, valid after start; the only place spots are handed out).</summary>
        public SpotReservations Reservations { get; private set; }

        /// <summary>The test route's spot gate (STEP 077, valid after start).</summary>
        public RouteSpotGate SpotGate { get; private set; }

        /// <summary>Truck loading at the loading spot (STEP 078, valid after start; the only place trucks are loaded).</summary>
        public TruckLoading Loading { get; private set; }

        /// <summary>Truck unloading into the crusher hopper at the unloading spot (STEP 079, valid after start; the only place trucks are unloaded).</summary>
        public TruckUnloading Unloading { get; private set; }

        /// <summary>STEP 080: haul jobs and the Auto haul switches (the only place trucks take and deliver requests).</summary>
        public TruckHauls Hauls { get; private set; }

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
            Reservations = new SpotReservations();
            Loading = new TruckLoading(inventory.Inventory, () => SourceStorageId, TruckStorage, inventory.NewTransactionId, _loadKilogramsPerMinute);
            Unloading = new TruckUnloading(inventory.Inventory, () => HopperStorageId, TruckStorage, inventory.NewTransactionId, _unloadKilogramsPerMinute);
            SpotGate = new RouteSpotGate(Reservations, SpotAtRoutePoint, Loading, Unloading);
            VehicleSystem.Current.RouteSpots = SpotGate; // the workers' test drives read it from there
            Hauls = new TruckHauls(Requests, IsTruck);
            GameBootstrap.Instance?.Saves.Register(Requests, Hauls); // STEP 107: part of the save file
            VehicleSystem.Current.Hauls = Hauls; // STEP 080: the workers' trucks read it from there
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
            if (VehicleSystem.Current != null && VehicleSystem.Current.RouteSpots == SpotGate)
            {
                VehicleSystem.Current.RouteSpots = null;
            }
            if (VehicleSystem.Current != null && VehicleSystem.Current.Hauls == Hauls)
            {
                VehicleSystem.Current.Hauls = null;
            }
            Hauls = null;
            SpotGate = null;
            Reservations = null;
            Loading = null;
            Unloading = null;
        }

        /// <summary>Adds the empty crusher hopper when the inventory has none (save from before STEP 076).</summary>
        public void EnsureHopper()
        {
            if (InventorySystem.Current != null)
            {
                TransportStorages.EnsureHopper(InventorySystem.Current.Inventory, _hopperSetup);
            }
        }

        /// <summary>The work spot on route point <paramref name="index"/> of the scene's truck route, or null (STEP 077).</summary>
        public TransportSpot SpotAtRoutePoint(int index)
        {
            if (_route == null)
            {
                _route = FindAnyObjectByType<TruckRoute>();
            }
            Transform point = _route != null ? _route.PointTransformAt(index) : null;
            return point != null && point.TryGetComponent(out TransportSpot spot) ? spot : null; // STEP 130: TryGetComponent makes no garbage in the editor
        }

        // The storage holding a truck's load (its tank storage), or None.
        private static GameId TruckStorage(GameId truckId) =>
            VehicleSystem.Current != null && VehicleSystem.Current.Fleet != null && VehicleSystem.Current.Fleet.TryGet(truckId, out EquipmentState e)
                ? e.TankStorageId : GameId.None;

        // An owned dump truck (STEP 080: only those switch Auto haul on).
        private static bool IsTruck(GameId id) =>
            VehicleSystem.Current != null && VehicleSystem.Current.Fleet != null && VehicleSystem.Current.Fleet.TryGet(id, out EquipmentState e)
            && e.Model != null && e.Model.Category == EquipmentCategory.DumpTruck;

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
