using System.Collections.Generic;
using GoldMineFrontier.Core;
using GoldMineFrontier.Data;
using GoldMineFrontier.Economy;
using GoldMineFrontier.UI;
using GoldMineFrontier.Vehicles;
using NUnit.Framework;
using UnityEditor;

namespace GoldMineFrontier.Tests.EditMode
{
    /// <summary>
    /// STEP 075: fuel, wear and repair (developer decisions) — a running machine burns its card's litres per hour and wears out over
    /// its card's hours, an empty tank stops it (Out of fuel), durability 0 breaks it and below 30 it may break down at random; at its
    /// parking spot it refuels from the fuel tank building by itself, elsewhere with Refuel; repair costs 20% of the price for the
    /// missing durability and is done at once; fuel is bought 100 L for $200 (STEP 132). Money and fuel never appear or vanish.
    /// (연료·마모·수리: 가동 중 소비·마모, 연료 없음·고장, 무작위 고장, 자동 보충·Refuel, 수리비, 연료 구매, 돈·연료 보존)
    /// </summary>
    public class EquipmentServiceTests
    {
        private const string Folder = "Assets/_Game/Data/Configs/Equipment/";
        private const string Excavator = "equipment.excavator_basic";
        private const string Truck = "equipment.dump_truck_basic";
        private const long Full = 100 * EquipmentFleet.DurabilityScale;

        private EquipmentModels _models;
        private EventBus _bus;
        private Inventory _inventory;
        private Wallet _wallet;
        private EquipmentFleet _fleet;
        private EquipmentPurchase _purchase;
        private EquipmentService _service;
        private List<ParkingSpot> _spots;
        private GameId _tank;
        private long _next;

        [SetUp]
        public void SetUp()
        {
            var errors = new List<string>();
            _models = EquipmentModels.TryCreate(new[]
            {
                AssetDatabase.LoadAssetAtPath<EquipmentDefinition>(Folder + "Equipment_ExcavatorBasic.asset"),
                AssetDatabase.LoadAssetAtPath<EquipmentDefinition>(Folder + "Equipment_DumpTruckBasic.asset"),
            }, errors);
            Assert.IsNotNull(_models, string.Join(" ", errors));
            Build(ServiceRules.Default);
        }

        [TearDown]
        public void TearDown()
        {
            _service?.Dispose();
        }

        private void Build(ServiceRules rules)
        {
            _service?.Dispose();
            _next = 0;
            _bus = new EventBus();
            _inventory = new Inventory(_bus, new[] { new StorageSetup("Fuel tank").Holds(ResourceType.Fuel, 2_000_000, 500_000) }, () => Next(EntityKind.Storage));
            _tank = _inventory.StorageIds[0];
            _spots = new List<ParkingSpot>();
            for (int i = 0; i < 6; i++)
            {
                _spots.Add(new ParkingSpot(4f + 4.5f * i, 9f, 0f));
            }
            _wallet = new Wallet(_bus, 10_000, Money.MaxAmount);
            _fleet = new EquipmentFleet(_bus, _models, _inventory, () => Next(EntityKind.Equipment));
            _purchase = new EquipmentPurchase(_fleet, _models, _wallet, () => Next(EntityKind.Transaction), _spots, _bus);
            _service = new EquipmentService(_fleet, _inventory, _wallet, () => Next(EntityKind.Transaction), () => Next(EntityKind.Transaction),
                _spots, rules, new GameRandom(75), _bus);
        }

        private GameId Next(EntityKind kind) => new GameId(kind, ++_next);

        private GameId Buy(string model)
        {
            Assert.AreEqual(BuyResult.Success, _purchase.TryBuy(model, out GameId id));
            return id;
        }

        private EquipmentState Get(GameId id)
        {
            Assert.IsTrue(_fleet.TryGet(id, out EquipmentState e));
            return e;
        }

        private void Minutes(int count)
        {
            for (int i = 0; i < count; i++)
            {
                _bus.Publish(new GameMinutePassedEvent(i + 1));
            }
        }

        private void Drain(GameId id, long leave)
        {
            EquipmentState e = Get(id);
            long amount = _fleet.FuelMilliliters(id) - leave;
            Assert.AreEqual(InventoryResult.Success, _inventory.TryRemove(Next(EntityKind.Transaction), e.TankStorageId, ResourceType.Fuel, amount, "test.drain"));
        }

        private long TotalFuel() => _inventory.TotalAmount(ResourceType.Fuel);

