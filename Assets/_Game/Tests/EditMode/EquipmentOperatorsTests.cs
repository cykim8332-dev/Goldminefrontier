using System.Collections.Generic;
using GoldMineFrontier.Core;
using GoldMineFrontier.Data;
using GoldMineFrontier.Economy;
using GoldMineFrontier.Mining;
using GoldMineFrontier.Vehicles;
using GoldMineFrontier.Workers;
using NUnit.Framework;
using UnityEditor;

namespace GoldMineFrontier.Tests.EditMode
{
    /// <summary>
    /// STEP 072: machine operators (developer decisions) — a hired miner without a vein job, not busy and not owed wages takes a
    /// machine's seat (one seat per miner, one miner per seat; picking another replaces it); the excavator digs only while its
    /// operator is aboard and Driving, at the card rate × the operator's technique efficiency (0 → 50%, required 40 → 100%,
    /// 100 → 120%) × fatigue speed (done criterion: the operator's technique changes the output); the operator gets tired, rests
    /// inside and drives again; its ore goes on its record with 50 XP per tonne; it leaves the seat when released, dismissed or
    /// unpaid at the payday; seats survive saving and loading (invalid ones are cleared).
    /// (장비 운전원: 배정 조건·교체·기술에 따른 생산량·피로 휴식·1t당 50 XP·하차·저장)
    /// </summary>
    public class EquipmentOperatorsTests
    {
        private const string VeinFolder = "Assets/_Game/Data/Configs/OreVeins/";
        private const string WorkerFolder = "Assets/_Game/Data/Configs/Workers/";
        private const string EquipmentFolder = "Assets/_Game/Data/Configs/Equipment/";
        private const string Excavator = "equipment.excavator_basic";

        private OreVeinDefinition _cardA;
        private WorkerTypeDefinition _type;
        private MiningRates _rates;
        private EquipmentModels _models;
        private FatigueRules _fatigueRules;
        private GrowthRules _growthRules;
        private EventBus _bus;
        private OreVeins _veins;
        private WorkerRoster _roster;
        private HashSet<GameId> _unpaid;
        private MinerActivities _activities;
        private MinerJobs _jobs;
        private Inventory _inventory;
        private EquipmentFleet _fleet;
        private EquipmentJobs _machineJobs;
        private EquipmentOperators _operators;
        private MinerFatigue _fatigue;
        private MinerGrowth _growth;
        private MiningProduction _production;
        private WorkerDismissal _dismissal;
        private GameId _store;
        private GameId _a;
        private long _next;
        private long _minute;
        private int _hired;

        [SetUp]
        public void SetUp()
        {
            _cardA = AssetDatabase.LoadAssetAtPath<OreVeinDefinition>(VeinFolder + "Vein_TestA.asset");
            _type = AssetDatabase.LoadAssetAtPath<WorkerTypeDefinition>(WorkerFolder + "WorkerType_Rookie.asset");
            var workerRules = AssetDatabase.LoadAssetAtPath<WorkerRulesDefinition>(WorkerFolder + "WorkerRules_Default.asset");
            Assert.IsTrue(FatigueRules.TryFrom(workerRules, out _fatigueRules));
            Assert.IsTrue(GrowthRules.TryFrom(workerRules, out _growthRules));
            Assert.AreEqual(50, _growthRules.OperatorExperiencePercent, "card: an operator earns half a miner's experience");
            Assert.IsTrue(MiningRates.TryFrom(AssetDatabase.LoadAssetAtPath<MiningDefinition>("Assets/_Game/Data/Configs/Mining/Mining_Default.asset"), out _rates));
            var errors = new List<string>();
            _models = EquipmentModels.TryCreate(new[]
            {
                AssetDatabase.LoadAssetAtPath<EquipmentDefinition>(EquipmentFolder + "Equipment_ExcavatorBasic.asset"),
                AssetDatabase.LoadAssetAtPath<EquipmentDefinition>(EquipmentFolder + "Equipment_DumpTruckBasic.asset"),
            }, errors);
            Assert.IsNotNull(_models, string.Join(" ", errors));
            _next = 0;
            _minute = 0;
            _hired = 0;
            _bus = new EventBus();
            _veins = new OreVeins(_bus, new[] { new VeinSite("test_a", _cardA) }, () => Next(EntityKind.OreVein),
                k => k == _cardA.DefinitionId ? _cardA : null);
            _a = _veins.VeinIds[0];
            _roster = new WorkerRoster(_bus, () => Next(EntityKind.Worker), k => k == _type.DefinitionId ? _type : null);
            _unpaid = new HashSet<GameId>();
            _activities = new MinerActivities(_roster, _unpaid.Contains, _bus);
            _jobs = new MinerJobs(_veins, _roster, _activities, _unpaid.Contains, _bus);
            _inventory = new Inventory(_bus, new[] { new StorageSetup("Ore storage").Holds(ResourceType.RawOre, 1_000_000_000) },
                () => Next(EntityKind.Storage));
            _store = _inventory.StorageIds[0];
            _fleet = new EquipmentFleet(_bus, _models, _inventory, () => Next(EntityKind.Equipment));
            _machineJobs = new EquipmentJobs(_veins, _fleet, _models, _bus);
            _operators = new EquipmentOperators(_fleet, _roster, _activities, _jobs, _unpaid.Contains, _bus);
            _fatigue = new MinerFatigue(_roster, _activities, _jobs, _fatigueRules, null); // minutes are passed by hand
            _growth = new MinerGrowth(_roster, _veins, _activities, (vein, id) => 1000, _growthRules, _bus);
            _production = new MiningProduction(_veins, _inventory, () => _store, _rates, () => Next(EntityKind.Transaction),
                () => Next(EntityKind.OreBatch), 0);
            _dismissal = new WorkerDismissal(_roster, new IWorkerLinks[] { new VeinWorkerLinks(_veins), new EquipmentOperatorLinks(_operators, _fleet) }, _bus);
            // Wired like WorkerSystem does.
            _jobs.IsOperator = _operators.IsOperator;
            _fatigue.IsOperator = _operators.IsOperator;
            _growth.OperatorOf = _operators.OperatorOf;
            _machineJobs.OperatorPermille = OperatorPermille;
            _production.EquipmentKilogramsPerHour = _machineJobs.KilogramsPerHour;
        }

