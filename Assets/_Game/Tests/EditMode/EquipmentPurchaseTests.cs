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
    /// STEP 070: buying equipment (developer decisions) — pay once, register at the first free parking spot with a full tank, at most
    /// 2 excavators and 4 trucks; a refused purchase changes nothing, a failed registration pays the money back, repeated taps buy one
    /// machine each; money spent always equals the prices of the machines owned (done criterion).
    /// (장비 구매: 한 번 지불·주차 칸 등록·보유 한도·거절 시 그대로·등록 실패 환불·중복 방지·돈과 장비 수 일치)
    /// </summary>
    public class EquipmentPurchaseTests
    {
        private const string Folder = "Assets/_Game/Data/Configs/Equipment/";
        private const string Excavator = "equipment.excavator_basic";
        private const string Truck = "equipment.dump_truck_basic";

        private EquipmentModels _models;
        private EventBus _bus;
        private Inventory _inventory;
        private Wallet _wallet;
        private EquipmentFleet _fleet;
        private EquipmentPurchase _purchase;
        private List<ParkingSpot> _spots;
        private List<EquipmentPurchasedEvent> _bought;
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
            _next = 0;
            _bus = new EventBus();
            _inventory = new Inventory(_bus, new[] { new StorageSetup("Fuel tank").Holds(ResourceType.Fuel, 2_000_000) }, () => Next(EntityKind.Storage));
            _spots = new List<ParkingSpot>();
            for (int i = 0; i < 6; i++)
            {
                _spots.Add(new ParkingSpot(4f + 4.5f * i, 9f, 0f));
            }
            Build(10_000, () => Next(EntityKind.Equipment));
        }

        private void Build(long money, System.Func<GameId> equipmentIds)
        {
            _wallet = new Wallet(_bus, money, Money.MaxAmount);
            _fleet = new EquipmentFleet(_bus, _models, _inventory, equipmentIds);
            _purchase = new EquipmentPurchase(_fleet, _models, _wallet, () => Next(EntityKind.Transaction), _spots, _bus);
            _bought = new List<EquipmentPurchasedEvent>();
            _bus.Subscribe<EquipmentPurchasedEvent>(e => _bought.Add(e));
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

        [Test]
        public void Buying_PaysOnce_AndParksAFullMachineAtTheFirstFreeSpot()
        {
            Assert.AreEqual(BuyResult.Success, _purchase.CheckBuy(Excavator));
            GameId ex = Buy(Excavator);
            Assert.AreEqual(6_000, _wallet.Balance, "$4,000 paid once");
            Assert.AreEqual(1, _fleet.Count);
            Assert.AreEqual((4f, 9f, 0f), (Get(ex).X, Get(ex).Z, Get(ex).Heading), "first parking spot");
            Assert.AreEqual(240_000, _fleet.FuelMilliliters(ex), "full tank");
            Assert.AreEqual(1, _bought.Count);
            Assert.AreEqual(ex, _bought[0].EquipmentId);
            Assert.AreEqual(4_000, _bought[0].Price);
            Assert.IsTrue(_wallet.IsProcessed(_bought[0].TransactionId), "paid with the event's transaction");

            GameId truck = Buy(Truck);
            Assert.AreEqual(3_000, _wallet.Balance);
            Assert.AreEqual(8.5f, Get(truck).X, "second spot");
            Assert.AreEqual(1, _purchase.CountOwned(Excavator));
            Assert.AreEqual(1, _purchase.CountOwned(Truck));

            Assert.AreEqual(EquipmentResult.Success, _fleet.TryMove(ex, 0f, 0f, 0f));
            Assert.AreEqual(0, _purchase.FindFreeSpot(), "a spot is free again once its machine drives away");
        }

        [Test]
        public void Refusals_ChangeNothing()
        {
            Build(100_000, () => Next(EntityKind.Equipment));
            Buy(Excavator);
            Buy(Excavator);
            long money = _wallet.Balance;
            Assert.AreEqual(BuyResult.LimitReached, _purchase.CheckBuy(Excavator), "developer decision: at most 2 excavators");
            Assert.AreEqual(BuyResult.LimitReached, _purchase.TryBuy(Excavator, out GameId none));
            Assert.AreEqual(GameId.None, none);
            for (int i = 0; i < 4; i++)
            {
                Buy(Truck);
            }
            Assert.AreEqual(BuyResult.LimitReached, _purchase.TryBuy(Truck, out _), "at most 4 trucks");
            Assert.AreEqual(BuyResult.UnknownModel, _purchase.TryBuy("equipment.ghost", out _));
            Assert.AreEqual(6, _fleet.Count);
            Assert.AreEqual(money - 4 * 3_000, _wallet.Balance);
            Assert.AreEqual(6, _bought.Count);

            // Not enough money.
            Build(3_500, () => Next(EntityKind.Equipment));
            Assert.AreEqual(BuyResult.InsufficientFunds, _purchase.CheckBuy(Excavator));
            Assert.AreEqual(BuyResult.InsufficientFunds, _purchase.TryBuy(Excavator, out _));
            Assert.AreEqual(3_500, _wallet.Balance);
            Assert.AreEqual(0, _fleet.Count);
            Assert.AreEqual(BuyResult.Success, _purchase.TryBuy(Truck, out _), "the cheaper truck is still affordable");

            // Parking full.
            _spots.RemoveRange(1, 5);
            Build(100_000, () => Next(EntityKind.Equipment));
            Buy(Truck);
            Assert.AreEqual(BuyResult.NoParkingSpot, _purchase.TryBuy(Truck, out _));
            Assert.AreEqual(97_000, _wallet.Balance);
            Assert.AreEqual(1, _fleet.Count);
        }

        [Test]
        public void FailedRegistration_PaysTheMoneyBack()
        {
            int storages = _inventory.StorageIds.Count;
            Build(10_000, () => new GameId(EntityKind.Worker, 1)); // the fleet refuses this id after the payment
            Assert.AreEqual(BuyResult.Success, _purchase.CheckBuy(Excavator), "everything checkable looks fine");
            UnityEngine.TestTools.LogAssert.Expect(UnityEngine.LogType.Error, new System.Text.RegularExpressions.Regex("could not register"));
            Assert.AreEqual(BuyResult.RegisterFailed, _purchase.TryBuy(Excavator, out GameId id));
            Assert.AreEqual(GameId.None, id);
            Assert.AreEqual(10_000, _wallet.Balance, "refunded");
            Assert.AreEqual(0, _fleet.Count);
            Assert.AreEqual(storages, _inventory.StorageIds.Count, "no tank left behind");
            Assert.IsEmpty(_bought);
        }

        [Test]
        public void RepeatedTaps_BuyOneMachineEach_AndABuyInsideABuyIsRefused()
        {
            BuyResult inner = BuyResult.Success;
            bool tried = false;
            _bus.Subscribe<EquipmentPurchasedEvent>(e =>
            {
                if (!tried)
                {
                    tried = true;
                    inner = _purchase.TryBuy(Truck, out _);
                }
            });
            Buy(Excavator);
            Assert.AreEqual(BuyResult.Busy, inner);
            Assert.AreEqual(1, _fleet.Count);
            Assert.AreEqual(6_000, _wallet.Balance);

            Buy(Truck);
            Buy(Truck);
            Assert.AreEqual(BuyResult.InsufficientFunds, _purchase.TryBuy(Truck, out _), "$0 left after three taps");
            Assert.AreEqual(3, _fleet.Count);
            Assert.AreEqual(0, _wallet.Balance);
        }

        [Test]
        public void ManyPurchases_MoneySpentEqualsThePricesOwned()
        {
            const long start = 50_000;
            Build(start, () => Next(EntityKind.Equipment));
            var random = new System.Random(70);
            long added = 0;
            for (int i = 0; i < 300; i++)
            {
                if (random.Next(4) == 0)
                {
                    long gift = random.Next(1, 5_000);
                    Assert.AreEqual(MoneyResult.Success, _wallet.TryAdd(Next(EntityKind.Transaction), gift, "test.gift"));
                    added += gift;
                }
                string model = random.Next(2) == 0 ? Excavator : Truck;
                BuyResult check = _purchase.CheckBuy(model);
                Assert.AreEqual(check, _purchase.TryBuy(model, out _), "the check tells the truth");
                if (random.Next(10) == 0 && _fleet.Count > 0)
                {
                    GameId any = _fleet.EquipmentIds[random.Next(_fleet.Count)];
                    _fleet.TryMove(any, random.Next(-25, 25), -20f, 0f); // frees a spot, owned count stays
                }
            }
            long prices = 0;
            foreach (GameId id in _fleet.EquipmentIds)
            {
                prices += Get(id).Model.PurchasePrice;
            }
            Assert.AreEqual(start + added - _wallet.Balance, prices, "money spent = prices of the machines owned");
            Assert.AreEqual(_fleet.Count, _bought.Count, "one purchase event per machine");
            Assert.LessOrEqual(_purchase.CountOwned(Excavator), 2);
            Assert.LessOrEqual(_purchase.CountOwned(Truck), 4);
        }
    }
}
