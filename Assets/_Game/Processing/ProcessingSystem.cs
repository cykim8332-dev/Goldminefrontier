using System;
using System.Collections.Generic;
using System.Linq;
using GoldMineFrontier.Core;
using GoldMineFrontier.Economy;
using UnityEngine;

namespace GoldMineFrontier.Processing
{
    /// <summary>
    /// Processing system (STEP 083). Put it on a child of GameBootstrap; it starts with the domains (InitOrder Domains + 20).
    /// Runs the crusher (<see cref="Crusher"/>) and, from STEP 084, the gold plant (<see cref="GoldPlant"/> — 85% of the gold in 1 t of crushed ore per game minute into the gold vault): every game minute it turns up to 1 t of the hopper's raw ore into crushed ore in the
    /// crusher's own 20 t output (developer decisions). Gold processing takes from that output from STEP 084.
    /// (가공 시스템: 쇄석기 — 게임 1분마다 투입구 원광석을 가공 광석으로)
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ProcessingSystem : MonoBehaviour, IGameSystem
    {
        private const string LogCategory = "Processing";

        [Tooltip("Name of the crusher's starting storage in the InventorySystem (raw-ore hopper and crushed-ore output).")]
        [SerializeField] private string _crusherStorageName = "쇄석기";

        [Tooltip("Raw ore crushed per game minute, kg (STEP 083: 1,000 kg = a 10 t truck load in 10 minutes).")]
        [Range(100, 10000)] [SerializeField] private int _crushKilogramsPerMinute = 1000;

        [Tooltip("Crushed ore the gold plant processes per game minute, kg (STEP 084: 1,000 kg, the same as the crusher).")]
        [Range(100, 10000)] [SerializeField] private int _goldKilogramsPerMinute = 1000;

        [Tooltip("Gold recovery, permille (STEP 084: 850 = 85%). 1 to 1,000.")]
        [SerializeField] private int _recoveryPermille = 850;

        [Tooltip("Power cost of crushing, dollars per tonne (STEP 087: $2).")]
        [Range(0, 1000)] [SerializeField] private int _crushPowerDollarsPerTonne = 2;

        [Tooltip("Power cost of the gold plant, dollars per tonne (STEP 087: $3).")]
        [Range(0, 1000)] [SerializeField] private int _plantPowerDollarsPerTonne = 3;

        private long _outputCapacity;

        /// <summary>The running processing system, or null before start / after shutdown.</summary>
        public static ProcessingSystem Current { get; private set; }

        /// <summary>The crusher (valid after start; the only place raw ore is crushed).</summary>
        public CrusherWork Crusher { get; private set; }

        /// <summary>The gold plant (STEP 084, valid after start; the only place gold is extracted from ore).</summary>
        public GoldPlantWork GoldPlant { get; private set; }

        /// <summary>Power used by the crusher and the gold plant, billed at midnight by the central ledger (STEP 087; valid after start).</summary>
        public PowerMeter Power { get; private set; }

        public string SystemName => "Processing";

        public int InitOrder => SystemInitOrder.Domains + 20;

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
                throw new InvalidOperationException("ProcessingSystem needs the running GameBootstrap (events and ids).");
            }
            var errors = new List<string>();
            InventorySystem inventory = InventorySystem.Current;
            if (inventory == null || inventory.Inventory == null)
            {
                errors.Add("Processing needs the running InventorySystem (the crusher changes stock).");
            }
            else
            {
                StorageSetup setup = null;
                foreach (StartingStorage starting in inventory.StartingStorages)
                {
                    if (starting != null && starting.Name == _crusherStorageName)
                    {
                        setup = starting.ToSetup(errors);
                    }
                }
                if (setup == null)
                {
                    errors.Add("No starting storage named '" + _crusherStorageName + "' for the crusher.");
                }
                else if (!setup.Resources.Contains(ResourceType.RawOre) || !setup.Resources.Contains(ResourceType.CrushedOre))
                {
                    errors.Add("The crusher storage '" + _crusherStorageName + "' must hold raw ore and crushed ore.");
                }
                else
                {
                    _outputCapacity = setup.CapacityOf(ResourceType.CrushedOre);
                }
            }
            if (!GoldRecovery.IsValidRecovery(_recoveryPermille))
            {
                errors.Add("Gold recovery " + _recoveryPermille + " permille is outside 1 to 1,000.");
            }
            if (inventory != null && inventory.Inventory != null && !inventory.FindStorageFor(ResourceType.Gold).IsValid)
            {
                errors.Add("No storage holds gold, so the gold plant has nowhere to put it.");
            }
            if (errors.Count > 0)
            {
                throw new InvalidOperationException("Processing setup is invalid: " + string.Join(" ", errors));
            }
            Crusher = new CrusherWork(inventory.Inventory, CrusherStorageId, inventory.NewTransactionId, _crushKilogramsPerMinute);
            GoldPlant = new GoldPlantWork(inventory.Inventory, CrusherStorageId, () => InventorySystem.Current != null
                ? InventorySystem.Current.FindStorageFor(ResourceType.Gold) : GameId.None, inventory.NewTransactionId, _goldKilogramsPerMinute,
                _recoveryPermille);
            Power = new PowerMeter(_crushPowerDollarsPerTonne, _plantPowerDollarsPerTonne);
            GameBootstrap.Instance?.Saves.Register(Crusher, GoldPlant, Power); // STEP 107: part of the save file
            EconomySystem.Current?.OperatingCosts?.AddSource(Power); // STEP 087
            EnsureOutput();
            bootstrap.Events.Subscribe<GameMinutePassedEvent>(OnMinutePassed);
            Current = this;
            GameLog.Info(LogCategory, "Processing ready: crusher " + ResourceUnits.Format(ResourceType.RawOre, _crushKilogramsPerMinute)
                + " per game minute, gold plant " + ResourceUnits.Format(ResourceType.CrushedOre, _goldKilogramsPerMinute) + " per minute at " + (_recoveryPermille / 10f) + "% recovery.", this);
        }

        public void Shutdown()
        {
            if (GameBootstrap.Instance != null)
            {
                GameBootstrap.Instance.Events.Unsubscribe<GameMinutePassedEvent>(OnMinutePassed);
            }
            if (Current == this)
            {
                Current = null;
            }
            EconomySystem.Current?.OperatingCosts?.RemoveSource(Power);
            Power = null;
            Crusher = null;
            GoldPlant = null;
        }

        /// <summary>The crusher storage, or None.</summary>
        public GameId CrusherStorageId() =>
            InventorySystem.Current != null ? CrusherStorage.Find(InventorySystem.Current.Inventory, _crusherStorageName) : GameId.None;

        /// <summary>Adds the empty crushed-ore output when the crusher storage has none (save from before STEP 083).</summary>
        public void EnsureOutput()
        {
            if (InventorySystem.Current != null)
            {
                CrusherStorage.EnsureOutput(InventorySystem.Current.Inventory, _crusherStorageName, _outputCapacity);
            }
        }

        private void OnMinutePassed(GameMinutePassedEvent e)
        {
            if (Crusher == null)
            {
                return;
            }
            EnsureOutput(); // a loaded old save may lack it
            long crushed = Crusher.PassMinute();
            long processedBefore = GoldPlant != null ? GoldPlant.OreProcessed : 0;
            GoldPlant?.PassMinute(); // STEP 084: straight from the crusher output next door
            // STEP 087: power by the tonnes processed
            Power?.AddCrushed(crushed);
            Power?.AddProcessed(GoldPlant != null ? GoldPlant.OreProcessed - processedBefore : 0);
        }
    }
}
