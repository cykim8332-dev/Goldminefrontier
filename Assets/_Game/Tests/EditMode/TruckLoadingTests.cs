using System.Collections.Generic;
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
    /// STEP 078: truck loading (developer decisions: a little every game minute, as much as there is, what is loaded stays in the truck).
    /// Ore moves only by central inventory transfers, keeps its gold share, and the totals never change.
    /// (트럭 적재: 1분마다 1 t, 부족하면 있는 만큼, 가득 차면 끝, 금 함유량·총량 보존, 무작위 반복, 적재 자리 연결, 글자)
    /// </summary>
    public class TruckLoadingTests
    {
        private const long Ton = 1_000;

        private EventBus _bus;
        private Inventory _inventory;
        private GameId _ore;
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
            _bus = new EventBus();
            _inventory = new Inventory(_bus, new[]
            {
                new StorageSetup("Ore").Holds(ResourceType.RawOre, 200 * Ton),
                new StorageSetup("Truck A").Holds(ResourceType.Fuel, 160_000, 160_000).Holds(ResourceType.RawOre, 10 * Ton),
                new StorageSetup("Truck B").Holds(ResourceType.Fuel, 160_000, 160_000).Holds(ResourceType.RawOre, 10 * Ton),
            }, () => Next(EntityKind.Storage));
            _ore = _inventory.StorageIds[0];
            _truckA = _inventory.StorageIds[1];
            _truckB = _inventory.StorageIds[2];
        }

        private GameId Next(EntityKind kind) => new GameId(kind, ++_next);

        private void AddOre(long kilograms, long goldMilligrams)
        {
            Assert.IsTrue(OreBatch.TryCreate(Next(EntityKind.OreBatch), kilograms, goldMilligrams, Vein, out OreBatch batch));
            Assert.AreEqual(InventoryResult.Success,
                _inventory.TryAddOre(Next(EntityKind.Transaction), _ore, ResourceType.RawOre, batch, "test ore"));
        }

        private TruckLoading NewLoading(long perMinute = Ton) =>
            new TruckLoading(_inventory, () => _ore, t => t == TruckIdA ? _truckA : t == TruckIdB ? _truckB : GameId.None,
                () => Next(EntityKind.Transaction), perMinute);

        [Test]
        public void LoadsOneTonAMinute_UntilFull()
        {
            AddOre(25 * Ton, 125_000); // 5 g/t
            TruckLoading loading = NewLoading();
            for (int minute = 1; minute <= 9; minute++)
            {
                Assert.IsFalse(loading.LoadMinute(TruckIdA, out long moved), "minute " + minute + " is not the last");
                Assert.AreEqual(Ton, moved);
                Assert.AreEqual(minute * Ton, _inventory.GetAmount(_truckA, ResourceType.RawOre));
            }
            Assert.IsTrue(loading.LoadMinute(TruckIdA, out long last), "the tenth tonne fills the truck");
            Assert.AreEqual(Ton, last);
            Assert.AreEqual(10 * Ton, _inventory.GetAmount(_truckA, ResourceType.RawOre));
            Assert.AreEqual(15 * Ton, _inventory.GetAmount(_ore, ResourceType.RawOre));
            Assert.AreEqual(50_000, _inventory.GetOreGold(_truckA, ResourceType.RawOre), "10 t of 5 g/t ore carries 50 g");
            Assert.AreEqual(75_000, _inventory.GetOreGold(_ore, ResourceType.RawOre));
            Assert.AreEqual(_inventory.GetOreGrade(_ore, ResourceType.RawOre), _inventory.GetOreGrade(_truckA, ResourceType.RawOre),
                "the grade stays the same");

            Assert.IsTrue(loading.LoadMinute(TruckIdA, out long more), "a full truck is finished at once");
            Assert.AreEqual(0, more);
        }

        [Test]
        public void LoadsWhatThereIs_WhenTheStorageRunsOut()
        {
            AddOre(2_500, 10_000);
            TruckLoading loading = NewLoading();
            Assert.IsFalse(loading.LoadMinute(TruckIdA, out long first));
            Assert.AreEqual(Ton, first);
            Assert.IsFalse(loading.LoadMinute(TruckIdA, out _));
            Assert.IsTrue(loading.LoadMinute(TruckIdA, out long rest), "the storage is empty: it drives off with 2.5 t");
            Assert.AreEqual(500, rest);
            Assert.AreEqual(2_500, _inventory.GetAmount(_truckA, ResourceType.RawOre));
            Assert.AreEqual(0, _inventory.GetAmount(_ore, ResourceType.RawOre));
            Assert.AreEqual(10_000, _inventory.GetOreGold(_truckA, ResourceType.RawOre), "all the gold went along");
            Assert.AreEqual(0, _inventory.GetOreGold(_ore, ResourceType.RawOre));

            Assert.IsTrue(NewLoading().LoadMinute(TruckIdB, out long none), "nothing to load: finished");
            Assert.AreEqual(0, none);
        }

        [Test]
        public void RefusesWithoutStorages_AndBadRates()
        {
            AddOre(5 * Ton, 0);
            var unknown = new GameId(EntityKind.Equipment, 99);
            Assert.IsTrue(NewLoading().LoadMinute(unknown, out long moved), "unknown truck: nothing to do");
            Assert.AreEqual(0, moved);
            var noSource = new TruckLoading(_inventory, () => GameId.None, t => _truckA, () => Next(EntityKind.Transaction), Ton);
            Assert.IsTrue(noSource.LoadMinute(TruckIdA, out moved));
            Assert.AreEqual(0, moved);
            Assert.AreEqual(5 * Ton, _inventory.GetAmount(_ore, ResourceType.RawOre), "nothing moved");
            Assert.Throws<System.ArgumentOutOfRangeException>(() => NewLoading(0));
        }

        [Test]
        public void RandomLoadingAndUnloading_NeverChangesTheTotals()
        {
            AddOre(37 * Ton + 321, 987_654);
            long totalKg = _inventory.TotalAmount(ResourceType.RawOre);
            long totalGold = _inventory.TotalOreGold(ResourceType.RawOre);
            var random = new System.Random(78);
            var loadings = new List<TruckLoading> { NewLoading(Ton), NewLoading(777), NewLoading(3_000) };
            for (int i = 0; i < 5_000; i++)
            {
                GameId truck = random.Next(2) == 0 ? TruckIdA : TruckIdB;
                GameId bed = truck == TruckIdA ? _truckA : _truckB;
                if (random.Next(4) == 0)
                {
                    // empty the truck back into the storage (stands in for unloading, STEP 079)
                    long back = _inventory.GetAmount(bed, ResourceType.RawOre);
                    if (back > 0)
                    {
                        Assert.AreEqual(InventoryResult.Success,
                            _inventory.TryTransfer(Next(EntityKind.Transaction), bed, _ore, ResourceType.RawOre, back, "test back"));
                    }
                }
                else
                {
                    loadings[random.Next(loadings.Count)].LoadMinute(truck, out long moved);
                    Assert.GreaterOrEqual(moved, 0);
                }
                foreach (GameId id in new[] { _ore, _truckA, _truckB })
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
        public void RouteGate_LoadsAtTheLoadingSpot()
        {
            var loadObject = new GameObject("Point2_LoadingSpot");
            var unloadObject = new GameObject("Point3_UnloadingSpot");
            try
            {
                TransportSpot load = loadObject.AddComponent<TransportSpot>(); // defaults: Loading spot
                TransportSpot unload = unloadObject.AddComponent<TransportSpot>();
                unload.Configure(SpotKind.Unloading, "spot.unloading", "Unloading spot");
                AddOre(30 * Ton, 0);
                var reservations = new SpotReservations();
                var gate = new RouteSpotGate(reservations, i => i == 1 ? load : i == 2 ? unload : null, NewLoading(), null);
                Assert.IsTrue(gate.IsLoadingSpot(1));
                Assert.IsFalse(gate.IsLoadingSpot(2));
                Assert.IsFalse(gate.IsLoadingSpot(0));

                Assert.AreEqual(SpotWork.Finished, gate.WorkMinute(TruckIdA, 1), "no reservation: nothing loads");
                Assert.AreEqual(0, _inventory.GetAmount(_truckA, ResourceType.RawOre));
                Assert.AreEqual(SpotAccess.Granted, gate.TryEnter(TruckIdA, 1, out _, out _));
                int minutes = 0;
                while (gate.WorkMinute(TruckIdA, 1) != SpotWork.Finished)
                {
                    minutes++;
                    Assert.Less(minutes, 100);
                }
                Assert.AreEqual(9, minutes, "ten minutes in all for 10 t");
                Assert.AreEqual(10 * Ton, _inventory.GetAmount(_truckA, ResourceType.RawOre));

                gate.Leave(TruckIdA);
                Assert.AreEqual(SpotAccess.Granted, gate.TryEnter(TruckIdA, 2, out _, out _));
                Assert.IsFalse(gate.IsUnloadingSpot(2), "no unloading given to this gate");
                Assert.AreEqual(SpotWork.Finished, gate.WorkMinute(TruckIdA, 2), "nothing to do at the unloading spot without unloading");
                Assert.AreEqual(10 * Ton, _inventory.GetAmount(_truckA, ResourceType.RawOre), "the load stays in the truck");
            }
            finally
            {
                Object.DestroyImmediate(loadObject);
                Object.DestroyImmediate(unloadObject);
            }
        }

        [Test]
        public void LoadingText()
        {
            Assert.AreEqual("Loading 4.00 / 10.00 t", EquipmentInfoFormat.LoadingStatus(4 * Ton, 10 * Ton));
            Assert.AreEqual("Loading 0.00 / 10.00 t", EquipmentInfoFormat.LoadingStatus(0, 10 * Ton));
        }
    }
}
