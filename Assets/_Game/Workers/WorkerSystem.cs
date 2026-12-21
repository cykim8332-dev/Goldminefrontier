using System;
using System.Collections.Generic;
using GoldMineFrontier.Core;
using GoldMineFrontier.Data;
using GoldMineFrontier.Economy;
using GoldMineFrontier.Mining;
using GoldMineFrontier.Vehicles;
using UnityEngine;

namespace GoldMineFrontier.Workers
{
    /// <summary>
    /// Worker system (STEP 052). Put it on a child of GameBootstrap; it starts after the domains (InitOrder DependentDomains).
    /// Holds the <see cref="WorkerRoster"/> of hired workers (empty in a new game — hiring comes in STEP 057)
    /// and the <see cref="RecruitmentMarket"/> of candidates, which gets a new list at the start of game days (STEP 056).
    /// Hiring (STEP 057) and dismissal (STEP 059, needs MiningSystem for vein places) go through <see cref="Hiring"/> and <see cref="Dismissal"/>.
    /// What each miner is doing is kept by <see cref="Activities"/> (STEP 063; after loading call its ResetToRoster),
    /// vein jobs by <see cref="Jobs"/> (STEP 064; after loading call its ResetToVeins).
    /// The worker type cards listed in the Inspector are used to find a worker's card when loading a save.
    /// (광부 시스템: 고용 광부 명부, 광부 ID는 게임 ID 발급기)
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class WorkerSystem : MonoBehaviour, IGameSystem
    {
        private const string LogCategory = "Workers";

        [Tooltip("Every worker type card the game uses (needed to load saved workers).")]
        [SerializeField] private List<WorkerTypeDefinition> _workerTypes = new List<WorkerTypeDefinition>();

        [Tooltip("How stats turn into mining efficiency and salary (STEP 053).")]
        [SerializeField] private WorkerRulesDefinition _rules;

        [Tooltip("Name lists for hiring candidates (STEP 055).")]
        [SerializeField] private WorkerNamesDefinition _names;

        public WorkerNamesDefinition Names => _names;

        private readonly Dictionary<string, WorkerTypeDefinition> _types = new Dictionary<string, WorkerTypeDefinition>(StringComparer.Ordinal);
        private readonly List<WorkerTypeDefinition> _typeOrder = new List<WorkerTypeDefinition>();
        private EventBus _events;

        /// <summary>The running worker system, or null before start / after shutdown.</summary>
        public static WorkerSystem Current { get; private set; }

        /// <summary>All hired workers (null before start).</summary>
        public WorkerRoster Roster { get; private set; }

        public IReadOnlyList<WorkerTypeDefinition> WorkerTypes => _workerTypes;

        /// <summary>The worker rules card (STEP 053).</summary>
        public WorkerRulesDefinition RulesCard => _rules;

        /// <summary>Whole-number worker rules for <see cref="WorkerAbility"/> (valid after start).</summary>
        public WorkerRules Rules { get; private set; }

        /// <summary>Makes hiring candidates from the type cards, rules and names (STEP 055, valid after start).</summary>
        public CandidateGenerator Candidates { get; private set; }

        /// <summary>The candidates the player can hire now (STEP 056, valid after start).</summary>
        public RecruitmentMarket Market { get; private set; }

        /// <summary>Hires candidates from the market: pays once, adds the worker, removes the candidate (STEP 057, valid after start).</summary>
        public WorkerHiring Hiring { get; private set; }

        /// <summary>Dismisses workers: releases their vein places, removes them, no money involved (STEP 059, valid after start).</summary>
        public WorkerDismissal Dismissal { get; private set; }

        /// <summary>Pays wages every game midnight; unpaid workers keep owed wages (STEP 060, valid after start).</summary>
        public Payroll Payroll { get; private set; }

        /// <summary>What every hired miner is doing — one state at a time (STEP 063, valid after start).</summary>
        public MinerActivities Activities { get; private set; }

        /// <summary>Which miner works which vein spot (STEP 064, valid after start).</summary>
        public MinerJobs Jobs { get; private set; }

        /// <summary>Fatigue and automatic rest (STEP 066; after loading call its ResetToRoster).</summary>
        public MinerFatigue Fatigue { get; private set; }

        /// <summary>Personal records, experience and growth (STEP 067; after loading call its ResetToRoster).</summary>
        public MinerGrowth Growth { get; private set; }

        /// <summary>Excavator vein jobs (STEP 071; null when the scene has no VehicleSystem). After loading call its ResetToVeins.</summary>
        public EquipmentJobs EquipmentJobs { get; private set; }

        /// <summary>Machine operators (STEP 072; null when the scene has no VehicleSystem). After loading call its ResetToRoster.</summary>
        public EquipmentOperators Operators { get; private set; }

        /// <summary>STEP 074: truck test drives along the fixed route (null without vehicles).</summary>
        public TruckDrives TruckDrives { get; private set; }

        /// <summary>STEP 080: the trucks' auto haul state machine (the scene's EquipmentWorkController steps it every frame).</summary>
        public TruckHauling TruckHauling { get; private set; }

        /// <summary>STEP 081: the trucks' traffic state — waiting for a machine ahead, jams and recovery (null without vehicles).</summary>
        public TruckTraffic Traffic { get; private set; }

        public string SystemName => "Workers";

        public int InitOrder => SystemInitOrder.DependentDomains;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Current = null;
        }

