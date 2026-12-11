using GoldMineFrontier.Core;
using GoldMineFrontier.Economy;
using GoldMineFrontier.Logistics;
using GoldMineFrontier.UI;
using GoldMineFrontier.Vehicles;
using NUnit.Framework;
using UnityEngine;

namespace GoldMineFrontier.Tests.EditMode
{
    /// <summary>
    /// STEP 079: truck unloading into the crusher hopper (developer decisions: 2 t a game minute, as much as fits, then the truck waits at
    /// the spot while the hopper is full). Ore moves only by central inventory transfers, keeps its gold share, and the totals never change.
    /// (트럭 하역: 1분마다 2 t, 투입구가 가득 차면 부분 하역 후 기다림, 빈 트럭은 바로 끝, 금·총량 보존, 무작위 반복, 하역 자리 연결, 글자)
    /// </summary>
    public class TruckUnloadingTests
    {
        private const long Ton = 1_000;

        private Inventory _inventory;
        private GameId _ore;
        private GameId _hopper;
        private GameId _truckA;
        private GameId _truckB;
        private long _next;

        private static readonly GameId TruckIdA = new GameId(EntityKind.Equipment, 1);
        private static readonly GameId TruckIdB = new GameId(EntityKind.Equipment, 2);
        private static readonly GameId Vein = new GameId(EntityKind.OreVein, 1);

        [SetUp]
        public void SetUp()
        {
            _next = 0;
            _inventory = new Inventory(new EventBus(), new[]
            {
                new StorageSetup("Ore").Holds(ResourceType.RawOre, 200 * Ton),
                new StorageSetup("Crusher").Holds(ResourceType.RawOre, 20 * Ton),
                new StorageSetup("Truck A").Holds(ResourceType.Fuel, 160_000, 160_000).Holds(ResourceType.RawOre, 10 * Ton),
                new StorageSetup("Truck B").Holds(ResourceType.Fuel, 160_000, 160_000).Holds(ResourceType.RawOre, 10 * Ton),
            }, () => Next(EntityKind.Storage));
            _ore = _inventory.StorageIds[0];
            _hopper = _inventory.StorageIds[1];
            _truckA = _inventory.StorageIds[2];
            _truckB = _inventory.StorageIds[3];
        }

        private GameId Next(EntityKind kind) => new GameId(kind, ++_next);

        private GameId Bed(GameId truck) => truck == TruckIdA ? _truckA : truck == TruckIdB ? _truckB : GameId.None;

        private void AddOre(GameId storage, long kilograms, long goldMilligrams)
        {
            Assert.IsTrue(OreBatch.TryCreate(Next(EntityKind.OreBatch), kilograms, goldMilligrams, Vein, out OreBatch batch));
            Assert.AreEqual(InventoryResult.Success,
                _inventory.TryAddOre(Next(EntityKind.Transaction), storage, ResourceType.RawOre, batch, "test ore"));
        }

        private TruckUnloading NewUnloading(long perMinute = 2 * Ton) =>
            new TruckUnloading(_inventory, () => _hopper, Bed, () => Next(EntityKind.Transaction), perMinute);

        private TruckLoading NewLoading(long perMinute = Ton) =>
            new TruckLoading(_inventory, () => _ore, Bed, () => Next(EntityKind.Transaction), perMinute);

        [Test]
        public void UnloadsTwoTonsAMinute_UntilEmpty()
        {
            AddOre(_truckA, 10 * Ton, 90_000); // 9 g/t
            TruckUnloading unloading = NewUnloading();
            for (int minute = 1; minute <= 4; minute++)
            {
                Assert.AreEqual(SpotWork.Working, unloading.UnloadMinute(TruckIdA, out long moved), "minute " + minute);
                Assert.AreEqual(2 * Ton, moved);
                Assert.AreEqual(10 * Ton - minute * 2 * Ton, _inventory.GetAmount(_truckA, ResourceType.RawOre));
            }
            Assert.AreEqual(SpotWork.Finished, unloading.UnloadMinute(TruckIdA, out long last), "five minutes for 10 t");
            Assert.AreEqual(2 * Ton, last);
            Assert.AreEqual(0, _inventory.GetAmount(_truckA, ResourceType.RawOre));
            Assert.AreEqual(10 * Ton, _inventory.GetAmount(_hopper, ResourceType.RawOre));
            Assert.AreEqual(90_000, _inventory.GetOreGold(_hopper, ResourceType.RawOre), "all the gold went into the hopper");
            Assert.AreEqual(0, _inventory.GetOreGold(_truckA, ResourceType.RawOre));

            Assert.AreEqual(SpotWork.Finished, unloading.UnloadMinute(TruckIdA, out long none), "an empty truck is finished at once");
            Assert.AreEqual(0, none);
        }