        [Test]
        public void RunningMachines_BurnFuelAndWear_ParkedOnesDoNot()
        {
            GameId truck = Buy(Truck);
            GameId excavator = Buy(Excavator);
            _fleet.TryChangeState(truck, EquipmentWorkState.Moving);
            _fleet.TryChangeState(excavator, EquipmentWorkState.Working);
            Minutes(60);
            Assert.AreEqual(152_000, _fleet.FuelMilliliters(truck), "truck 8 L an hour while driving");
            Assert.AreEqual(228_000, _fleet.FuelMilliliters(excavator), "excavator 12 L an hour while digging");
            Assert.AreEqual(Full - Full / 100, Get(truck).DurabilityFine, "1 point an hour (100 points over 100 hours)");
            Assert.AreEqual(99, Get(excavator).Durability);

            _fleet.TryChangeState(excavator, EquipmentWorkState.Moving);
            long before = _fleet.FuelMilliliters(excavator);
            Minutes(60);
            Assert.AreEqual(before, _fleet.FuelMilliliters(excavator), "an excavator driving does not count as working (developer decision)");

            _service.IsRunning = id => false;
            before = _fleet.FuelMilliliters(truck);
            Minutes(30);
            Assert.AreEqual(before, _fleet.FuelMilliliters(truck), "no operator at the wheel: not running");
        }

        [Test]
        public void EmptyTank_StopsTheMachine_WithoutGoingBelowZero()
        {
            GameId truck = Buy(Truck);
            _fleet.TryMove(truck, 0f, 0f, 0f); // away from the parking spots
            Drain(truck, 100);
            long total = TotalFuel();
            _fleet.TryChangeState(truck, EquipmentWorkState.Moving);
            Minutes(1);
            Assert.AreEqual(0, _fleet.FuelMilliliters(truck));
            Assert.AreEqual(EquipmentWorkState.OutOfFuel, Get(truck).WorkState);
            Assert.AreEqual(total - 100, TotalFuel(), "only the 100 mL left were burnt");
            Minutes(10);
            Assert.AreEqual(EquipmentWorkState.OutOfFuel, Get(truck).WorkState, "it waits for fuel");
        }

        [Test]
        public void AtItsParkingSpot_AMachineRefuelsFromTheFuelTank_ElsewhereWithTheButton()
        {
            GameId truck = Buy(Truck); // parked at spot 0
            Drain(truck, 150_000);
            long total = TotalFuel();
            Minutes(1);
            Assert.AreEqual(154_000, _fleet.FuelMilliliters(truck), "4 L a minute");
            Assert.AreEqual(496_000, _inventory.GetAmount(_tank, ResourceType.Fuel));
            Minutes(2);
            Assert.AreEqual(160_000, _fleet.FuelMilliliters(truck), "never more than the tank holds");
            Assert.AreEqual(total, TotalFuel(), "fuel only moves");

            _fleet.TryMove(truck, 0f, 0f, 0f);
            Drain(truck, 0);
            _fleet.TryChangeState(truck, EquipmentWorkState.OutOfFuel);
            Minutes(5);
            Assert.AreEqual(0, _fleet.FuelMilliliters(truck), "no refuelling away from the parking spots");
            Assert.AreEqual(ServiceResult.Success, _service.CheckRefuel(truck));
            Assert.AreEqual(ServiceResult.Success, _service.TryRefuel(truck));
            Assert.AreEqual(160_000, _fleet.FuelMilliliters(truck), "filled up");
            Assert.AreEqual(EquipmentWorkState.Parked, Get(truck).WorkState, "it can work again");
            Assert.AreEqual(ServiceResult.TankFull, _service.TryRefuel(truck));

            _fleet.TryChangeState(truck, EquipmentWorkState.Moving);
            Minutes(1);
            Assert.AreEqual(ServiceResult.NotStopped, _service.CheckRefuel(truck), "not while driving");
        }

        [Test]
        public void Refuel_WithAnEmptyFuelTank_ChangesNothing()
        {
            GameId truck = Buy(Truck);
            _fleet.TryMove(truck, 0f, 0f, 0f);
            Drain(truck, 10_000);
            Assert.AreEqual(InventoryResult.Success, _inventory.TryRemove(Next(EntityKind.Transaction), _tank, ResourceType.Fuel, 500_000, "test.empty"));
            Assert.AreEqual(ServiceResult.NoFuelInStock, _service.TryRefuel(truck));
            Assert.AreEqual(10_000, _fleet.FuelMilliliters(truck));

            Assert.AreEqual(InventoryResult.Success, _inventory.TryAdd(Next(EntityKind.Transaction), _tank, ResourceType.Fuel, 50_000, "test.some"));
            Assert.AreEqual(ServiceResult.Success, _service.TryRefuel(truck));
            Assert.AreEqual(60_000, _fleet.FuelMilliliters(truck), "as much as the stock allows");
            Assert.AreEqual(0, _service.FuelInStock());
        }

