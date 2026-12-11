using System.Collections.Generic;
using GoldMineFrontier.Core;
using GoldMineFrontier.Data;
using GoldMineFrontier.Economy;
using GoldMineFrontier.Vehicles;
using NUnit.Framework;
using UnityEditor;

namespace GoldMineFrontier.Tests.EditMode
{
    /// <summary>
    /// STEP 069: equipment runtime state (developer decisions) — each machine keeps its own fuel, durability, operator, work state,
    /// position and upgrade level (done criterion); new machines come with a full tank kept in the central inventory; work states
    /// Parked · Moving · Working · OutOfFuel · Broken change only as allowed; loading keeps everything, Moving/Working become Parked.
    /// (장비 런타임 상태: 장비마다 따로, 연료 가득, 상태 규칙, 저장·불러오기)
    /// </summary>
    public class EquipmentFleetTests
    {
        private const string Folder = "Assets/_Game/Data/Configs/Equipment/";
        private const string Excavator = "equipment.excavator_basic";
        private const string Truck = "equipment.dump_truck_basic";

        private EquipmentModels _models;
        private EventBus _bus;
        private Inventory _inventory;
        private EquipmentFleet _fleet;
        private List<EquipmentChangedEvent> _events;
        private long _next;

        [SetUp]
        public void SetUp()
        {
            var cards = new[]
            {
                AssetDatabase.LoadAssetAtPath<EquipmentDefinition>(Folder + "Equipment_ExcavatorBasic.asset"),
                AssetDatabase.LoadAssetAtPath<EquipmentDefinition>(Folder + "Equipment_DumpTruckBasic.asset"),
            };
            var errors = new List<string>();
            _models = EquipmentModels.TryCreate(cards, errors);
            Assert.IsNotNull(_models, string.Join(" ", errors));
            _next = 0;
            _bus = new EventBus();
            _inventory = new Inventory(_bus, new[] { new StorageSetup("Fuel tank").Holds(ResourceType.Fuel, 2_000_000, 500_000) }, () => Next(EntityKind.Storage));
            _fleet = NewFleet(_bus);
            _events = new List<EquipmentChangedEvent>();
            _bus.Subscribe<EquipmentChangedEvent>(e => _events.Add(e));
        }

        private GameId Next(EntityKind kind) => new GameId(kind, ++_next);

        private EquipmentFleet NewFleet(EventBus bus) => new EquipmentFleet(bus, _models, _inventory, () => Next(EntityKind.Equipment));

        private GameId Add(string model, float x = 0, float z = 0, float heading = 0)
        {
            Assert.AreEqual(EquipmentResult.Success, _fleet.TryAdd(model, x, z, heading, out GameId id));
            return id;
        }

        private EquipmentState Get(GameId id)
        {
            Assert.IsTrue(_fleet.TryGet(id, out EquipmentState e));
            return e;
        }

        [Test]
        public void NewMachine_HasAFullTankInTheInventory_AndStartsParked()
        {
            int storagesBefore = _inventory.StorageIds.Count;
            GameId ex = Add(Excavator, 5, -3, 90);
            EquipmentState e = Get(ex);
            Assert.AreEqual(EntityKind.Equipment, ex.Kind);
            Assert.AreEqual(Excavator, e.DefinitionId);
            Assert.AreEqual(240_000, _fleet.FuelMilliliters(ex), "developer decision: a full 240 L tank");
            Assert.AreEqual(240_000, _fleet.FuelCapacityMilliliters(ex));
            Assert.AreEqual(storagesBefore + 1, _inventory.StorageIds.Count, "the tank is a storage in the central inventory");
            Assert.AreEqual(240_000, _inventory.GetAmount(e.TankStorageId, ResourceType.Fuel));
            Assert.IsFalse(_inventory.Holds(e.TankStorageId, ResourceType.RawOre), "an excavator carries no ore");
            Assert.AreEqual(100, e.Durability);
            Assert.AreEqual(100 * EquipmentFleet.DurabilityScale, e.DurabilityFine);
            Assert.AreEqual(GameId.None, e.OperatorId);
            Assert.AreEqual(EquipmentWorkState.Parked, e.WorkState);
            Assert.AreEqual((5f, -3f, 90f), (e.X, e.Z, e.Heading));
            Assert.AreEqual(0, e.UpgradeLevel);
            Assert.AreEqual(1, _events.Count);
            Assert.AreEqual(EquipmentChange.Added, _events[0].Change);

            GameId truck = Add(Truck);
            Assert.AreEqual(160_000, _fleet.FuelMilliliters(truck), "a full 160 L tank");
            Assert.AreEqual(10_000, _inventory.GetCapacity(Get(truck).TankStorageId, ResourceType.RawOre), "10 t load space");
            Assert.AreEqual(0, _inventory.GetAmount(Get(truck).TankStorageId, ResourceType.RawOre), "starts empty");
        }

