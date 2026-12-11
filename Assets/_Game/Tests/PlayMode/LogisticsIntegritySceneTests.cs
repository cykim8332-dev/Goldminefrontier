using System.Collections;
using System.Collections.Generic;
using GoldMineFrontier.Core;
using GoldMineFrontier.Economy;
using GoldMineFrontier.Logistics;
using GoldMineFrontier.Processing;
using GoldMineFrontier.Mining;
using GoldMineFrontier.UI;
using GoldMineFrontier.Vehicles;
using GoldMineFrontier.Workers;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GoldMineFrontier.Tests.PlayMode
{
    /// <summary>
    /// STEP 082 logistics integration and integrity (done criterion: the resource conservation tests of automatic hauling pass).
    /// Every scenario runs in the real scene with trucks on auto haul while a ledger checks every frame that the raw ore (kg) and its
    /// gold (mg) over the whole mine never change, and that every pile (ore storage, truck loads, crusher hopper) keeps the average
    /// grade (gold per kg) within the rounding of the minute-by-minute moves. Scenarios: one truck and one request, three trucks
    /// filling the hopper, a request cancelled while loading, a hopper that fills up while unloading, a breakdown with a load, and
    /// ore of two grades mixed in the storage. Nobody mines during the tests (only the ore put in moves).
    /// (물류 통합·무결성: 매 프레임 광석 kg·금 mg 총량과 장소별 품위 확인 — 1대·3대·적재 중 취소·하역 중 포화·운송 중 고장·품위 혼합)
    /// </summary>
    public class LogisticsIntegritySceneTests
    {
        private EquipmentSpawner _spawner;
        private EquipmentFleet _fleet;
        private Ledger _ledger;

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            yield return SceneManager.LoadSceneAsync("TestMine", LoadSceneMode.Single);
            yield return null;
            ResetGame();
            _spawner = Object.FindAnyObjectByType<EquipmentSpawner>();
            _fleet = VehicleSystem.Current.Fleet;
            _ledger = new Ledger(_fleet);
            Assert.IsTrue(EconomySystem.Current.TryEarn(20_000, "test money for trucks and drivers", out _) == MoneyResult.Success);
            GameTimeSystem.Current.SetSpeed(3f);
            GameTimeSystem.Current.Resume();
            yield return null;
        }

        [TearDown]
        public void TearDown()
        {
            if (GameTimeSystem.Current != null)
            {
                GameTimeSystem.Current.SetSpeed(1f);
                GameTimeSystem.Current.Resume();
            }
            Object.FindAnyObjectByType<SelectionController>()?.SetSelection(null);
            ResetGame();
        }

        private static void ResetGame()
        {
            InventorySystem.Current?.Inventory?.ResetToNewGame();
            ProcessingSystem.Current?.Crusher?.SetOn(false); // STEP 083: these tests check the hopper without the crusher taking ore
            LogisticsSystem.Current?.Requests?.ResetToNewGame();
            LogisticsSystem.Current?.Hauls?.ResetToNewGame();
            MiningSystem.Current?.Veins.ResetToNewGame();
            WorkerSystem.Current?.Jobs?.ResetToVeins();
            WorkerSystem.Current?.Roster.ResetToNewGame();
            WorkerSystem.Current?.Market.ResetToNewGame();
            WorkerSystem.Current?.Activities?.ResetToRoster();
            VehicleSystem.Current?.Fleet?.ResetToNewGame();
            WorkerSystem.Current?.EquipmentJobs?.ResetToVeins();
            WorkerSystem.Current?.TruckDrives?.Reset();
            WorkerSystem.Current?.TruckHauling?.Reset();
            WorkerSystem.Current?.Traffic?.Reset();
            EconomySystem.Current?.Wallet?.ResetToNewGame();
        }

        // ---------- helpers ----------

        private static Inventory Stock => InventorySystem.Current.Inventory;
        private static GameId Source => LogisticsSystem.Current.SourceStorageId;
        private static GameId Hopper => LogisticsSystem.Current.HopperStorageId;

        private static void AddOre(GameId storage, long kilograms, long milligramsPerKilogram)
        {
            InventorySystem inventory = InventorySystem.Current;
            Assert.IsTrue(OreBatch.TryCreate(inventory.NewBatchId(), kilograms, kilograms * milligramsPerKilogram, GameId.None, out OreBatch batch));
            Assert.AreEqual(InventoryResult.Success,
                inventory.Inventory.TryAddOre(inventory.NewTransactionId(), storage, ResourceType.RawOre, batch, "test ore"));
        }

        private static long Kg(GameId storage) => Stock.GetAmount(storage, ResourceType.RawOre);

        private static long Gold(GameId storage) => Stock.GetOreGold(storage, ResourceType.RawOre);

        private static GameId ManualRequest()
        {
            LogisticsSystem logistics = LogisticsSystem.Current;
            Assert.AreEqual(TransportResult.Success, logistics.Requests.TryCreate(logistics.SourceStorageId, logistics.HopperStorageId,
                ResourceType.RawOre, 10_000, TransportPriority.Normal, GameTimeSystem.Current.Clock.TotalMinutes, out GameId id));
            return id;
        }

        private EquipmentState Machine(GameId id)
        {
            Assert.IsTrue(_fleet.TryGet(id, out EquipmentState e));
            return e;
        }

        // Runs frames (checking the ledger every frame) until done or the real-time limit.
        private IEnumerator RunUntil(System.Func<bool> done, float seconds)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (!done() && Time.realtimeSinceStartup < end)
            {
                _ledger.Check();
                yield return null;
            }
            _ledger.Check();
        }

        // Trucks with drivers that can drive them (the candidate with the best technique each time).
        private IEnumerator Trucks(int count, System.Action<GameId[], GameId[]> done)
        {
            WorkerSystem workers = WorkerSystem.Current;
            var trucks = new GameId[count];
            var ops = new GameId[count];
            for (int i = 0; i < count; i++)
            {
                Assert.AreEqual(BuyResult.Success, VehicleSystem.Current.Purchase.TryBuy("equipment.dump_truck_basic", out trucks[i]));
                WorkerCandidate best = null;
                foreach (WorkerCandidate c in workers.Market.Candidates)
                {
                    if (best == null || c.Stats.Technique > best.Stats.Technique)
                    {
                        best = c;
                    }
                }
                Assert.IsNotNull(best, "a candidate to hire");
                Assert.AreEqual(HireResult.Success, workers.Hiring.TryHire(best.Id, out ops[i]));
            }
            yield return null;
            yield return null;
            for (int i = 0; i < count; i++)
            {
                Assert.AreEqual(OperatorResult.Success, workers.Operators.TryAssign(trucks[i], ops[i]), "the driver can drive a dump truck");
            }
            _ledger.Watch(trucks);
            done(trucks, ops);
        }

        private bool AllWaitingAtHome(GameId[] trucks)
        {
            foreach (GameId t in trucks)
            {
                if (Machine(t).WorkState != EquipmentWorkState.Parked || WorkerSystem.Current.TruckHauling.StateOf(t) != HaulState.WaitingForWork)
                {
                    return false;
                }
            }
            return true;
        }

        // ---------- scenarios ----------

        [UnityTest]
        public IEnumerator OneTruck_OneRequest_EveryKilogramAndMilligramIsAccountedFor()
        {
            LogisticsSystem.Current.Requests.SetAutoEnabled(false);
            AddOre(Source, 30_000, 5);
            GameId[] trucks = null, ops = null;
            yield return Trucks(1, (t, o) => { trucks = t; ops = o; });
            _ledger.Start();
            ManualRequest();
            Assert.IsTrue(WorkerSystem.Current.TruckHauling.TrySetAuto(trucks[0], true));

            yield return RunUntil(() => Kg(Hopper) >= 10_000 && LogisticsSystem.Current.Requests.Count == 0 && AllWaitingAtHome(trucks), 90f);
            Assert.AreEqual(10_000, Kg(Hopper), "one load delivered");
            Assert.AreEqual(20_000, Kg(Source), "taken from the ore storage");
            Assert.AreEqual(0, _fleet.LoadKilograms(trucks[0]), "the truck is empty again");
            Assert.AreEqual(150_000, Gold(Source) + Gold(Hopper), "all the gold is in the storage and the hopper");
            Assert.AreEqual(50_000, Gold(Hopper), 20, "the hopper got its 5 g/t share");
            Assert.Greater(_ledger.Frames, 0);
        }

        [UnityTest]
        public IEnumerator ThreeTrucks_FillTheHopper_TotalsAndGradeHold()
        {
            AddOre(Source, 40_000, 5);
            GameId[] trucks = null, ops = null;
            yield return Trucks(3, (t, o) => { trucks = t; ops = o; });
            _ledger.Start();
            foreach (GameId t in trucks)
            {
                Assert.IsTrue(WorkerSystem.Current.TruckHauling.TrySetAuto(t, true));
            }
            int mostLoadedAtOnce = 0;
            yield return RunUntil(() =>
            {
                int loaded = 0;
                foreach (GameId t in trucks)
                {
                    loaded += _fleet.LoadKilograms(t) > 0 ? 1 : 0;
                }
                mostLoadedAtOnce = Mathf.Max(mostLoadedAtOnce, loaded);
                return Kg(Hopper) >= 20_000 && LogisticsSystem.Current.Requests.Count == 0 && AllWaitingAtHome(trucks);
            }, 180f);
            Assert.AreEqual(20_000, Kg(Hopper), "the 20 t hopper is full");
            Assert.AreEqual(20_000, Kg(Source), "exactly what was delivered left the ore storage");
            foreach (GameId t in trucks)
            {
                Assert.AreEqual(0, _fleet.LoadKilograms(t), "no ore left in a truck");
            }
            Assert.GreaterOrEqual(mostLoadedAtOnce, 2, "trucks carried ore at the same time");
            Assert.AreEqual(200_000, Gold(Source) + Gold(Hopper));
        }

        [UnityTest]
        public IEnumerator CancelWhileLoading_TheLoadedOreIsStillDelivered_NothingIsLost()
        {
            LogisticsSystem logistics = LogisticsSystem.Current;
            logistics.Requests.SetAutoEnabled(false);
            AddOre(Source, 30_000, 5);
            GameId[] trucks = null, ops = null;
            yield return Trucks(1, (t, o) => { trucks = t; ops = o; });
            GameId truck = trucks[0];
            _ledger.Start();
            GameId request = ManualRequest();
            Assert.IsTrue(WorkerSystem.Current.TruckHauling.TrySetAuto(truck, true));
            TruckDrives drives = WorkerSystem.Current.TruckDrives;
            yield return RunUntil(() => drives.IsLoadingAtSpot(truck) && _fleet.LoadKilograms(truck) >= 3_000, 60f);
            long loadedBeforeCancel = _fleet.LoadKilograms(truck);
            Assert.GreaterOrEqual(loadedBeforeCancel, 3_000, "cancelled in the middle of loading");
            Assert.Less(loadedBeforeCancel, 10_000);

            Assert.AreEqual(TransportResult.Success, logistics.Requests.TryCancel(request));
            yield return RunUntil(() => _fleet.LoadKilograms(truck) == 0 && AllWaitingAtHome(trucks), 90f);
            long delivered = Kg(Hopper);
            Assert.GreaterOrEqual(delivered, loadedBeforeCancel, "what was loaded reached the crusher (developer decision STEP 080)");
            Assert.AreEqual(30_000 - delivered, Kg(Source), "the rest is still in the ore storage");
            Assert.AreEqual(0, logistics.Requests.Count, "the cancelled request did not come back");
            Assert.IsFalse(logistics.Requests.TryGet(request, out _));
            Assert.AreEqual(150_000, Gold(Source) + Gold(Hopper));
        }

        [UnityTest]
        public IEnumerator HopperFillsUpWhileUnloading_WhatFitsGoesIn_TheRestStaysInTheTruck()
        {
            LogisticsSystem logistics = LogisticsSystem.Current;
            logistics.Requests.SetAutoEnabled(false);
            AddOre(Source, 30_000, 5);
            GameId[] trucks = null, ops = null;
            yield return Trucks(1, (t, o) => { trucks = t; ops = o; });
            GameId truck = trucks[0];
            GameId request = ManualRequest();
            Assert.IsTrue(WorkerSystem.Current.TruckHauling.TrySetAuto(truck, true));
            _ledger.Start();
            yield return RunUntil(() => WorkerSystem.Current.TruckHauling.StateOf(truck) == HaulState.ToUnloading, 60f);
            Assert.AreEqual(10_000, _fleet.LoadKilograms(truck), "loaded, on the way to the crusher");

            AddOre(Hopper, 15_000, 5); // other ore fills the hopper meanwhile: only 5 t of room left
            _ledger.Start();
            TruckDrives drives = WorkerSystem.Current.TruckDrives;
            yield return RunUntil(() => drives.IsBlockedAtSpot(truck), 60f);
            Assert.IsTrue(drives.IsBlockedAtSpot(truck), "waits at the spot: Crusher hopper full");
            Assert.AreEqual(20_000, Kg(Hopper), "unloaded what fitted");
            Assert.AreEqual(5_000, _fleet.LoadKilograms(truck), "the rest stays in the truck");
            Assert.IsTrue(logistics.Requests.TryGet(request, out TransportRequest r) && r.State == TransportRequestState.InProgress,
                "not delivered yet");
            yield return RunUntil(() => false, 2f); // keeps waiting, nothing moves, nothing is lost
            Assert.AreEqual(5_000, _fleet.LoadKilograms(truck));
            Assert.AreEqual(20_000, Kg(Hopper));
            Assert.AreEqual(20_000, Kg(Source));
        }

        [UnityTest]
        public IEnumerator BreakdownWithALoad_TheOreStaysAboard_TheRepairedTruckDeliversIt()
        {
            LogisticsSystem logistics = LogisticsSystem.Current;
            logistics.Requests.SetAutoEnabled(false);
            AddOre(Source, 30_000, 5);
            GameId[] trucks = null, ops = null;
            yield return Trucks(1, (t, o) => { trucks = t; ops = o; });
            GameId truck = trucks[0];
            WorkerSystem workers = WorkerSystem.Current;
            _ledger.Start();
            GameId request = ManualRequest();
            Assert.IsTrue(workers.TruckHauling.TrySetAuto(truck, true));
            yield return RunUntil(() => workers.TruckHauling.StateOf(truck) == HaulState.ToUnloading, 60f);
            Assert.AreEqual(10_000, _fleet.LoadKilograms(truck));
            long goldAboard = Gold(Machine(truck).TankStorageId);

            Assert.AreEqual(EquipmentResult.Success, _fleet.TryChangeState(truck, EquipmentWorkState.Broken));
            yield return RunUntil(() => false, 2f);
            Assert.AreEqual(10_000, _fleet.LoadKilograms(truck), "the ore stays in the broken truck");
            Assert.AreEqual(goldAboard, Gold(Machine(truck).TankStorageId), "with its gold");
            Assert.IsTrue(logistics.Requests.TryGet(request, out TransportRequest r) && r.State == TransportRequestState.Waiting,
                "the request waits in the list again");

            Assert.AreEqual(EquipmentResult.Success, _fleet.TryChangeState(truck, EquipmentWorkState.Parked)); // repaired
            if (!workers.Operators.OperatorOf(truck).IsValid)
            {
                Assert.AreEqual(OperatorResult.Success, workers.Operators.TryAssign(truck, ops[0]));
            }
            yield return RunUntil(() => Kg(Hopper) >= 20_000 && logistics.Requests.Count == 0 && AllWaitingAtHome(trucks), 150f);
            Assert.AreEqual(20_000, Kg(Hopper), "the ore aboard and then the waiting request were delivered");
            Assert.AreEqual(10_000, Kg(Source));
            Assert.AreEqual(150_000, Gold(Source) + Gold(Hopper));
        }

        [UnityTest]
        public IEnumerator OreOfTwoGrades_MixesInTheStorage_TheGoldArrivesAtTheMixedGrade()
        {
            AddOre(Source, 15_000, 3);
            AddOre(Source, 15_000, 9); // the pile is 30 t at 6 g/t: 180,000 mg
            Assert.AreEqual(180_000, Gold(Source));
            GameId[] trucks = null, ops = null;
            yield return Trucks(2, (t, o) => { trucks = t; ops = o; });
            _ledger.Start();
            foreach (GameId t in trucks)
            {
                Assert.IsTrue(WorkerSystem.Current.TruckHauling.TrySetAuto(t, true));
            }
            yield return RunUntil(() => Kg(Hopper) >= 20_000 && LogisticsSystem.Current.Requests.Count == 0 && AllWaitingAtHome(trucks), 180f);
            Assert.AreEqual(20_000, Kg(Hopper));
            Assert.AreEqual(180_000, Gold(Source) + Gold(Hopper), "no gold made or lost");
            Assert.AreEqual(120_000, Gold(Hopper), 40, "20 t at the mixed 6 g/t");
            Assert.AreEqual(60_000, Gold(Source), 40, "10 t left at 6 g/t");
        }

        // ---------- the ledger ----------

        /// <summary>
        /// The mine's raw ore and gold at the start, and the places to look at (ore storage, crusher hopper, watched trucks). Check: the
        /// totals are unchanged, nothing is negative, an empty pile holds no gold, and every pile is at the average grade within its
        /// rounding (each one-minute move rounds the gold share down by under 1 mg; 2 mg per tonne plus 5 mg is allowed).
        /// </summary>
        private sealed class Ledger
        {
            private readonly EquipmentFleet _fleet;
            private readonly List<GameId> _trucks = new List<GameId>();
            private long _kg;
            private long _gold;

            public Ledger(EquipmentFleet fleet)
            {
                _fleet = fleet;
            }

            public int Frames { get; private set; }

            public void Watch(IEnumerable<GameId> trucks) => _trucks.AddRange(trucks);

            public void Start()
            {
                _kg = Stock.TotalAmount(ResourceType.RawOre);
                _gold = Stock.TotalOreGold(ResourceType.RawOre);
                Assert.Greater(_kg, 0, "ore to watch");
                Check();
            }

            public void Check()
            {
                if (_kg == 0)
                {
                    return; // not started
                }
                Frames++;
                Assert.AreEqual(_kg, Stock.TotalAmount(ResourceType.RawOre), "raw ore is only moved, never made or lost (frame " + Frames + ")");
                Assert.AreEqual(_gold, Stock.TotalOreGold(ResourceType.RawOre), "its gold moves with it (frame " + Frames + ")");
                long placesKg = 0;
                long placesGold = 0;
                foreach (GameId place in Places())
                {
                    long kg = Kg(place);
                    long gold = Gold(place);
                    Assert.GreaterOrEqual(kg, 0);
                    Assert.GreaterOrEqual(gold, 0);
                    if (kg == 0)
                    {
                        Assert.AreEqual(0, gold, "an empty pile holds no gold");
                    }
                    decimal expected = (decimal)_gold * kg / _kg;
                    decimal allowed = 2m * kg / 1000m + 5m;
                    Assert.LessOrEqual(System.Math.Abs(gold - expected), allowed,
                        "every pile keeps the average grade (" + Stock.GetName(place) + ": " + kg + " kg, " + gold + " mg, frame " + Frames + ")");
                    placesKg += kg;
                    placesGold += gold;
                }
                Assert.AreEqual(_kg, placesKg, "all the ore is in the storage, the trucks or the hopper");
                Assert.AreEqual(_gold, placesGold);
            }

            private IEnumerable<GameId> Places()
            {
                yield return Source;
                yield return Hopper;
                foreach (GameId t in _trucks)
                {
                    if (_fleet.TryGet(t, out EquipmentState e))
                    {
                        yield return e.TankStorageId;
                    }
                }
            }
        }
    }
}