        [Test]
        public void WornOut_Breaks_AndRandomBreakdownsFollowTheChance()
        {
            Build(new ServiceRules(20, 30, 0, 4_000, 100_000, 150)); // no random breakdowns
            GameId truck = Buy(Truck);
            _fleet.TryMove(truck, 0f, 0f, 0f);
            _fleet.TryChangeDurability(truck, -(Full - 100));
            _fleet.TryChangeState(truck, EquipmentWorkState.Moving);
            Minutes(1);
            Assert.AreEqual(0, Get(truck).DurabilityFine);
            Assert.AreEqual(EquipmentWorkState.Broken, Get(truck).WorkState, "durability 0 always breaks it");

            GameId other = Buy(Truck);
            _fleet.TryChangeDurability(other, -(Full - 20 * EquipmentFleet.DurabilityScale));
            _fleet.TryChangeState(other, EquipmentWorkState.Moving);
            Minutes(300);
            Assert.AreEqual(EquipmentWorkState.Moving, Get(other).WorkState, "chance 0: no random breakdown");

            Build(new ServiceRules(20, 10_000, 1000, 4_000, 100_000, 150)); // certain breakdown below the line
            GameId sure = Buy(Truck);
            _fleet.TryChangeState(sure, EquipmentWorkState.Moving);
            Minutes(1);
            Assert.AreEqual(EquipmentWorkState.Broken, Get(sure).WorkState);
            Assert.Greater(Get(sure).Durability, 0, "broke down before it was worn out");

            // Developer rule: (30 − durability) × 0.5% per running hour. Durability about 20 → about 5% an hour.
            Build(ServiceRules.Default);
            GameId t = Buy(Truck);
            _fleet.TryMove(t, 0f, 0f, 0f);
            EquipmentState machine = Get(t);
            int broken = 0;
            const int Hours = 400;
            for (int hour = 0; hour < Hours; hour++)
            {
                long target = 20 * EquipmentFleet.DurabilityScale + 9_999;
                if (machine.DurabilityFine != target)
                {
                    _fleet.TryChangeDurability(t, target - machine.DurabilityFine);
                }
                long room = _inventory.GetFreeSpace(machine.TankStorageId, ResourceType.Fuel);
                if (room > 0)
                {
                    _inventory.TryAdd(Next(EntityKind.Transaction), machine.TankStorageId, ResourceType.Fuel, room, "test.topup");
                }
                if (machine.WorkState != EquipmentWorkState.Parked)
                {
                    _fleet.TryChangeState(t, EquipmentWorkState.Parked);
                }
                _fleet.TryChangeState(t, EquipmentWorkState.Moving);
                Minutes(60);
                if (machine.WorkState == EquipmentWorkState.Broken)
                {
                    broken++;
                }
            }
            Assert.That(broken, Is.InRange(6, 40), broken + " breakdowns in " + Hours + " running hours (expected about 20)");
            Assert.IsTrue(_service.IsWorn(t), "below 30 counts as worn");
        }

        [Test]
        public void Repair_CostsTheMissingShareOf20Percent_AndFixesABrokenMachine()
        {
            GameId truck = Buy(Truck); // $10,000 − $3,000
            Assert.AreEqual(ServiceResult.NotDamaged, _service.CheckRepair(truck));
            Assert.AreEqual(0, _service.RepairCost(truck));
            _fleet.TryChangeDurability(truck, -Full / 2);
            Assert.AreEqual(300, _service.RepairCost(truck), "half of $600");
            Assert.AreEqual(ServiceResult.Success, _service.TryRepair(truck));
            Assert.AreEqual(6_700, _wallet.Balance, "paid once");
            Assert.AreEqual(Full, Get(truck).DurabilityFine);

            _fleet.TryChangeDurability(truck, -1);
            Assert.AreEqual(1, _service.RepairCost(truck), "any wear costs at least $1 (rounded up)");

            GameId excavator = Buy(Excavator); // − $4,000 → $2,700
            _fleet.TryChangeDurability(excavator, -Full);
            _fleet.TryChangeState(excavator, EquipmentWorkState.Broken);
            Assert.AreEqual(800, _service.RepairCost(excavator), "20% of $4,000");
            Assert.AreEqual(ServiceResult.Success, _service.TryRepair(excavator));
            Assert.AreEqual(EquipmentWorkState.Parked, Get(excavator).WorkState, "it can work again");
            Assert.AreEqual(1_900, _wallet.Balance);

            _fleet.TryChangeDurability(excavator, -Full);
            Assert.AreEqual(MoneyResult.Success, _wallet.TrySpend(Next(EntityKind.Transaction), 1_500, "test.spend"));
            Assert.AreEqual(ServiceResult.InsufficientFunds, _service.TryRepair(excavator));
            Assert.AreEqual(400, _wallet.Balance, "refused: nothing paid");
            Assert.AreEqual(0, Get(excavator).DurabilityFine, "refused: nothing repaired");
        }