        [Test]
        public void TwoMachinesOfTheSameModel_KeepSeparateStates()
        {
            GameId a = Add(Excavator, 1, 1, 0);
            GameId b = Add(Excavator, 2, 2, 0);
            Assert.AreNotEqual(a, b);
            Assert.AreNotEqual(Get(a).TankStorageId, Get(b).TankStorageId, "a tank each");

            Assert.AreEqual(InventoryResult.Success, _inventory.TryRemove(Next(EntityKind.Transaction), Get(a).TankStorageId, ResourceType.Fuel, 40_000, "test.burn"));
            Assert.AreEqual(EquipmentResult.Success, _fleet.TryChangeDurability(a, -12_345));
            Assert.AreEqual(EquipmentResult.Success, _fleet.TryChangeState(a, EquipmentWorkState.Working));
            Assert.AreEqual(EquipmentResult.Success, _fleet.TryMove(a, 10, -20, 180));
            Assert.AreEqual(EquipmentResult.Success, _fleet.TrySetOperator(a, new GameId(EntityKind.Worker, 7)));
            Assert.AreEqual(EquipmentResult.Success, _fleet.TrySetUpgrade(a, 2));

            Assert.AreEqual(200_000, _fleet.FuelMilliliters(a));
            Assert.AreEqual(240_000, _fleet.FuelMilliliters(b), "the other excavator's fuel is untouched");
            Assert.AreEqual(100 * EquipmentFleet.DurabilityScale - 12_345, Get(a).DurabilityFine);
            Assert.AreEqual(98, Get(a).Durability, "whole points rounded down");
            Assert.AreEqual(100, Get(b).Durability);
            Assert.AreEqual(EquipmentWorkState.Working, Get(a).WorkState);
            Assert.AreEqual(EquipmentWorkState.Parked, Get(b).WorkState);
            Assert.AreEqual((10f, -20f, 180f), (Get(a).X, Get(a).Z, Get(a).Heading));
            Assert.AreEqual((2f, 2f), (Get(b).X, Get(b).Z));
            Assert.AreEqual(new GameId(EntityKind.Worker, 7), Get(a).OperatorId);
            Assert.AreEqual(GameId.None, Get(b).OperatorId);
            Assert.AreEqual(2, Get(a).UpgradeLevel);
            Assert.AreEqual(0, Get(b).UpgradeLevel);
        }

        [Test]
        public void WorkStates_ChangeOnlyAsAllowed()
        {
            GameId id = Add(Truck);
            var s = EquipmentWorkState.Parked;
            Assert.IsTrue(EquipmentFleet.IsAllowed(s, EquipmentWorkState.Moving));
            Assert.IsTrue(EquipmentFleet.IsAllowed(s, EquipmentWorkState.Working));
            foreach (EquipmentWorkState from in new[] { EquipmentWorkState.Parked, EquipmentWorkState.Moving, EquipmentWorkState.Working })
            {
                Assert.IsTrue(EquipmentFleet.IsAllowed(from, EquipmentWorkState.OutOfFuel), from + " can run dry");
                Assert.IsTrue(EquipmentFleet.IsAllowed(from, EquipmentWorkState.Broken), from + " can break");
            }
            Assert.IsFalse(EquipmentFleet.IsAllowed(EquipmentWorkState.OutOfFuel, EquipmentWorkState.Working), "refuel first");
            Assert.IsFalse(EquipmentFleet.IsAllowed(EquipmentWorkState.Broken, EquipmentWorkState.Moving), "repair first");
            Assert.IsFalse(EquipmentFleet.IsAllowed(EquipmentWorkState.Broken, EquipmentWorkState.OutOfFuel));
            Assert.IsTrue(EquipmentFleet.IsAllowed(EquipmentWorkState.OutOfFuel, EquipmentWorkState.Parked));
            Assert.IsTrue(EquipmentFleet.IsAllowed(EquipmentWorkState.Broken, EquipmentWorkState.Parked));

            Assert.AreEqual(EquipmentResult.Success, _fleet.TryChangeState(id, EquipmentWorkState.Moving));
            Assert.AreEqual(EquipmentResult.Success, _fleet.TryChangeState(id, EquipmentWorkState.Broken));
            _events.Clear();
            Assert.AreEqual(EquipmentResult.NotAllowed, _fleet.TryChangeState(id, EquipmentWorkState.Working));
            Assert.AreEqual(EquipmentResult.NotAllowed, _fleet.TryChangeState(id, EquipmentWorkState.Broken), "already broken");
            Assert.AreEqual(EquipmentWorkState.Broken, Get(id).WorkState);
            Assert.IsEmpty(_events, "a refused change sends nothing");
            Assert.AreEqual(EquipmentResult.Success, _fleet.TryChangeState(id, EquipmentWorkState.Parked));
            Assert.AreEqual(EquipmentChange.StateChanged, _events[0].Change);
            Assert.AreEqual(EquipmentWorkState.Parked, _events[0].State);
            Assert.AreEqual(EquipmentResult.UnknownEquipment, _fleet.TryChangeState(new GameId(EntityKind.Equipment, 999), EquipmentWorkState.Moving));
        }