        [TearDown]
        public void TearDown()
        {
            _growth.Dispose();
            _fatigue.Dispose();
            _operators.Dispose();
            _machineJobs.Dispose();
            _jobs.Dispose();
            _activities.Dispose();
        }

        private GameId Next(EntityKind kind) => new GameId(kind, ++_next);

        // The same rule as WorkerSystem: 0 unless Driving; technique efficiency × fatigue speed.
        private int OperatorPermille(GameId machine)
        {
            GameId op = _operators.OperatorOf(machine);
            if (!op.IsValid || _activities.Get(op) != MinerActivity.Driving || !_roster.TryGet(op, out WorkerState w)
                || !_fleet.TryGet(machine, out EquipmentState e) || !_models.TryGetStats(e.DefinitionId, out EquipmentStats stats))
            {
                return 0;
            }
            return stats.OperatorPermille(w.Stats.Technique) * _fatigueRules.SpeedPermille(w.Fatigue) / 1000;
        }

        private GameId Hire(int technique, int endurance = 50)
        {
            Assert.AreEqual(WorkerResult.Success, _roster.TryAddWorker(_type, "Miner " + (char)('A' + _hired++),
                new WorkerStats(50, endurance, 50, technique), 100, out GameId id));
            return id;
        }

        // The scene does this: the operator walks (Moving) and gets in (Driving).
        private void Board(GameId worker)
        {
            Assert.AreEqual(MinerActivityResult.Success, _activities.TryChange(worker, MinerActivity.Moving));
            Assert.AreEqual(MinerActivityResult.Success, _activities.TryChange(worker, MinerActivity.Driving));
        }

        private GameId ExcavatorWorkingOnA()
        {
            Assert.AreEqual(EquipmentResult.Success, _fleet.TryAdd(Excavator, 4f, 9f, 0f, out GameId ex));
            Assert.AreEqual(EquipmentJobResult.Success, _machineJobs.TrySend(_a, ex));
            Assert.AreEqual(EquipmentResult.Success, _fleet.TryChangeState(ex, EquipmentWorkState.Moving));
            Assert.AreEqual(EquipmentResult.Success, _fleet.TryChangeState(ex, EquipmentWorkState.Working));
            return ex;
        }

        private void Run(int minutes)
        {
            for (int i = 0; i < minutes; i++)
            {
                _production.ProduceMinute(++_minute);
            }
        }

        private long Stock => _inventory.GetAmount(_store, ResourceType.RawOre);

        private long Hourly(int permille) => 2_000L * permille / 1000 * MiningCalculator.EfficiencyPermille(_rates, _cardA.RockHardness) / 1000;

