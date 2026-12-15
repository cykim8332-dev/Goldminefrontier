using System;
using System.Collections.Generic;
using GoldMineFrontier.Core;
using GoldMineFrontier.Data;
using GoldMineFrontier.Economy;
using UnityEngine;

namespace GoldMineFrontier.Vehicles
{
    /// <summary>
    /// Vehicles and equipment system (STEP 068). Put it on a child of GameBootstrap; it starts with the domains (InitOrder Domains + 10).
    /// Checks the equipment cards listed in the Inspector at game start (an invalid list stops the game with an error) and offers them
    /// as <see cref="Models"/>. STEP 069: owned equipment in <see cref="Fleet"/> (fuel tanks in the central inventory, ids from the game id generator). STEP 070: buying through <see cref="Purchase"/> (paid from the wallet, parked at the Inspector parking spots). STEP 075: fuel, wear and repair through <see cref="Service"/>.
    /// (장비 시스템: 게임 시작 때 장비 카드 목록을 검사하고 Models로 제공)
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class VehicleSystem : MonoBehaviour, IGameSystem
    {
        private const string LogCategory = "Vehicles";

        [Tooltip("Equipment models the player can buy (STEP 068: Basic Excavator, Basic Dump Truck).")]
        [SerializeField] private List<EquipmentDefinition> _models = new List<EquipmentDefinition>();

        [Tooltip("Where bought equipment is parked, filled in order (STEP 070: 6 places near the ore storage).")]
        [SerializeField] private List<ParkingSpot> _parkingSpots = new List<ParkingSpot>();

        [Header("Fuel, wear and repair (STEP 075)")]
        [Tooltip("Cost of a full repair in percent of the machine's price (less when less worn).")]
        [Range(0, 100)] [SerializeField] private int _repairPercentOfPrice = 20;

        [Tooltip("Below this durability a running machine may break down at random (and the window warns).")]
        [Min(0)] [SerializeField] private int _breakdownBelowDurability = 30;

        [Tooltip("Breakdown chance per running hour for each durability point below the line, in permille (5 = 0.5%).")]
        [Range(0, 1000)] [SerializeField] private int _breakdownPermillePerPointHour = 5;

        [Tooltip("Litres moved from the fuel tank building into a machine standing at its parking spot each game minute.")]
        [Min(0)] [SerializeField] private float _autoRefuelLitersPerMinute = 4f;

        [Tooltip("Litres bought with one press in the fuel tank window.")]
        [Min(1)] [SerializeField] private float _fuelPackLiters = 100f;

        [Tooltip("Price of one fuel pack in dollars.")]
        [Min(0)] [SerializeField] private long _fuelPackPrice = 150;

        [Tooltip("Seed of the random breakdowns (the same seed gives the same breakdowns).")]
        [SerializeField] private long _breakdownSeed = 75;

        /// <summary>The running vehicle system (set after start, cleared at shutdown).</summary>
        public static VehicleSystem Current { get; private set; }

        /// <summary>The checked equipment models (valid after start).</summary>
        public EquipmentModels Models { get; private set; }

        /// <summary>Owned equipment (STEP 069, valid after start; after loading nothing else is needed — states are restored as saved).</summary>
        public EquipmentFleet Fleet { get; private set; }

        /// <summary>Equipment upkeep for the central operating cost ledger (STEP 087; null before start).</summary>
        public EquipmentUpkeepSource Upkeep { get; private set; }

        /// <summary>Buying equipment (STEP 070, valid after start; the only way to buy).</summary>
        public EquipmentPurchase Purchase { get; private set; }

        /// <summary>Upgrading machines (STEP 097; null before start).</summary>
        public EquipmentUpgrades Upgrades { get; private set; }

        /// <summary>Fuel, wear and repair (STEP 075, valid after start; the only place that refuels and repairs).</summary>
        public EquipmentService Service { get; private set; }

        /// <summary>
        /// STEP 077: the work spots on the test route — set by the logistics system, read by the workers' test drives (null = plain route
        /// points). Lives here because both may use Vehicles but not each other.
        /// </summary>
        public IRouteSpotGate RouteSpots { get; set; }

        /// <summary>
        /// STEP 080: haul jobs and the Auto haul switches — set by the logistics system, read by the workers' trucks (null = no auto haul).
        /// </summary>
        public IHaulDispatch Hauls { get; set; }

        public string SystemName => "Vehicles";

        public int InitOrder => SystemInitOrder.Domains + 10;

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
                throw new InvalidOperationException("VehicleSystem needs the running GameBootstrap (events and ids).");
            }
            var errors = new List<string>();
            EquipmentModels models = EquipmentModels.TryCreate(_models, errors);
            if (InventorySystem.Current == null || InventorySystem.Current.Inventory == null)
            {
                errors.Add("Vehicles need the running InventorySystem (fuel tanks are storages).");
            }
            if (EconomySystem.Current == null || EconomySystem.Current.Wallet == null)
            {
                errors.Add("Vehicles need the running EconomySystem (buying pays from the wallet).");
            }
            if (_parkingSpots.Count == 0)
            {
                errors.Add("No parking spots for bought equipment.");
            }
            for (int i = 0; i < _parkingSpots.Count; i++)
            {
                if (_parkingSpots[i] == null)
                {
                    errors.Add("Parking spot " + i + " is empty.");
                    continue;
                }
                _parkingSpots[i].Validate(errors, i);
            }
            if (models != null)
            {
                // STEP 071: a machine driving back must always find a free spot, so every machine the player may own needs one.
                int maxOwned = 0;
                foreach (EquipmentDefinition card in models.Cards)
                {
                    maxOwned += card.MaxOwned;
                }
                if (maxOwned > _parkingSpots.Count)
                {
                    errors.Add("Only " + _parkingSpots.Count + " parking spots for up to " + maxOwned + " owned machines.");
                }
            }
            ResourceUnits.TryFromDisplayNearest(_autoRefuelLitersPerMinute, out long refuelMl);
            ResourceUnits.TryFromDisplayNearest(_fuelPackLiters, out long packMl);
            var rules = new ServiceRules(_repairPercentOfPrice, _breakdownBelowDurability, _breakdownPermillePerPointHour, refuelMl, packMl, _fuelPackPrice);
            rules.IsValid(errors);
            if (errors.Count > 0)
            {
                throw new InvalidOperationException("Vehicle setup is invalid: " + string.Join(" ", errors));
            }
            Models = models;
            Fleet = new EquipmentFleet(bootstrap.Events, models, InventorySystem.Current.Inventory, () => bootstrap.Ids.Next(EntityKind.Equipment));
            GameBootstrap.Instance?.Saves.Register(Fleet); // STEP 107: part of the save file
            Purchase = new EquipmentPurchase(Fleet, models, EconomySystem.Current.Wallet, EconomySystem.Current.NewTransactionId, _parkingSpots, bootstrap.Events);
            Upgrades = new EquipmentUpgrades(Fleet, InventorySystem.Current.Inventory, EconomySystem.Current.Wallet, EconomySystem.Current.NewTransactionId, bootstrap.Events);
            Service = new EquipmentService(Fleet, InventorySystem.Current.Inventory, EconomySystem.Current.Wallet, EconomySystem.Current.NewTransactionId,
                InventorySystem.Current.NewTransactionId, _parkingSpots, rules, new GameRandom(unchecked((ulong)_breakdownSeed)), bootstrap.Events);
            Upkeep = new EquipmentUpkeepSource(Fleet);
            EconomySystem.Current.OperatingCosts?.AddSource(Upkeep); // STEP 087: upkeep billed at midnight
            Current = this;
            GameLog.Info(LogCategory, "Vehicles ready: " + Models.Count + " equipment model(s), " + _parkingSpots.Count + " parking spot(s).", this);
        }

        public void Shutdown()
        {
            if (Current == this)
            {
                Current = null;
            }
            EconomySystem.Current?.OperatingCosts?.RemoveSource(Upkeep);
            Upkeep = null;
            Service?.Dispose();
            Service = null;
            RouteSpots = null;
            Hauls = null;
            Models = null;
            Fleet = null;
            Purchase = null;
            Upgrades = null;
        }
    }
}
