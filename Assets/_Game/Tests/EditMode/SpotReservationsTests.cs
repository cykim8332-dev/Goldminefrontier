using System.Collections.Generic;
using GoldMineFrontier.Core;
using GoldMineFrontier.Logistics;
using GoldMineFrontier.UI;
using GoldMineFrontier.Vehicles;
using GoldMineFrontier.Workers;
using NUnit.Framework;
using UnityEngine;

namespace GoldMineFrontier.Tests.EditMode
{
    /// <summary>
    /// STEP 077: work spot reservations (developer decisions: one loading and one unloading spot, later trucks line up nearby in order,
    /// the truck window shows the place in line). One spot never has two trucks; when it frees up only the first in line may take it;
    /// leaving frees everything.
    /// (작업 자리 예약: 한 자리 한 대, 줄 순서·새치기 금지, 풀기, 무작위 확인, 경로 연결, 상태 글자)
    /// </summary>
    public class SpotReservationsTests
    {
        private const string Load = "spot.loading";
        private const string Unload = "spot.unloading";

        private static GameId Truck(long n) => new GameId(EntityKind.Equipment, n);

        [Test]
        public void FreeSpot_IsReserved_OthersLineUpInOrder_NoCuttingIn()
        {
            var spots = new SpotReservations();
            Assert.AreEqual(ReservationResult.Reserved, spots.TryReserve(Load, Truck(1), out int p1));
            Assert.AreEqual(0, p1);
            Assert.AreEqual(Truck(1), spots.HolderOf(Load));
            Assert.AreEqual(ReservationResult.Reserved, spots.TryReserve(Load, Truck(1), out _), "asking again is fine");

            Assert.AreEqual(ReservationResult.Queued, spots.TryReserve(Load, Truck(2), out int p2));
            Assert.AreEqual(1, p2);
            Assert.AreEqual(ReservationResult.Queued, spots.TryReserve(Load, Truck(3), out int p3));
            Assert.AreEqual(2, p3);
            Assert.AreEqual(ReservationResult.Queued, spots.TryReserve(Load, Truck(2), out p2), "asking again keeps the place");
            Assert.AreEqual(1, p2);
            CollectionAssert.AreEqual(new[] { Truck(2), Truck(3) }, spots.LineOf(Load));

            Assert.IsTrue(spots.Release(Truck(1)));
            Assert.AreEqual(GameId.None, spots.HolderOf(Load));
            Assert.AreEqual(ReservationResult.Queued, spots.TryReserve(Load, Truck(3), out p3), "the second in line cannot cut in");
            Assert.AreEqual(2, p3);
            Assert.AreEqual(ReservationResult.Queued, spots.TryReserve(Load, Truck(4), out int p4), "nor can a newcomer");
            Assert.AreEqual(3, p4);
            Assert.AreEqual(ReservationResult.Reserved, spots.TryReserve(Load, Truck(2), out _), "the first in line takes it");
            Assert.AreEqual(1, spots.PlaceOf(Load, Truck(3)), "everyone moves up");
            Assert.AreEqual(2, spots.PlaceOf(Load, Truck(4)));
            Assert.AreEqual(0, spots.PlaceOf(Load, Truck(2)));
        }

        [Test]
        public void Release_FreesEverything_AndBadRequestsChangeNothing()
        {
            var spots = new SpotReservations();
            spots.TryReserve(Load, Truck(1), out _);
            spots.TryReserve(Unload, Truck(2), out _);
            spots.TryReserve(Unload, Truck(1), out _); // truck 1 holds the loading spot and waits for the unloading spot
            spots.TryReserve(Load, Truck(3), out _);
            CollectionAssert.AreEquivalent(new[] { Load }, spots.HeldBy(Truck(1)));
            Assert.AreEqual(1, spots.PlaceOf(Unload, Truck(1)));

            Assert.IsTrue(spots.Release(Truck(1)));
            Assert.AreEqual(GameId.None, spots.HolderOf(Load));
            Assert.AreEqual(0, spots.PlaceOf(Unload, Truck(1)), "out of every line");
            Assert.IsFalse(spots.Release(Truck(1)), "nothing left to free");
            Assert.AreEqual(ReservationResult.Reserved, spots.TryReserve(Load, Truck(3), out _));

            Assert.AreEqual(ReservationResult.Invalid, spots.TryReserve("", Truck(5), out _));
            Assert.AreEqual(ReservationResult.Invalid, spots.TryReserve(null, Truck(5), out _));
            Assert.AreEqual(ReservationResult.Invalid, spots.TryReserve(Load, GameId.None, out _));
            Assert.AreEqual(Truck(3), spots.HolderOf(Load));

            spots.Clear();
            Assert.AreEqual(GameId.None, spots.HolderOf(Load));
            Assert.AreEqual(GameId.None, spots.HolderOf(Unload));
            Assert.AreEqual(0, spots.LineOf(Load).Count);
        }