        [Test]
        public void HopperFull_UnloadsWhatFits_ThenWaits_AndGoesOnWhenThereIsRoom()
        {
            AddOre(_hopper, 15 * Ton, 0);
            AddOre(_truckA, 10 * Ton, 50_000);
            TruckUnloading unloading = NewUnloading();
            Assert.AreEqual(SpotWork.Working, unloading.UnloadMinute(TruckIdA, out _));
            Assert.AreEqual(SpotWork.Working, unloading.UnloadMinute(TruckIdA, out _));
            Assert.AreEqual(SpotWork.Blocked, unloading.UnloadMinute(TruckIdA, out long part), "the hopper filled up: partial unloading");
            Assert.AreEqual(Ton, part, "only the last 1 t fitted");
            Assert.AreEqual(20 * Ton, _inventory.GetAmount(_hopper, ResourceType.RawOre));
            Assert.AreEqual(5 * Ton, _inventory.GetAmount(_truckA, ResourceType.RawOre), "5 t stays aboard");
            Assert.AreEqual(25_000, _inventory.GetOreGold(_truckA, ResourceType.RawOre), "the rest keeps its share of gold");

            Assert.AreEqual(SpotWork.Blocked, unloading.UnloadMinute(TruckIdA, out long nothing), "still full: it keeps waiting");
            Assert.AreEqual(0, nothing);

            // the crusher takes 3 t out (STEP 083 will do this)
            Assert.AreEqual(InventoryResult.Success,
                _inventory.TryTransfer(Next(EntityKind.Transaction), _hopper, _ore, ResourceType.RawOre, 3 * Ton, "test crusher"));
            Assert.AreEqual(SpotWork.Working, unloading.UnloadMinute(TruckIdA, out long more));
            Assert.AreEqual(2 * Ton, more);
            Assert.AreEqual(SpotWork.Blocked, unloading.UnloadMinute(TruckIdA, out more));
            Assert.AreEqual(Ton, more);
            Assert.AreEqual(2 * Ton, _inventory.GetAmount(_truckA, ResourceType.RawOre));
        }

        [Test]
        public void RefusesWithoutStorages_AndBadRates()
        {
            AddOre(_truckA, 4 * Ton, 0);
            Assert.AreEqual(SpotWork.Finished, NewUnloading().UnloadMinute(new GameId(EntityKind.Equipment, 99), out long moved), "unknown truck");
            Assert.AreEqual(0, moved);
            var noHopper = new TruckUnloading(_inventory, () => GameId.None, Bed, () => Next(EntityKind.Transaction), 2 * Ton);
            Assert.AreEqual(SpotWork.Finished, noHopper.UnloadMinute(TruckIdA, out moved), "no hopper: nothing to do");
            Assert.AreEqual(0, moved);
            Assert.AreEqual(4 * Ton, _inventory.GetAmount(_truckA, ResourceType.RawOre), "nothing moved");
            Assert.Throws<System.ArgumentOutOfRangeException>(() => NewUnloading(0));
        }