        public void Initialize()
        {
            if (GameBootstrap.Instance == null)
            {
                throw new InvalidOperationException("WorkerSystem needs the running GameBootstrap (events and ids).");
            }
            _types.Clear();
            _typeOrder.Clear();
            var errors = new List<string>();
            foreach (WorkerTypeDefinition type in _workerTypes)
            {
                if (type == null)
                {
                    errors.Add("A worker type entry is empty.");
                    continue;
                }
                List<string> cardErrors = type.Validate();
                if (cardErrors.Count > 0)
                {
                    errors.Add("Worker type " + type.name + ": " + string.Join(" ", cardErrors));
                    continue;
                }
                if (_types.TryGetValue(type.DefinitionId, out WorkerTypeDefinition other) && other != type)
                {
                    errors.Add("Two different worker type cards use the key '" + type.DefinitionId + "'.");
                    continue;
                }
                if (!_types.ContainsKey(type.DefinitionId))
                {
                    _typeOrder.Add(type); // Inspector order, so the same seed always gives the same candidates
                }
                _types[type.DefinitionId] = type;
            }
            if (_types.Count == 0 && errors.Count == 0)
            {
                errors.Add("No worker type cards.");
            }
            if (!WorkerRules.TryFrom(_rules, out WorkerRules rules))
            {
                errors.Add(_rules == null ? "No worker rules card." : "Worker rules card " + _rules.name + ": " + string.Join(" ", _rules.Validate()));
            }
            if (_names == null)
            {
                errors.Add("No worker name lists.");
            }
            else if (_names.Validate().Count > 0)
            {
                errors.Add("Worker names " + _names.name + ": " + string.Join(" ", _names.Validate()));
            }
            if (EconomySystem.Current == null || EconomySystem.Current.Wallet == null)
            {
                errors.Add("Hiring needs the running EconomySystem (wallet).");
            }
            if (MiningSystem.Current == null || MiningSystem.Current.Veins == null)
            {
                errors.Add("Dismissal needs the running MiningSystem (vein places).");
            }
            if (errors.Count > 0)
            {
                throw new InvalidOperationException("Worker setup is invalid: " + string.Join(" ", errors));
            }

            Rules = rules;
            Candidates = new CandidateGenerator(rules, _typeOrder, _names);
            GameBootstrap bootstrap = GameBootstrap.Instance;
            Roster = new WorkerRoster(bootstrap.Events, () => bootstrap.Ids.Next(EntityKind.Worker), FindType);
            Market = new RecruitmentMarket(Candidates, _rules.CandidateCount, _rules.MarketRefreshDays, NewCandidateId, NewSeed, CurrentDay,
                name => Roster != null && Roster.HasWorkerNamed(name), FindType, bootstrap.Events);
            Hiring = new WorkerHiring(Market, Roster, EconomySystem.Current.Wallet, EconomySystem.Current.NewTransactionId, _rules.MaxWorkers, bootstrap.Events);
            Dismissal = new WorkerDismissal(Roster, new IWorkerLinks[] { new VeinWorkerLinks(MiningSystem.Current.Veins) }, bootstrap.Events);
            Payroll = new Payroll(Roster, EconomySystem.Current.Wallet, EconomySystem.Current.NewTransactionId, CurrentDay, bootstrap.Events);
            GameBootstrap.Instance?.Saves.Register(Roster, Market, Payroll); // STEP 107: part of the save file
            Activities = new MinerActivities(Roster, Payroll.IsUnpaid, bootstrap.Events);
            Jobs = new MinerJobs(MiningSystem.Current.Veins, Roster, Activities, Payroll.IsUnpaid, bootstrap.Events);
            FatigueRules.TryFrom(_rules, out FatigueRules fatigueRules); // the card was checked above with the other worker rules
            Fatigue = new MinerFatigue(Roster, Activities, Jobs, fatigueRules, bootstrap.Events);
            GrowthRules.TryFrom(_rules, out GrowthRules growthRules);
            MiningRates miningRates = MiningSystem.Current.Rates;
            Growth = new MinerGrowth(Roster, MiningSystem.Current.Veins, Activities,
                (vein, id) => MiningCalculator.MinerPermille(miningRates, vein.RockHardness, PowerOf(id)), growthRules, bootstrap.Events);
            if (MiningSystem.Current.Production != null)
            {
                // Developer decision (STEP 064): only miners at their spot and mining produce ore.
                MiningSystem.Current.Production.IsWorkerWorking = IsMining;
                // Developer decision (STEP 065): each miner mines by its stats (efficiency, strength against hard rock).
                MiningSystem.Current.Production.WorkerPower = PowerOf;
            }
            VehicleSystem vehicles = VehicleSystem.Current;
            if (vehicles != null && vehicles.Fleet != null && vehicles.Models != null)
            {
                EquipmentJobs = new EquipmentJobs(MiningSystem.Current.Veins, vehicles.Fleet, vehicles.Models, bootstrap.Events);
                // STEP 072 (developer decisions): a machine works only with its operator aboard, at the operator's technique.
                Operators = new EquipmentOperators(vehicles.Fleet, Roster, Activities, Jobs, Payroll.IsUnpaid, bootstrap.Events);
                Dismissal.AddLinks(new EquipmentOperatorLinks(Operators, vehicles.Fleet));
                Jobs.IsOperator = Operators.IsOperator;
                Fatigue.IsOperator = Operators.IsOperator;
                Growth.OperatorOf = Operators.OperatorOf;
                EquipmentJobs.OperatorPermille = OperatorPermilleOf;
                TruckDrives = new TruckDrives(vehicles.Fleet); // STEP 074: test drives along the scene's fixed route
                TruckDrives.SpotGateSource = () => VehicleSystem.Current != null ? VehicleSystem.Current.RouteSpots : null; // STEP 077: work spots (set by logistics)
                TruckHauling = new TruckHauling(vehicles.Fleet, TruckDrives, Operators.IsDriven); // STEP 080: auto haul
                TruckHauling.DispatchSource = () => VehicleSystem.Current != null ? VehicleSystem.Current.Hauls : null;
                Traffic = new TruckTraffic(); // STEP 081: gaps between trucks and long jams
                if (vehicles.Service != null)
                {
                    vehicles.Service.IsRunning = Operators.IsDriven; // STEP 075: fuel and wear only with the operator at the wheel
                }
                if (MiningSystem.Current.Production != null)
                {
                    // Developer decision (STEP 071): an excavator digs beside the miners while it is Working at its vein.
                    MiningSystem.Current.Production.EquipmentKilogramsPerHour = EquipmentJobs.KilogramsPerHour;
                }
            }
            _events = bootstrap.Events;
            _events.Subscribe<GameDayStartedEvent>(OnDayStarted);
            _events.Subscribe<GameStateRestoredEvent>(OnRestored);
            Current = this;
            GameLog.Info(LogCategory, "Workers ready: " + Roster.Count + " hired, " + _types.Count + " worker types, "
                + Market.Count + " candidates (new list every " + Market.RefreshDays + " day(s)), up to " + Hiring.MaxWorkers + " workers.", this);
        }

