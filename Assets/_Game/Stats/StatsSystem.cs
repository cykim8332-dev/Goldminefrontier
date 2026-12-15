using System.Collections.Generic;
using GoldMineFrontier.Core;
using GoldMineFrontier.Economy;
using GoldMineFrontier.Logistics;
using GoldMineFrontier.Processing;
using GoldMineFrontier.Vehicles;
using GoldMineFrontier.Workers;
using UnityEngine;

namespace GoldMineFrontier.Stats
{
    /// <summary>
    /// Business statistics (STEP 088, service layer L4: reads the game, never changes it). Listens to stock and money changes, and once
    /// a game minute counts running machines, workers who dug ore and the production bottleneck (<see cref="BottleneckRules"/>).
    /// It starts last (InitOrder Services + 10), so at midnight the payroll and operating costs are billed before today becomes yesterday.
    /// Put it on a child of GameBootstrap. (경영 통계 시스템: 읽기만 함)
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class StatsSystem : MonoBehaviour, IGameSystem
    {
        private readonly Dictionary<long, long> _minedSeen = new Dictionary<long, long>();
        private EventBus _events;

        public static StatsSystem Current { get; private set; }

        /// <summary>Today's and yesterday's numbers.</summary>
        public StatsBook Book { get; private set; }

        /// <summary>The bottleneck of the last 60 game minutes.</summary>
        public BottleneckTracker Bottlenecks { get; } = new BottleneckTracker();

        public string SystemName => "Stats";

        public int InitOrder => SystemInitOrder.Services + 10;

        public void Initialize()
        {
            Current = this;
            GameClock clock = GameTimeSystem.Current != null ? GameTimeSystem.Current.Clock : null;
            Book = new StatsBook(clock != null ? clock.Day : 1);
            GameBootstrap.Instance?.Saves.Register(Book); // STEP 107: part of the save file
            Bottlenecks.Clear();
            RememberMinedTotals(false);
            _events = GameBootstrap.Instance != null ? GameBootstrap.Instance.Events : null;
            if (_events != null)
            {
                _events.Subscribe<InventoryChangedEvent>(OnInventoryChanged);
                _events.Subscribe<MoneyChangedEvent>(OnMoneyChanged);
                _events.Subscribe<GameMinutePassedEvent>(OnMinutePassed);
                _events.Subscribe<GameDayStartedEvent>(OnDayStarted);
            }
            GameLog.Info("Stats", "Business statistics from day " + Book.Today.day + ".", this);
        }

        public void Shutdown()
        {
            if (_events != null)
            {
                _events.Unsubscribe<InventoryChangedEvent>(OnInventoryChanged);
                _events.Unsubscribe<MoneyChangedEvent>(OnMoneyChanged);
                _events.Unsubscribe<GameMinutePassedEvent>(OnMinutePassed);
                _events.Unsubscribe<GameDayStartedEvent>(OnDayStarted);
                _events = null;
            }
            _minedSeen.Clear();
            Book = null;
            if (Current == this)
            {
                Current = null;
            }
        }

        /// <summary>Reads the production line now (public for tests); false when the processing or logistics systems are missing.</summary>
        public static bool TryReadProduction(out ProductionSnapshot snapshot)
        {
            snapshot = default;
            ProcessingSystem processing = ProcessingSystem.Current;
            InventorySystem inventory = InventorySystem.Current;
            if (processing == null || processing.Crusher == null || processing.GoldPlant == null || inventory == null || inventory.Inventory == null)
            {
                return false;
            }
            GameId source = LogisticsSystem.Current != null ? LogisticsSystem.Current.SourceStorageId : GameId.None;
            long ore = source.IsValid ? inventory.Inventory.GetAmount(source, ResourceType.RawOre) : 0;
            CrusherWork crusher = processing.Crusher;
            GameId crusherStorage = crusher.StorageId;
            long capacity = crusherStorage.IsValid ? inventory.Inventory.GetCapacity(crusherStorage, ResourceType.RawOre) : 0;
            snapshot = new ProductionSnapshot(crusher.State, processing.GoldPlant.State, ore, crusher.HopperKilograms, capacity);
            return true;
        }

        private void OnInventoryChanged(InventoryChangedEvent e) => Book?.Record(e);

        private void OnMoneyChanged(MoneyChangedEvent e) => Book?.Record(e);

        private void OnDayStarted(GameDayStartedEvent e)
        {
            if (Book != null && Book.StartDay(e.Day))
            {
                DailyStats y = Book.Yesterday;
                GameLog.Info("Stats", "Day " + y.day + ": mined " + y.minedKg + " kg, hauled " + y.hauledKg + " kg, crushed " + y.crushedKg
                    + " kg, processed " + y.processedKg + " kg, gold " + y.goldMg + " mg, revenue $" + y.revenue + ", costs $" + y.costs
                    + ", profit $" + y.NetProfit + ", investment $" + y.investment + ", machines running " + y.RunningPercent + "%.", this);
            }
        }

        private void OnMinutePassed(GameMinutePassedEvent e)
        {
            if (Book == null)
            {
                return;
            }
            CountMachines();
            RememberMinedTotals(true);
            if (TryReadProduction(out ProductionSnapshot snapshot))
            {
                Bottlenecks.Add(BottleneckRules.Judge(snapshot));
            }
        }

        private void CountMachines()
        {
            VehicleSystem vehicles = VehicleSystem.Current;
            if (vehicles == null || vehicles.Fleet == null)
            {
                return;
            }
            int owned = 0;
            int running = 0;
            foreach (GameId id in vehicles.Fleet.EquipmentIds)
            {
                if (!vehicles.Fleet.TryGet(id, out EquipmentState machine))
                {
                    continue;
                }
                owned++;
                bool isRunning = vehicles.Service != null && vehicles.Service.IsRunning != null
                    ? vehicles.Service.IsRunning(id)
                    : EquipmentService.IsRunningState(machine);
                if (isRunning)
                {
                    running++;
                }
            }
            Book.RecordMachines(owned, running);
        }

        /// <summary>Compares every worker's mined total with the last minute; a rise means the worker dug today.</summary>
        private void RememberMinedTotals(bool record)
        {
            WorkerRoster roster = WorkerSystem.Current != null ? WorkerSystem.Current.Roster : null;
            if (roster == null)
            {
                return;
            }
            foreach (GameId id in roster.WorkerIds)
            {
                if (!roster.TryGet(id, out WorkerState worker))
                {
                    continue;
                }
                // A worker first seen during the game was just hired with nothing mined (0); at start, totals so far are not today's.
                long before = _minedSeen.TryGetValue(id.Value, out long seen) ? seen : (record ? 0 : worker.MinedKilograms);
                if (record && worker.MinedKilograms > before)
                {
                    Book.RecordMiner(id);
                }
                _minedSeen[id.Value] = worker.MinedKilograms;
            }
        }
    }
}