        [Test]
        public void RandomLoadingAndUnloading_NeverChangesTheTotals()
        {
            AddOre(_ore, 63 * Ton + 77, 1_234_567);
            long totalKg = _inventory.TotalAmount(ResourceType.RawOre);
            long totalGold = _inventory.TotalOreGold(ResourceType.RawOre);
            var random = new System.Random(79);
            TruckLoading loading = NewLoading(Ton);
            TruckUnloading[] unloadings = { NewUnloading(2 * Ton), NewUnloading(1_333), NewUnloading(5 * Ton) };
            for (int i = 0; i < 5_000; i++)
            {
                GameId truck = random.Next(2) == 0 ? TruckIdA : TruckIdB;
                switch (random.Next(5))
                {
                    case 0:
                    case 1:
                        loading.LoadMinute(truck, out _);
                        break;
                    case 2:
                    case 3:
                        unloadings[random.Next(unloadings.Length)].UnloadMinute(truck, out long moved);
                        Assert.GreaterOrEqual(moved, 0);
                        break;
                    default:
                        long back = _inventory.GetAmount(_hopper, ResourceType.RawOre);
                        if (back > 0) // stands in for the crusher taking ore out (STEP 083)
                        {
                            _inventory.TryTransfer(Next(EntityKind.Transaction), _hopper, _ore, ResourceType.RawOre, back, "test back");
                        }
                        break;
                }
                foreach (GameId id in new[] { _ore, _hopper, _truckA, _truckB })
                {
                    long amount = _inventory.GetAmount(id, ResourceType.RawOre);
                    Assert.GreaterOrEqual(amount, 0);
                    Assert.LessOrEqual(amount, _inventory.GetCapacity(id, ResourceType.RawOre));
                    Assert.GreaterOrEqual(_inventory.GetOreGold(id, ResourceType.RawOre), 0);
                }
                Assert.AreEqual(totalKg, _inventory.TotalAmount(ResourceType.RawOre), "step " + i);
                Assert.AreEqual(totalGold, _inventory.TotalOreGold(ResourceType.RawOre), "step " + i);
            }
        }

        [Test]
        public void RouteGate_UnloadsAtTheUnloadingSpot_AndReportsAFullHopper()
        {
            var unloadObject = new GameObject("Point3_UnloadingSpot");
            try
            {
                TransportSpot unload = unloadObject.AddComponent<TransportSpot>();
                unload.Configure(SpotKind.Unloading, "spot.unloading", "Unloading spot");
                AddOre(_truckA, 10 * Ton, 0);
                AddOre(_hopper, 14 * Ton, 0);
                var gate = new RouteSpotGate(new SpotReservations(), i => i == 2 ? unload : null, NewLoading(), NewUnloading());
                Assert.IsTrue(gate.IsUnloadingSpot(2));
                Assert.IsFalse(gate.IsLoadingSpot(2));
                Assert.AreEqual(SpotWork.Finished, gate.WorkMinute(TruckIdA, 2), "no reservation: nothing unloads");
                Assert.AreEqual(10 * Ton, _inventory.GetAmount(_truckA, ResourceType.RawOre));

                Assert.AreEqual(SpotAccess.Granted, gate.TryEnter(TruckIdA, 2, out _, out _));
                Assert.AreEqual(SpotWork.Working, gate.WorkMinute(TruckIdA, 2));
                Assert.AreEqual(SpotWork.Working, gate.WorkMinute(TruckIdA, 2));
                Assert.AreEqual(SpotWork.Blocked, gate.WorkMinute(TruckIdA, 2), "the hopper is full");
                Assert.AreEqual(4 * Ton, _inventory.GetAmount(_truckA, ResourceType.RawOre));
                gate.Leave(TruckIdA); // Stop: it drives off with what is left
                Assert.AreEqual(4 * Ton, _inventory.GetAmount(_truckA, ResourceType.RawOre), "the rest stays in the truck");
            }
            finally
            {
                Object.DestroyImmediate(unloadObject);
            }
        }

        [Test]
        public void UnloadingTexts()
        {
            Assert.AreEqual("Unloading 6.00 / 10.00 t", EquipmentInfoFormat.UnloadingStatus(6 * Ton, 10 * Ton));
            Assert.AreEqual("Waiting: Crusher hopper full", EquipmentInfoFormat.HopperFull);
        }
    }
}