        [Test]
        public void BadRequests_AreRefused_AndChangeNothing()
        {
            int storages = _inventory.StorageIds.Count;
            Assert.AreEqual(EquipmentResult.UnknownModel, _fleet.TryAdd("equipment.ghost", 0, 0, 0, out GameId none));
            Assert.AreEqual(GameId.None, none);
            Assert.AreEqual(EquipmentResult.InvalidValue, _fleet.TryAdd(Excavator, float.NaN, 0, 0, out _));
            Assert.AreEqual(EquipmentResult.InvalidValue, _fleet.TryAdd(Excavator, 0, 20_000, 0, out _));
            Assert.AreEqual(EquipmentResult.InvalidValue, _fleet.TryAdd(Excavator, 0, 0, 360, out _));
            var badIds = new EquipmentFleet(_bus, _models, _inventory, () => new GameId(EntityKind.Worker, 1));
            Assert.AreEqual(EquipmentResult.InvalidId, badIds.TryAdd(Excavator, 0, 0, 0, out _));
            Assert.AreEqual(0, _fleet.Count);
            Assert.AreEqual(storages, _inventory.StorageIds.Count, "no tank left behind");
            Assert.IsEmpty(_events);

            GameId id = Add(Excavator);
            Assert.AreEqual(EquipmentResult.InvalidValue, _fleet.TryChangeDurability(id, 0));
            Assert.AreEqual(EquipmentResult.Success, _fleet.TryChangeDurability(id, 5), "already full: stays full");
            Assert.AreEqual(100, Get(id).Durability);
            Assert.AreEqual(EquipmentResult.Success, _fleet.TryChangeDurability(id, -1_000_000_000));
            Assert.AreEqual(0, Get(id).DurabilityFine, "never below 0");
            Assert.AreEqual(EquipmentResult.InvalidValue, _fleet.TrySetUpgrade(id, EquipmentFleet.MaxUpgradeLevel + 1));
            Assert.AreEqual(EquipmentResult.InvalidValue, _fleet.TrySetUpgrade(id, -1));
            Assert.AreEqual(EquipmentResult.InvalidId, _fleet.TrySetOperator(id, new GameId(EntityKind.Equipment, 3)), "only workers drive");
            Assert.AreEqual(EquipmentResult.InvalidValue, _fleet.TryMove(id, float.PositiveInfinity, 0, 0));
            Assert.AreEqual(EquipmentResult.UnknownEquipment, _fleet.TryMove(new GameId(EntityKind.Equipment, 999), 0, 0, 0));
            Assert.AreEqual(0, _fleet.FuelMilliliters(new GameId(EntityKind.Equipment, 999)));
        }