        // STEP 109: a save was loaded (or a new game started) — what is not saved is made again from what was loaded.
        private void OnRestored(GameStateRestoredEvent e) => RebuildAfterLoad();

        /// <summary>
        /// After loading (STEP 109 — developer decision: the work and the loads carry on, the bodies start again at their start places):
        /// vein jobs come back from the veins, every miner starts Idle and walks back to its job, fatigue and growth fractions start
        /// clean, machine jobs and operators come back from the veins and the fleet, and the trucks start with no trip (a truck with ore
        /// aboard drives it to the unloading spot). The work and the cargo themselves are in the save.
        /// </summary>
        public void RebuildAfterLoad()
        {
            Jobs?.ResetToVeins();
            Activities?.ResetToRoster();
            Fatigue?.ResetToRoster();
            Growth?.ResetToRoster();
            EquipmentJobs?.ResetToVeins();
            Operators?.ResetToRoster();
            TruckDrives?.Reset();
            TruckHauling?.Reset();
            Traffic?.Reset();
            GameLog.Info(LogCategory, "Work made again after loading: " + (Roster != null ? Roster.Count : 0) + " workers.", this);
        }

        public void Shutdown()
        {
            _events?.Unsubscribe<GameDayStartedEvent>(OnDayStarted);
            _events?.Unsubscribe<GameStateRestoredEvent>(OnRestored);
            _events = null;
            Growth?.Dispose();
            Growth = null;
            if (EquipmentJobs != null && MiningSystem.Current != null && MiningSystem.Current.Production != null)
            {
                MiningSystem.Current.Production.EquipmentKilogramsPerHour = null;
            }
            EquipmentJobs?.Dispose();
            EquipmentJobs = null;
            if (Operators != null && VehicleSystem.Current != null && VehicleSystem.Current.Service != null
                && VehicleSystem.Current.Service.IsRunning == (Func<GameId, bool>)Operators.IsDriven)
            {
                VehicleSystem.Current.Service.IsRunning = null;
            }
            Operators?.Dispose();
            Operators = null;
            Fatigue?.Dispose();
            Fatigue = null;
            Jobs?.Dispose();
            Jobs = null;
            if (MiningSystem.Current != null && MiningSystem.Current.Production != null && MiningSystem.Current.Production.IsWorkerWorking == (Func<GameId, bool>)IsMining)
            {
                MiningSystem.Current.Production.IsWorkerWorking = null;
            }
            if (MiningSystem.Current != null && MiningSystem.Current.Production != null && MiningSystem.Current.Production.WorkerPower == (Func<GameId, MinerPower>)PowerOf)
            {
                MiningSystem.Current.Production.WorkerPower = null;
            }
            Activities?.Dispose();
            Activities = null;
            if (Current == this)
            {
                Current = null;
            }
            Roster = null;
            Rules = default;
            Candidates = null;
            Market = null;
            Hiring = null;
            Dismissal = null;
            Payroll = null;
        }