        [Test]
        public void BuyingFuel_Pays200For100Litres_AndRefusesWhenItDoesNotFit()
        {
            Assert.AreEqual(500_000, _service.FuelInStock());
            Assert.AreEqual(2_000_000, _service.FuelStockCapacity());
            Assert.AreEqual(ServiceResult.Success, _service.TryBuyFuel());
            Assert.AreEqual(600_000, _service.FuelInStock());
            Assert.AreEqual(9_800, _wallet.Balance, "STEP 132: 100 L for $200");

            Assert.AreEqual(InventoryResult.Success, _inventory.TryAdd(Next(EntityKind.Transaction), _tank, ResourceType.Fuel, 1_350_000, "test.fill"));
            Assert.AreEqual(ServiceResult.TankFull, _service.CheckBuyFuel(), "only 50 L of room");
            Assert.AreEqual(ServiceResult.TankFull, _service.TryBuyFuel());
            Assert.AreEqual(9_800, _wallet.Balance, "refused: nothing paid");

            Build(ServiceRules.Default);
            Assert.AreEqual(MoneyResult.Success, _wallet.TrySpend(Next(EntityKind.Transaction), 9_900, "test.spend"));
            Assert.AreEqual(ServiceResult.InsufficientFunds, _service.TryBuyFuel());
            Assert.AreEqual(500_000, _service.FuelInStock(), "refused: no fuel added");
            Assert.AreEqual(100, _wallet.Balance);
        }

        [Test]
        public void Texts_ForRefuelRepairAndTheFuelTankWindow()
        {
            Assert.AreEqual("Refuel", EquipmentInfoFormat.RefuelText(ServiceResult.Success));
            Assert.AreEqual("Tank full", EquipmentInfoFormat.RefuelText(ServiceResult.TankFull));
            Assert.AreEqual("Fuel tank empty", EquipmentInfoFormat.RefuelText(ServiceResult.NoFuelInStock));
            Assert.AreEqual("Repair $300", EquipmentInfoFormat.RepairText(300));
            Assert.AreEqual("Repair $1,200", EquipmentInfoFormat.RepairText(1_200));
            Assert.AreEqual("Repair", EquipmentInfoFormat.RepairText(0));
            Assert.AreEqual("25 / 100 Worn", EquipmentInfoFormat.WornText(25, 100));
            Assert.IsNull(EquipmentInfoFormat.ServiceProblemText(ServiceResult.Success));
            Assert.AreEqual("Not enough money.", EquipmentInfoFormat.ServiceProblemText(ServiceResult.InsufficientFunds));
            Assert.AreEqual("500.0 / 2,000.0 L", FuelTankFormat.StockText(500_000, 2_000_000));
            Assert.AreEqual("$1.50 / L", FuelTankFormat.PriceText(100_000, 150));
            Assert.AreEqual("Buy 100 L ($150)", FuelTankFormat.BuyText(ServiceResult.Success, 100_000, 150));
            Assert.AreEqual("Tank full", FuelTankFormat.BuyText(ServiceResult.TankFull, 100_000, 150));
            Assert.AreEqual("Not enough money", FuelTankFormat.BuyText(ServiceResult.InsufficientFunds, 100_000, 150));
        }

        [Test]
        public void FuelTankStorage_IsTheBuilding_NotAMachineTank()
        {
            GameId truck = Buy(Truck);
            Assert.AreEqual(_tank, _service.FuelTankStorage());
            Assert.AreNotEqual(Get(truck).TankStorageId, _service.FuelTankStorage());
        }
    }
}