        [Test]
        public void Excavator_DigsOnlyWithItsOperatorDriving_AndTechniqueChangesTheOutput()
        {
            GameId ex = ExcavatorWorkingOnA();
            Run(60);
            Assert.AreEqual(0, Stock, "no operator: no digging");
            Assert.AreEqual(0, _production.EquipmentRate(Vein()), "shown rate 0");

            GameId low = Hire(technique: 0);
            Assert.AreEqual(OperatorResult.Success, _operators.TryAssign(ex, low));
            Assert.AreEqual(low, _operators.OperatorOf(ex));
            Run(60);
            Assert.AreEqual(0, Stock, "walking to the machine: no digging yet");
            Assert.IsFalse(_operators.IsAboard(low));

            Board(low);
            Assert.IsTrue(_operators.IsAboard(low));
            Assert.IsTrue(_operators.IsDriven(ex));
            Assert.AreEqual(500, OperatorPermille(ex), "technique 0 → 50%");
            long lowRate = _production.EquipmentRate(Vein());
            Assert.Greater(lowRate, 0);

            // Replace with a skilled operator (the old one gets out and is Idle).
            GameId high = Hire(technique: 100);
            Assert.AreEqual(OperatorResult.Success, _operators.TryAssign(ex, high));
            Assert.AreEqual(MinerActivity.Idle, _activities.Get(low), "the replaced operator got out");
            Assert.IsFalse(_operators.IsOperator(low));
            Board(high);
            Assert.AreEqual(1200, OperatorPermille(ex), "technique 100 → 120%");
            long highRate = _production.EquipmentRate(Vein());
            Assert.Greater(highRate, lowRate, "done criterion: the operator's technique changes the output");
            Assert.AreEqual(2.4, (double)highRate / lowRate, 0.01, "120% vs 50%");

            GameId mid = Hire(technique: 40);
            Assert.AreEqual(OperatorResult.Success, _operators.TryAssign(ex, mid));
            Board(mid);
            Assert.AreEqual(1000, OperatorPermille(ex), "required technique 40 → 100%");
            long before = Stock;
            Run(60);
            Assert.AreEqual(Hourly(1000), Stock - before, "one hour at the card rate × hardness");
        }

        [Test]
        public void Assign_Refusals_OneSeatPerMiner_AndChangeNothing()
        {
            GameId ex = ExcavatorWorkingOnA();
            Assert.AreEqual(EquipmentResult.Success, _fleet.TryAdd(Excavator, 6f, 9f, 0f, out GameId ex2));
            GameId a = Hire(50);
            GameId miner = Hire(50);
            GameId unpaid = Hire(50);
            GameId busy = Hire(50);

            Assert.AreEqual(OperatorResult.UnknownEquipment, _operators.TryAssign(new GameId(EntityKind.Equipment, 999), a));
            Assert.AreEqual(OperatorResult.UnknownWorker, _operators.TryAssign(ex, new GameId(EntityKind.Worker, 999)));
            Assert.AreEqual(AssignResult.Success, _jobs.TryAssign(miner, _a));
            Assert.AreEqual(OperatorResult.HasVeinJob, _operators.TryAssign(ex, miner), "a miner with a vein job");
            _unpaid.Add(unpaid);
            Assert.AreEqual(OperatorResult.Unpaid, _operators.TryAssign(ex, unpaid));
            Assert.AreEqual(MinerActivityResult.Success, _activities.TryChange(busy, MinerActivity.Resting));
            Assert.AreEqual(OperatorResult.Busy, _operators.TryAssign(ex, busy), "resting");
            Assert.IsFalse(_operators.OperatorOf(ex).IsValid, "nothing changed");

            Assert.AreEqual(OperatorResult.Success, _operators.TryAssign(ex, a));
            Assert.AreEqual(OperatorResult.Success, _operators.TryAssign(ex, a), "same seat again: fine, nothing changes");
            Assert.AreEqual(OperatorResult.AlreadyDriving, _operators.TryAssign(ex2, a), "one seat per miner");
            Assert.AreEqual(OperatorResult.AlreadyDriving, _operators.Check(ex2, a));
            Assert.AreEqual(AssignResult.Busy, _jobs.TryAssign(a, _a), "an operator gets no vein job");
            Assert.AreEqual(OperatorResult.NotAssigned, _operators.TryRelease(ex2));
        }

