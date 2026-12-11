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
    /// STEP 071: excavators dig ore (developer decisions) — sent from the vein window, one per vein beside the miners, digging at
    /// the card rate (2 t/h) × the vein's hardness efficiency without an operator until STEP 072, only while Working at the vein.
    /// Ore taken from a vein always equals ore added to the storage (miners + excavator); excavator ore is named on the event so
    /// miners are credited only for their own ore; refusals change nothing; a dry vein or a broken machine lets the excavator go;
    /// the vein keeps its excavator through saving and loading (version 2, version 1 still loads).
    /// (굴착기 채굴: 카드 속도 × 단단함, 작업 중일 때만, 광맥마다 1대, 광석 총량 정확, 광부 몫 분리, 거절·해제·저장)
    /// </summary>
    public class ExcavatorMiningTests
    {
        private const string VeinFolder = "Assets/_Game/Data/Configs/OreVeins/";
        private const string EquipmentFolder = "Assets/_Game/Data/Configs/Equipment/";
        private const string Excavator = "equipment.excavator_basic";
        private const string Truck = "equipment.dump_truck_basic";

        private OreVeinDefinition _cardA;
        private OreVeinDefinition _cardB;
        private MiningRates _rates;
        private EquipmentModels _models;
        private EventBus _bus;
        private OreVeins _veins;
        private Inventory _inventory;
        private EquipmentFleet _fleet;
        private EquipmentJobs _jobs;
        private MiningProduction _production;
        private GameId _store;
        private GameId _a;
        private GameId _b;
        private long _next;
        private long _minute;
        private long _minerKilograms;
        private long _machineKilograms;

        [SetUp]
        public void SetUp()
        {
            _cardA = AssetDatabase.LoadAssetAtPath<OreVeinDefinition>(VeinFolder + "Vein_TestA.asset");
            _cardB = AssetDatabase.LoadAssetAtPath<OreVeinDefinition>(VeinFolder + "Vein_TestB.asset");
            var rules = AssetDatabase.LoadAssetAtPath<MiningDefinition>("Assets/_Game/Data/Configs/Mining/Mining_Default.asset");
            Assert.IsTrue(MiningRates.TryFrom(rules, out _rates));
            var errors = new List<string>();
            _models = EquipmentModels.TryCreate(new[]
            {
                AssetDatabase.LoadAssetAtPath<EquipmentDefinition>(EquipmentFolder + "Equipment_ExcavatorBasic.asset"),
                AssetDatabase.LoadAssetAtPath<EquipmentDefinition>(EquipmentFolder + "Equipment_DumpTruckBasic.asset"),
            }, errors);
            Assert.IsNotNull(_models, string.Join(" ", errors));
            _next = 0;
            _minute = 0;
            _minerKilograms = 0;
            _machineKilograms = 0;
            _bus = new EventBus();
            _bus.Subscribe<VeinChangedEvent>(e =>
            {
                if (e.Change == VeinChange.OreTaken)
                {
                    if (e.EquipmentId.IsValid) _machineKilograms += e.AmountKilograms;
                    else _minerKilograms += e.AmountKilograms;
                }
            });
            _veins = new OreVeins(_bus, new[] { new VeinSite("test_a", _cardA), new VeinSite("test_b", _cardB) },
                () => Next(EntityKind.OreVein), FindCard);
            _a = _veins.VeinIds[0];
            _b = _veins.VeinIds[1];
            _inventory = new Inventory(_bus, new[] { new StorageSetup("Ore storage").Holds(ResourceType.RawOre, 1_000_000_000) },
                () => Next(EntityKind.Storage));
            _store = _inventory.StorageIds[0];
            _fleet = new EquipmentFleet(_bus, _models, _inventory, () => Next(EntityKind.Equipment));
            _jobs = new EquipmentJobs(_veins, _fleet, _models, _bus);
            _production = new MiningProduction(_veins, _inventory, () => _store, _rates, () => Next(EntityKind.Transaction),
                () => Next(EntityKind.OreBatch), 0);
            _production.EquipmentKilogramsPerHour = _jobs.KilogramsPerHour;
        }

        [TearDown]
        public void TearDown()
        {
            _jobs?.Dispose();
        }

        private OreVeinDefinition FindCard(string key)
        {
            if (key == _cardA.DefinitionId) return _cardA;
            if (key == _cardB.DefinitionId) return _cardB;
            return null;
        }

        private GameId Next(EntityKind kind) => new GameId(kind, ++_next);

        private GameId Add(string model)
        {
            Assert.AreEqual(EquipmentResult.Success, _fleet.TryAdd(model, 4f, 9f, 0f, out GameId id));
            return id;
        }

        private OreVeinState Vein(GameId id)
        {
            Assert.IsTrue(_veins.TryGet(id, out OreVeinState vein));
            return vein;
        }

        // The scene's controller does this: drive (Moving), arrive (Working).
        private void Arrive(GameId machine)
        {
            Assert.AreEqual(EquipmentResult.Success, _fleet.TryChangeState(machine, EquipmentWorkState.Moving));
            Assert.AreEqual(EquipmentResult.Success, _fleet.TryChangeState(machine, EquipmentWorkState.Working));
        }

        private void Run(int minutes)
        {
            for (int i = 0; i < minutes; i++)
            {
                _production.ProduceMinute(++_minute);
            }
        }

        private long Stock => _inventory.GetAmount(_store, ResourceType.RawOre);

        private long Produced => Vein(_a).ProducedKilograms + Vein(_b).ProducedKilograms;

        // Card rate 2,000 kg/h × the vein's plain hardness efficiency.
        private long ExpectedPerHour(OreVeinDefinition card) => 2_000L * MiningCalculator.EfficiencyPermille(_rates, card.RockHardness) / 1000;

        [Test]
        public void Excavator_DigsCardRateTimesHardness_OnlyWhileWorking_AndEqualsFourStandardMiners()
        {
            GameId ex = Add(Excavator);
            Assert.AreEqual(EquipmentJobResult.Success, _jobs.CheckSend(_a));
            Assert.AreEqual(EquipmentJobResult.Success, _jobs.TrySend(_a, out GameId sent));
            Assert.AreEqual(ex, sent);
            Assert.AreEqual(ex, Vein(_a).EquipmentId);
            Assert.AreEqual(0, Vein(_a).WorkerCount, "it takes no miner spot");

            Run(60);
            Assert.AreEqual(0, Stock, "parked at the parking area: no digging yet");
            Assert.AreEqual(EquipmentResult.Success, _fleet.TryChangeState(ex, EquipmentWorkState.Moving));
            Run(60);
            Assert.AreEqual(0, Stock, "still driving: no digging");
            Assert.AreEqual(0, _production.EquipmentRate(Vein(_a)));

            Assert.AreEqual(EquipmentResult.Success, _fleet.TryChangeState(ex, EquipmentWorkState.Working));
            Assert.AreEqual(ExpectedPerHour(_cardA), _production.EquipmentRate(Vein(_a)), "shown rate");
            Run(60);
            Assert.AreEqual(ExpectedPerHour(_cardA), Stock, "one hour of digging at the card rate × hardness");
            long fourMiners = MiningCalculator.Kilograms(_rates, _cardA.RockHardness, 4, 60);
            Assert.AreEqual(fourMiners, Stock, "one excavator = four standard miners");
            Assert.AreEqual(Stock, Produced, "ore taken from the vein = ore in the storage");

            // On the harder vein it digs less, by the same hardness rule as the miners.
            Assert.AreEqual(EquipmentJobResult.Success, _jobs.TryRecall(_a));
            Assert.AreEqual(0, _production.EquipmentRate(Vein(_a)));
            Assert.AreEqual(EquipmentJobResult.Success, _jobs.TrySend(_b, ex));
            long before = Stock;
            Run(60);
            Assert.AreEqual(ExpectedPerHour(_cardB), Stock - before);
            Assert.Less(ExpectedPerHour(_cardB), ExpectedPerHour(_cardA));
        }

        [Test]
        public void MinersAndExcavator_Together_KeepOreExact_AndMinersGetOnlyTheirOwnOre()
        {
            for (int i = 0; i < 3; i++)
            {
                Assert.AreEqual(VeinResult.Success, _veins.TryAddWorker(_a, Next(EntityKind.Worker)));
            }
            GameId ex = Add(Excavator);
            Assert.AreEqual(EquipmentJobResult.Success, _jobs.TrySend(_a, ex));
            Arrive(ex);
            Run(500); // not a whole number of hours: leftovers below 1 kg carry over for each digger separately

            Assert.AreEqual(MiningCalculator.Kilograms(_rates, _cardA.RockHardness, 3, 500), _minerKilograms, "the miners' own ore");
            long machineWork = 2_000L * MiningCalculator.EfficiencyPermille(_rates, _cardA.RockHardness) * 500;
            Assert.AreEqual(machineWork / MiningCalculator.WorkUnitsPerKilogram, _machineKilograms, "the excavator's ore");
            Assert.AreEqual(Produced, _minerKilograms + _machineKilograms);
            Assert.AreEqual(Produced, Stock, "nothing lost or doubled");
            Assert.AreEqual(Vein(_a).InitialReserveKilograms, Vein(_a).RemainingKilograms + Vein(_a).ProducedKilograms);
        }

        [Test]
        public void Refusals_ChangeNothing()
        {
            Assert.AreEqual(EquipmentJobResult.NoFreeExcavator, _jobs.CheckSend(_a), "nothing owned");
            Assert.AreEqual(EquipmentJobResult.NoFreeExcavator, _jobs.TrySend(_a, out _));
            GameId truck = Add(Truck);
            Assert.AreEqual(EquipmentJobResult.NoFreeExcavator, _jobs.CheckSend(_a), "a truck does not dig");
            Assert.AreEqual(EquipmentJobResult.NotExcavator, _jobs.TrySend(_a, truck));
            Assert.AreEqual(EquipmentJobResult.UnknownEquipment, _jobs.TrySend(_a, new GameId(EntityKind.Equipment, 999)));
            Assert.AreEqual(EquipmentJobResult.UnknownVein, _jobs.TrySend(new GameId(EntityKind.OreVein, 999), out _));
            Assert.AreEqual(EquipmentJobResult.NotAssigned, _jobs.TryRecall(_a));

            GameId first = Add(Excavator);
            GameId second = Add(Excavator);
            Assert.AreEqual(EquipmentJobResult.Success, _jobs.TrySend(_a, first));
            Assert.AreEqual(EquipmentJobResult.VeinHasExcavator, _jobs.CheckSend(_a));
            Assert.AreEqual(EquipmentJobResult.VeinHasExcavator, _jobs.TrySend(_a, second), "one per vein");
            Assert.AreEqual(EquipmentJobResult.EquipmentBusy, _jobs.TrySend(_b, first), "one vein per machine");
            Assert.AreEqual(VeinResult.EquipmentAlreadyAssigned, _veins.TryAddEquipment(_b, first));
            Assert.AreEqual(VeinResult.EquipmentFull, _veins.TryAddEquipment(_a, second));

            Assert.AreEqual(EquipmentResult.Success, _fleet.TryChangeState(second, EquipmentWorkState.Broken));
            Assert.AreEqual(EquipmentJobResult.NoFreeExcavator, _jobs.CheckSend(_b), "a broken machine cannot go");
            Assert.AreEqual(EquipmentJobResult.EquipmentUnavailable, _jobs.TrySend(_b, second));

            Assert.AreEqual(first, Vein(_a).EquipmentId);
            Assert.IsFalse(Vein(_b).HasEquipment);
            Assert.AreEqual(_a, _jobs.FindVeinOf(first));
            Assert.AreEqual(GameId.None, _jobs.FindVeinOf(second));
            Assert.AreEqual(GameId.None, _jobs.FindVeinOf(truck));
        }

        [Test]
        public void DryVein_OrBrokenMachine_LetsTheExcavatorGo()
        {
            GameId ex = Add(Excavator);
            Assert.AreEqual(EquipmentJobResult.Success, _jobs.TrySend(_a, ex));
            Arrive(ex);
            Assert.AreEqual(VeinResult.Success, _veins.TryTakeOre(_a, Vein(_a).RemainingKilograms - 10, out _));
            long stockBefore = Stock;
            Run(10);
            Assert.IsTrue(Vein(_a).IsDepleted);
            Assert.AreEqual(10, Stock - stockBefore, "only the ore that was left");
            Assert.IsFalse(Vein(_a).HasEquipment, "a dry vein lets its excavator go");
            Assert.AreEqual(EquipmentJobResult.VeinDepleted, _jobs.TrySend(_a, ex));
            Assert.AreEqual(0, _jobs.KilogramsPerHour(ex), "no vein, no digging");

            Assert.AreEqual(EquipmentJobResult.Success, _jobs.TrySend(_b, ex));
            Assert.AreEqual(EquipmentResult.Success, _fleet.TryChangeState(ex, EquipmentWorkState.Broken));
            Assert.IsFalse(Vein(_b).HasEquipment, "a broken machine stops working the vein");
        }

        [Test]
        public void FullStorage_MakesTheExcavatorWait_WithoutLosingOre()
        {
            _inventory = new Inventory(_bus, new[] { new StorageSetup("Small ore storage").Holds(ResourceType.RawOre, 500) },
                () => Next(EntityKind.Storage));
            _store = _inventory.StorageIds[0];
            _fleet = new EquipmentFleet(_bus, _models, _inventory, () => Next(EntityKind.Equipment));
            _jobs.Dispose();
            _jobs = new EquipmentJobs(_veins, _fleet, _models, _bus);
            _production = new MiningProduction(_veins, _inventory, () => _store, _rates, () => Next(EntityKind.Transaction),
                () => Next(EntityKind.OreBatch), 0);
            _production.EquipmentKilogramsPerHour = _jobs.KilogramsPerHour;
            GameId ex = Add(Excavator);
            Assert.AreEqual(EquipmentJobResult.Success, _jobs.TrySend(_a, ex));
            Arrive(ex);
            Run(120);
            Assert.AreEqual(500, Stock);
            Assert.IsTrue(_production.IsStorageFull);
            Assert.AreEqual(500, Produced, "nothing taken from the vein that did not fit");
        }

        [Test]
        public void Saving_KeepsEachVeinsExcavator_AndOldSavesStillLoad()
        {
            GameId ex = Add(Excavator);
            Assert.AreEqual(EquipmentJobResult.Success, _jobs.TrySend(_b, ex));
            Assert.AreEqual(2, _veins.SaveDataVersion);
            string json = _veins.CaptureJson();
            var loaded = new OreVeins(null, new VeinSite[0], () => Next(EntityKind.OreVein), FindCard);
            Assert.IsTrue(loaded.TryValidateJson(json, 2, out string error), error);
            loaded.RestoreJson(json, 2);
            Assert.IsTrue(loaded.TryGet(_b, out OreVeinState vein));
            Assert.AreEqual(ex, vein.EquipmentId);
            Assert.AreEqual(_b, loaded.FindVeinOfEquipment(ex));
            Assert.AreEqual(json, loaded.CaptureJson(), "same data after a round trip");

            // Version 1 had no excavators: loads with none.
            var old = new OreVeins(null, new VeinSite[0], () => Next(EntityKind.OreVein), FindCard);
            old.RestoreJson(json, 1);
            Assert.IsTrue(old.TryGet(_b, out OreVeinState oldVein));
            Assert.IsFalse(oldVein.HasEquipment);

            // Broken data is refused.
            string twice = json.Replace("\"equipment\":0", "\"equipment\":" + ex.Value);
            Assert.IsFalse(loaded.TryValidateJson(twice, 2, out error), "one machine on two veins");
            string negative = json.Replace("\"equipment\":" + ex.Value, "\"equipment\":-3");
            Assert.IsFalse(loaded.TryValidateJson(negative, 2, out error), "negative id");

            // A loaded job for a machine that is not an owned excavator is dropped.
            var jobs = new EquipmentJobs(loaded, new EquipmentFleet(null, _models, _inventory, () => Next(EntityKind.Equipment)), _models, null);
            Assert.IsFalse(vein.HasEquipment, "unknown machine dropped from the vein");
            jobs.Dispose();
        }
    }
}