        [Test]
        public void ManyRandomTrucks_NeverShareASpot()
        {
            var spots = new SpotReservations();
            var random = new GameRandom(77);
            string[] keys = { Load, Unload };
            var believesHolding = new Dictionary<string, HashSet<GameId>> { { Load, new HashSet<GameId>() }, { Unload, new HashSet<GameId>() } };
            for (int step = 0; step < 5_000; step++)
            {
                GameId truck = Truck(random.Range(1, 6));
                if (random.Range(0, 3) == 0)
                {
                    spots.Release(truck);
                    believesHolding[Load].Remove(truck);
                    believesHolding[Unload].Remove(truck);
                    continue;
                }
                string key = keys[random.Range(0, 1)];
                GameId before = spots.HolderOf(key);
                IReadOnlyList<GameId> line = spots.LineOf(key);
                GameId first = line.Count > 0 ? line[0] : GameId.None;
                ReservationResult result = spots.TryReserve(key, truck, out int place);
                if (result == ReservationResult.Reserved)
                {
                    believesHolding[key].Add(truck);
                    Assert.IsTrue(before == truck || (!before.IsValid && (!first.IsValid || first == truck)), "only a free spot, and only the first in line");
                }
                else
                {
                    Assert.AreEqual(ReservationResult.Queued, result);
                    Assert.Greater(place, 0);
                }
                foreach (string k in keys)
                {
                    Assert.LessOrEqual(believesHolding[k].Count, 1, "never two trucks on " + k);
                    GameId holder = spots.HolderOf(k);
                    if (holder.IsValid)
                    {
                        Assert.AreEqual(0, spots.PlaceOf(k, holder), "the holder is not also in the line");
                    }
                }
            }
        }

        [Test]
        public void RouteGate_EntersSpots_AndSendsOthersToTheirPlaceInLine()
        {
            var spotObject = new GameObject("Point2_LoadingSpot");
            try
            {
                spotObject.transform.SetPositionAndRotation(new Vector3(6.5f, 0f, 1f), Quaternion.Euler(0f, 270f, 0f));
                TransportSpot spot = spotObject.AddComponent<TransportSpot>(); // defaults: Loading spot, 9 m apart
                var reservations = new SpotReservations();
                var gate = new RouteSpotGate(reservations, i => i == 1 ? spot : null, 20, null);
                Assert.AreEqual(20, gate.DwellMinutes);
                Assert.IsNull(gate.SpotName(0));
                Assert.AreEqual("Loading spot", gate.SpotName(1));
                Assert.AreEqual(SpotAccess.NoSpot, gate.TryEnter(Truck(1), 0, out _, out _), "a plain route point");
                Assert.AreEqual(SpotAccess.Granted, gate.TryEnter(Truck(1), 1, out _, out _));
                Assert.AreEqual(SpotAccess.Waiting, gate.TryEnter(Truck(2), 1, out Vector3 at1, out int place1));
                Assert.AreEqual(1, place1);
                Assert.AreEqual(15.5f, at1.x, 0.01f, "9 m behind the spot (it faces west, the line goes east)");
                Assert.AreEqual(1f, at1.z, 0.01f);
                gate.TryEnter(Truck(3), 1, out Vector3 at2, out int place2);
                Assert.AreEqual(2, place2);
                Assert.AreEqual(24.5f, at2.x, 0.01f);

                gate.Leave(Truck(1));
                Assert.AreEqual(SpotAccess.Granted, gate.TryEnter(Truck(2), 1, out _, out _));
                gate.Clear();
                Assert.AreEqual(GameId.None, reservations.HolderOf(spot.Key));
            }
            finally
            {
                Object.DestroyImmediate(spotObject);
            }
        }

        [Test]
        public void TruckWindowTexts()
        {
            Assert.AreEqual("Waiting for Loading spot (1st)", EquipmentInfoFormat.SpotStatus("Loading spot", 1, false));
            Assert.AreEqual("Waiting for Unloading spot (2nd)", EquipmentInfoFormat.SpotStatus("Unloading spot", 2, false));
            Assert.AreEqual("At Loading spot", EquipmentInfoFormat.SpotStatus("Loading spot", 0, true));
            Assert.AreEqual("3rd", EquipmentInfoFormat.Ordinal(3));
            Assert.AreEqual("4th", EquipmentInfoFormat.Ordinal(4));
            Assert.AreEqual("11th", EquipmentInfoFormat.Ordinal(11));
            Assert.AreEqual("12th", EquipmentInfoFormat.Ordinal(12));
            Assert.AreEqual("21st", EquipmentInfoFormat.Ordinal(21));
            Assert.AreEqual("22nd", EquipmentInfoFormat.Ordinal(22));
        }
    }
}