        [Test]
        public void Operator_GetsTired_RestsInside_ThenDrivesAgain()
        {
            GameId ex = ExcavatorWorkingOnA();
            GameId op = Hire(technique: 40);
            Assert.AreEqual(OperatorResult.Success, _operators.TryAssign(ex, op));
            Board(op);
            int guard = 0;
            while (_activities.Get(op) == MinerActivity.Driving && guard++ < 100_000)
            {
                _fatigue.PassMinute();
            }
            Assert.AreEqual(MinerActivity.Resting, _activities.Get(op), "rests when tired");
            Assert.IsTrue(_operators.IsAboard(op), "rests inside the machine");
            Assert.IsFalse(_operators.IsDriven(ex));
            long before = Stock;
            Run(60);
            Assert.AreEqual(before, Stock, "no digging while the operator rests");
            Assert.AreEqual(op, _operators.OperatorOf(ex), "keeps the seat");

            guard = 0;
            while (_activities.Get(op) == MinerActivity.Resting && guard++ < 100_000)
            {
                _fatigue.PassMinute();
            }
            Assert.AreEqual(MinerActivity.Driving, _activities.Get(op), "drives again when rested");
            Run(60);
            Assert.Greater(Stock, before, "digs again");
        }

        [Test]
        public void ExcavatorOre_GoesOnTheOperatorsRecord_With50XpPerTonne()
        {
            GameId ex = ExcavatorWorkingOnA();
            GameId op = Hire(technique: 40);
            Assert.AreEqual(OperatorResult.Success, _operators.TryAssign(ex, op));
            Board(op);
            Run(120);
            Assert.IsTrue(_roster.TryGet(op, out WorkerState w));
            Assert.Greater(Stock, 0);
            Assert.AreEqual(Stock, w.MinedKilograms, "all the excavator's ore is on its operator's record");
            Assert.AreEqual(Stock * 50 / 1000, w.Experience, 1, "50 XP per tonne (half a miner's 100)");
            Assert.AreEqual(100, w.DailySalary, "salary stays");
        }

        [Test]
        public void Operator_LeavesTheSeat_OnRelease_Dismissal_AndUnpaidPayday()
        {
            GameId ex = ExcavatorWorkingOnA();
            GameId a = Hire(50);
            Assert.AreEqual(OperatorResult.Success, _operators.TryAssign(ex, a));
            Board(a);
            Assert.AreEqual(OperatorResult.Success, _operators.TryRelease(ex));
            Assert.IsFalse(_operators.OperatorOf(ex).IsValid);
            Assert.AreEqual(MinerActivity.Idle, _activities.Get(a), "got out");
            Assert.AreEqual(AssignResult.Success, _jobs.Check(a, _a), "free for a vein job again");

            Assert.AreEqual(OperatorResult.Success, _operators.TryAssign(ex, a));
            Board(a);
            Assert.AreEqual("Driving Basic Excavator", _dismissal.DescribeJob(a), "crew detail job line");
            Assert.AreEqual(DismissResult.Success, _dismissal.TryDismiss(a));
            Assert.IsFalse(_operators.OperatorOf(ex).IsValid, "dismissed: the seat is free");
            Assert.IsFalse(_fleet.TryGet(ex, out EquipmentState e) && e.OperatorId.IsValid);

            GameId b = Hire(50);
            Assert.AreEqual(OperatorResult.Success, _operators.TryAssign(ex, b));
            Board(b);
            _unpaid.Add(b);
            _bus.Publish(new PayrollPaidEvent(2, 0, 1, 1, 100));
            Assert.IsFalse(_operators.OperatorOf(ex).IsValid, "unpaid at the payday: gets out");
        }

        [Test]
        public void Seats_SurviveSaveAndLoad_InvalidOnesAreCleared()
        {
            GameId ex = ExcavatorWorkingOnA();
            Assert.AreEqual(EquipmentResult.Success, _fleet.TryAdd(Excavator, 6f, 9f, 0f, out GameId ex2));
            GameId a = Hire(50);
            GameId b = Hire(50);
            Assert.AreEqual(OperatorResult.Success, _operators.TryAssign(ex, a));
            Assert.AreEqual(OperatorResult.Success, _operators.TryAssign(ex2, b));
            string json = _fleet.CaptureJson();

            _fleet.ResetToNewGame();
            _fleet.RestoreJson(json, _fleet.SaveDataVersion);
            _activities.ResetToRoster();
            _unpaid.Add(b); // b is owed wages in the loaded game: its seat is cleared
            Assert.AreEqual(1, _operators.ResetToRoster());
            Assert.AreEqual(a, _operators.OperatorOf(ex), "kept through saving and loading");
            Assert.AreEqual(MinerActivity.Driving, _activities.Get(a), "loaded aboard");
            Assert.IsFalse(_operators.OperatorOf(ex2).IsValid, "a miner owed wages cannot keep a seat");
        }

        private OreVeinState Vein()
        {
            Assert.IsTrue(_veins.TryGet(_a, out OreVeinState vein));
            return vein;
        }
    }
}