        [Test]
        public void SaveAndLoad_KeepsEachMachine_MovingAndWorkingBecomeParked()
        {
            GameId a = Add(Excavator, 3, 4, 45);
            GameId b = Add(Truck, -7, 8, 270);
            GameId c = Add(Truck);
            GameId d = Add(Excavator);
            _fleet.TryChangeState(a, EquipmentWorkState.Working);
            _fleet.TryChangeState(b, EquipmentWorkState.Moving);
            _fleet.TryChangeState(c, EquipmentWorkState.OutOfFuel);
            _fleet.TryChangeState(d, EquipmentWorkState.Broken);
            _fleet.TryChangeDurability(a, -33_333);
            _fleet.TrySetOperator(a, new GameId(EntityKind.Worker, 12));
            _fleet.TrySetUpgrade(b, 1);
            string json = _fleet.CaptureJson();

            var bus = new EventBus();
            int loadEvents = 0;
            bus.Subscribe<EquipmentChangedEvent>(e => loadEvents++);
            EquipmentFleet loaded = NewFleet(bus);
            Assert.AreEqual("vehicles.fleet", loaded.SaveKey);
            Assert.IsTrue(loaded.TryValidateJson(json, 1, out string error), error);
            loaded.RestoreJson(json, 1);
            Assert.AreEqual(0, loadEvents, "loading sends no change events");
            CollectionAssert.AreEqual(new[] { a, b, c, d }, loaded.EquipmentIds, "same ids, same order");

            Assert.IsTrue(loaded.TryGet(a, out EquipmentState la));
            Assert.AreEqual(EquipmentWorkState.Parked, la.WorkState, "developer decision: work stops on loading");
            Assert.AreEqual((3f, 4f, 45f), (la.X, la.Z, la.Heading), "same place");
            Assert.AreEqual(Get(a).DurabilityFine, la.DurabilityFine);
            Assert.AreEqual(new GameId(EntityKind.Worker, 12), la.OperatorId);
            Assert.AreEqual(Get(a).TankStorageId, la.TankStorageId);
            Assert.AreEqual(240_000, loaded.FuelMilliliters(a), "fuel stays in its inventory storage");
            Assert.IsTrue(loaded.TryGet(b, out EquipmentState lb));
            Assert.AreEqual(EquipmentWorkState.Parked, lb.WorkState);
            Assert.AreEqual(1, lb.UpgradeLevel);
            Assert.AreEqual(EquipmentWorkState.OutOfFuel, loaded.TryGet(c, out EquipmentState lc) ? lc.WorkState : default, "stays out of fuel");
            Assert.AreEqual(EquipmentWorkState.Broken, loaded.TryGet(d, out EquipmentState ld) ? ld.WorkState : default, "stays broken");
            Assert.AreEqual(EquipmentResult.NotAllowed, loaded.TryChangeState(d, EquipmentWorkState.Working), "the rules hold after loading");

            loaded.ResetToNewGame();
            Assert.AreEqual(0, loaded.Count);
        }

        [TestCase("{\"equipment\":[{\"id\":0,\"modelId\":\"equipment.excavator_basic\",\"tankStorageId\":5}]}", TestName = "BrokenFleet_IdZero")]
        [TestCase("{\"equipment\":[{\"id\":1,\"modelId\":\"equipment.ghost\",\"tankStorageId\":5}]}", TestName = "BrokenFleet_UnknownModel")]
        [TestCase("{\"equipment\":[{\"id\":1,\"modelId\":\"equipment.excavator_basic\",\"tankStorageId\":0}]}", TestName = "BrokenFleet_NoTank")]
        [TestCase("{\"equipment\":[{\"id\":1,\"modelId\":\"equipment.excavator_basic\",\"tankStorageId\":5},{\"id\":2,\"modelId\":\"equipment.excavator_basic\",\"tankStorageId\":5}]}", TestName = "BrokenFleet_SharedTank")]
        [TestCase("{\"equipment\":[{\"id\":1,\"modelId\":\"equipment.excavator_basic\",\"tankStorageId\":5},{\"id\":1,\"modelId\":\"equipment.excavator_basic\",\"tankStorageId\":6}]}", TestName = "BrokenFleet_IdTwice")]
        [TestCase("{\"equipment\":[{\"id\":1,\"modelId\":\"equipment.excavator_basic\",\"tankStorageId\":5,\"durabilityFine\":1000001}]}", TestName = "BrokenFleet_DurabilityTooHigh")]
        [TestCase("{\"equipment\":[{\"id\":1,\"modelId\":\"equipment.excavator_basic\",\"tankStorageId\":5,\"state\":9}]}", TestName = "BrokenFleet_UnknownState")]
        [TestCase("{\"equipment\":[{\"id\":1,\"modelId\":\"equipment.excavator_basic\",\"tankStorageId\":5,\"heading\":400}]}", TestName = "BrokenFleet_BadHeading")]
        [TestCase("{\"equipment\":[{\"id\":1,\"modelId\":\"equipment.excavator_basic\",\"tankStorageId\":5,\"upgradeLevel\":4}]}", TestName = "BrokenFleet_UpgradeTooHigh")]
        [TestCase("{\"equipment\":[null]}", TestName = "BrokenFleet_NullEntry")]
        [TestCase("not json", TestName = "BrokenFleet_NotJson")]
        [TestCase("", TestName = "BrokenFleet_Empty")]
        public void BrokenSaveData_IsRefused(string json)
        {
            GameId a = Add(Excavator);
            Assert.IsFalse(_fleet.TryValidateJson(json, 1, out string error));
            Assert.IsNotEmpty(error);
            Assert.IsTrue(_fleet.Contains(a), "the current fleet is untouched");
            Assert.IsFalse(_fleet.TryValidateJson(_fleet.CaptureJson(), 2, out error), "unknown version");
        }
    }
}
