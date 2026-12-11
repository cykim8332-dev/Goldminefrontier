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
    /// as <see cref="Models"/>. STEP 069: owned equipment in <see cref="Fleet"/> (fuel tanks in the central inventory, ids from the game id generator). STEP 070: buying through <see cref="Purchase"/> (paid from the wallet, parked at the Inspector parking spots).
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

        /// <summary>The running vehicle system (set after start, cleared at shutdown).</summary>
        public static VehicleSystem Current { get; private set; }

        /// <summary>The checked equipment models (valid after start).</summary>
        public EquipmentModels Models { get; private set; }

        /// <summary>Owned equipment (STEP 069, valid after start; after loading nothing else is needed — states are restored as saved).</summary>
        public EquipmentFleet Fleet { get; private set; }

        /// <summary>Buying equipment (STEP 070, valid after start; the only way to buy).</summary>
        public EquipmentPurchase Purchase { get; private set; }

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
            if (errors.Count > 0)
            {
                throw new InvalidOperationException("Vehicle setup is invalid: " + string.Join(" ", errors));
            }
            Models = models;
            Fleet = new EquipmentFleet(bootstrap.Events, models, InventorySystem.Current.Inventory, () => bootstrap.Ids.Next(EntityKind.Equipment));
            Purchase = new EquipmentPurchase(Fleet, models, EconomySystem.Current.Wallet, EconomySystem.Current.NewTransactionId, _parkingSpots, bootstrap.Events);
            Current = this;
            GameLog.Info(LogCategory, "Vehicles ready: " + Models.Count + " equipment model(s), " + _parkingSpots.Count + " parking spot(s).", this);
        }

        public void Shutdown()
        {
            if (Current == this)
            {
                Current = null;
            }
            Models = null;
            Fleet = null;
            Purchase = null;
        }
    }
}