        // A worker on a vein counts for production only while Mining (STEP 064).
        private bool IsMining(GameId workerId) => Activities != null && Activities.Get(workerId) == MinerActivity.Mining;

        // What a hired worker brings to a vein (STEP 065): stat efficiency (capped at 150%) and strength. Unknown or broken = nothing.
        private MinerPower PowerOf(GameId workerId)
        {
            if (Roster == null || !Roster.TryGet(workerId, out WorkerState worker) || !worker.Stats.IsValid)
            {
                return default;
            }
            // STEP 066: a tired miner is slower (developer decision: from 50% fatigue down to -30% at 100%).
            int speed = Fatigue != null ? Fatigue.Rules.SpeedPermille(worker.Fatigue) : 1000;
            return new MinerPower(WorkerAbility.MiningEfficiency(Rules, worker.Stats) * speed / 1000, worker.Stats.Strength);
        }

        // How well a machine's operator drives it now (STEP 072): 0 unless aboard and Driving; card technique efficiency × fatigue speed.
        private int OperatorPermilleOf(GameId equipmentId)
        {
            VehicleSystem vehicles = VehicleSystem.Current;
            if (Operators == null || vehicles == null || vehicles.Fleet == null || !vehicles.Fleet.TryGet(equipmentId, out EquipmentState machine)
                || !vehicles.Models.TryGetStats(machine.DefinitionId, out EquipmentStats stats))
            {
                return 0;
            }
            GameId op = Operators.OperatorOf(equipmentId);
            if (!op.IsValid || Activities.Get(op) != MinerActivity.Driving || !Roster.TryGet(op, out WorkerState worker) || !worker.Stats.IsValid)
            {
                return 0;
            }
            int speed = Fatigue != null ? Fatigue.Rules.SpeedPermille(worker.Fatigue) : 1000;
            return stats.OperatorPermille(worker.Stats.Technique) * speed / 1000;
        }

        /// <summary>A new, never-used hiring candidate id (STEP 055).</summary>
        public GameId NewCandidateId()
        {
            if (GameBootstrap.Instance == null)
            {
                throw new InvalidOperationException("Candidate ids need the running GameBootstrap.");
            }
            return GameBootstrap.Instance.Ids.Next(EntityKind.Candidate);
        }

        private void OnDayStarted(GameDayStartedEvent e)
        {
            Payroll?.OnDayStarted(e.Day); // the finished day is paid before the new candidate list
            Market?.OnDayStarted(e.Day);
        }

        // Today's game day from the clock (1 before the clock runs).
        private static int CurrentDay()
        {
            GameClock clock = GameTimeSystem.Current != null ? GameTimeSystem.Current.Clock : null;
            return clock != null ? clock.Day : 1;
        }

        // A new game gets an unpredictable seed; after that the market's random state is saved and continued.
        private static ulong NewSeed()
        {
            return BitConverter.ToUInt64(Guid.NewGuid().ToByteArray(), 0);
        }

        /// <summary>The worker type card with this key, or null.</summary>
        public WorkerTypeDefinition FindType(string definitionId)
        {
            return definitionId != null && _types.TryGetValue(definitionId, out WorkerTypeDefinition type) ? type : null;
        }
    }
}
