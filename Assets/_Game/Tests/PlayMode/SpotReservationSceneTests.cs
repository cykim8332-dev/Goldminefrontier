using System.Collections;
using GoldMineFrontier.AI;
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
    /// STEP 077 in the real scene (done criterion: several trucks never take the same work spot at once) — the test route passes the
    /// loading spot at the ore storage and the unloading spot at the crusher; two trucks on a test drive at the same time take turns: one
    /// stands at the spot while the other waits in line behind it ("Waiting for Loading spot (1st)"), both finish and park; Stop frees the
    /// spot and the place in line.
    /// (작업 자리 예약 장면 통합: 트럭 2대 동시 시험 주행 — 한 대는 자리, 한 대는 줄, 둘 다 완주·주차, Stop은 자리·줄을 풂)
    /// </summary>
    public class SpotReservationSceneTests
    {
        private const string Load = "spot.loading";
        private const string Unload = "spot.unloading";

        private EquipmentSpawner _spawner;
        private SelectionController _selection;
        private EquipmentInfoPanel _panel;
        private TruckRoute _route;
        private EquipmentFleet _fleet;
        private SpotReservations _spots;

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            yield return SceneManager.LoadSceneAsync("TestMine", LoadSceneMode.Single);
            yield return null;
            ResetGame();
            _spawner = Object.FindAnyObjectByType<EquipmentSpawner>();
            _selection = Object.FindAnyObjectByType<SelectionController>();
            _panel = Object.FindAnyObjectByType<EquipmentInfoPanel>();
            _route = Object.FindAnyObjectByType<TruckRoute>();
            _fleet = VehicleSystem.Current.Fleet;
            _spots = LogisticsSystem.Current.Reservations;
            Assert.IsNotNull(_spots);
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
            InventorySystem.Current?.Inventory?.ResetToNewGame(); // STEP 078: ore put in for loading goes away
            ProcessingSystem.Current?.Crusher?.SetOn(false); // STEP 083: these tests check the hopper without the crusher taking ore
            MiningSystem.Current?.Veins.ResetToNewGame();
            WorkerSystem.Current?.Jobs?.ResetToVeins();
            WorkerSystem.Current?.Roster.ResetToNewGame();
            WorkerSystem.Current?.Market.ResetToNewGame(); // two hires use up candidates other tests need
            WorkerSystem.Current?.Activities?.ResetToRoster();
            VehicleSystem.Current?.Fleet?.ResetToNewGame();
            WorkerSystem.Current?.EquipmentJobs?.ResetToVeins();
            WorkerSystem.Current?.TruckDrives?.Reset();
            EconomySystem.Current?.Wallet?.ResetToNewGame();
        }

        // STEP 078: puts ore of 5 g/t into the ore storage trucks load from (STEP 079: or into another storage).
        private static void FillOreStorage(long kilograms) => FillOre(LogisticsSystem.Current.SourceStorageId, kilograms);

        private static void FillOre(GameId source, long kilograms)
        {
            InventorySystem inventory = InventorySystem.Current;
            Assert.IsTrue(source.IsValid, "an ore storage to load from");
            Assert.IsTrue(OreBatch.TryCreate(inventory.NewBatchId(), kilograms, kilograms * 5, GameId.None, out OreBatch batch));
            Assert.AreEqual(InventoryResult.Success,
                inventory.Inventory.TryAddOre(inventory.NewTransactionId(), source, ResourceType.RawOre, batch, "test ore"));
        }

        private static float Flat(Vector3 a, Vector3 b) => Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));

        private EquipmentState Machine(GameId id)
        {
            Assert.IsTrue(_fleet.TryGet(id, out EquipmentState e));
            return e;
        }

        // Two trucks, each with an operator assigned.
        private IEnumerator TwoTrucks(System.Action<GameId, GameId> done)
        {
            WorkerSystem workers = WorkerSystem.Current;
            Assert.AreEqual(BuyResult.Success, VehicleSystem.Current.Purchase.TryBuy("equipment.dump_truck_basic", out GameId a));
            Assert.AreEqual(BuyResult.Success, VehicleSystem.Current.Purchase.TryBuy("equipment.dump_truck_basic", out GameId b));
            Assert.AreEqual(HireResult.Success, workers.Hiring.TryHire(workers.Market.Candidates[0].Id, out GameId opA));
            Assert.AreEqual(HireResult.Success, workers.Hiring.TryHire(workers.Market.Candidates[0].Id, out GameId opB));
            yield return null;
            yield return null;
            Assert.AreEqual(OperatorResult.Success, workers.Operators.TryAssign(a, opA));
            Assert.AreEqual(OperatorResult.Success, workers.Operators.TryAssign(b, opB));
            done(a, b);
        }

        [UnityTest]
        public IEnumerator TwoTrucks_TakeTurnsAtTheSpots_NeverTogether_AndBothFinish()
        {
            GameId a = default, b = default;
            yield return TwoTrucks((x, y) => { a = x; b = y; });
            Assert.IsTrue(_spawner.TryGetView(a, out EquipmentView viewA));
            Assert.IsTrue(_spawner.TryGetView(b, out EquipmentView viewB));
            Transform loadPoint = _route.PointTransformAt(1);
            Transform unloadPoint = _route.PointTransformAt(2);
            TransportSpot loading = loadPoint.GetComponent<TransportSpot>();
            Assert.IsNotNull(loading, "the second route point is the loading spot");
            Assert.AreEqual(Load, loading.Key);
            Assert.AreEqual(Unload, unloadPoint.GetComponent<TransportSpot>().Key);
            Assert.IsNotNull(loading.Mark, "a mark on the ground");
            Assert.IsNull(loading.Mark.GetComponent<Collider>(), "the mark is not tappable");

            FillOreStorage(30_000);
            Inventory stock = InventorySystem.Current.Inventory;
            GameId source = LogisticsSystem.Current.SourceStorageId;
            long sourceBefore = stock.GetAmount(source, ResourceType.RawOre);
            long totalKg = stock.TotalAmount(ResourceType.RawOre);
            long totalGold = stock.TotalOreGold(ResourceType.RawOre);
            bool sawLoadingText = false;
            bool sawUnloadingText = false;

            WorkerSystem workers = WorkerSystem.Current;
            Assert.AreEqual(TestDriveResult.Success, workers.TruckDrives.TryStart(a));
            Assert.AreEqual(TestDriveResult.Success, workers.TruckDrives.TryStart(b));

            bool sawWaiting = false;
            bool sawWindowText = false;
            float deadline = Time.realtimeSinceStartup + 150f;
            while ((workers.TruckDrives.IsDriving(a) || workers.TruckDrives.IsDriving(b)) && Time.realtimeSinceStartup < deadline)
            {
                // Done criterion: never both standing on the same spot.
                foreach (Transform spot in new[] { loadPoint, unloadPoint })
                {
                    bool aOn = Flat(viewA.transform.position, spot.position) < 2.5f;
                    bool bOn = Flat(viewB.transform.position, spot.position) < 2.5f;
                    Assert.IsFalse(aOn && bOn, "two trucks on " + spot.name);
                }
                foreach (string key in new[] { Load, Unload })
                {
                    GameId holder = _spots.HolderOf(key);
                    GameId other = holder == a ? b : a;
                    if (holder.IsValid && _spots.PlaceOf(key, other) == 1)
                    {
                        sawWaiting = true;
                        Assert.AreEqual(0, _spots.PlaceOf(key, holder));
                        if (!sawWindowText && key == Load && workers.Operators.IsDriven(other))
                        {
                            _spawner.TryGetView(other, out EquipmentView waitingView);
                            _selection.SetSelection(waitingView.Selectable);
                            _panel.Refresh();
                            if (_panel.StatusText.text == "Waiting for Loading spot (1st)")
                            {
                                sawWindowText = true;
                            }
                        }
                    }
                }
                if (!sawLoadingText && workers.TruckDrives.IsLoadingAtSpot(a) && _fleet.LoadKilograms(a) > 0)
                {
                    _selection.SetSelection(viewA.Selectable);
                    _panel.Refresh();
                    sawLoadingText = _panel.StatusText.text.StartsWith("Loading ") && _panel.StatusText.text.EndsWith(" / 10.00 t");
                }
                if (!sawUnloadingText && workers.TruckDrives.IsUnloadingAtSpot(b) && _fleet.LoadKilograms(b) < 10_000 && _fleet.LoadKilograms(b) > 0)
                {
                    _selection.SetSelection(viewB.Selectable);
                    _panel.Refresh();
                    sawUnloadingText = _panel.StatusText.text.StartsWith("Unloading ") && _panel.StatusText.text.EndsWith(" / 10.00 t");
                }
                Assert.AreEqual(totalKg, stock.TotalAmount(ResourceType.RawOre), "ore is never made or lost while loading");
                Assert.AreEqual(totalGold, stock.TotalOreGold(ResourceType.RawOre), "gold is never made or lost while loading");
                yield return null;
            }
            Assert.IsFalse(workers.TruckDrives.IsDriving(a), "truck A finished");
            Assert.IsFalse(workers.TruckDrives.IsDriving(b), "truck B finished");
            Assert.IsNull(workers.TruckDrives.LastProblem(a));
            Assert.IsNull(workers.TruckDrives.LastProblem(b));
            Assert.IsTrue(sawWaiting, "one truck waited in line while the other used the spot");
            Assert.IsTrue(sawWindowText, "the truck window showed the place in line");
            Assert.IsTrue(sawLoadingText, "the truck window showed the load going in");
            Assert.AreEqual(0, _fleet.LoadKilograms(a), "STEP 079: truck A unloaded everything at the crusher");
            Assert.AreEqual(0, _fleet.LoadKilograms(b), "truck B unloaded everything");
            Assert.AreEqual(20_000, stock.GetAmount(LogisticsSystem.Current.HopperStorageId, ResourceType.RawOre), "the hopper got both loads");
            Assert.IsTrue(sawUnloadingText, "the truck window showed the load going out");
            Assert.AreEqual(sourceBefore - 20_000, stock.GetAmount(source, ResourceType.RawOre), "the ore storage gave 20 t");
            Assert.AreEqual(totalKg, stock.TotalAmount(ResourceType.RawOre));
            Assert.AreEqual(totalGold, stock.TotalOreGold(ResourceType.RawOre));
            Assert.AreEqual(GameId.None, _spots.HolderOf(Load), "spots are free after the drives");
            Assert.AreEqual(GameId.None, _spots.HolderOf(Unload));

            float parkDeadline = Time.realtimeSinceStartup + 40f;
            while ((Machine(a).WorkState != EquipmentWorkState.Parked || Machine(b).WorkState != EquipmentWorkState.Parked) && Time.realtimeSinceStartup < parkDeadline)
            {
                yield return null;
            }
            Assert.AreEqual(9f, Machine(a).Z, 0.01f, "A parked");
            Assert.AreEqual(9f, Machine(b).Z, 0.01f, "B parked");
        }

        [UnityTest]
        public IEnumerator Stop_FreesTheSpotAndThePlaceInLine()
        {
            GameId a = default, b = default;
            yield return TwoTrucks((x, y) => { a = x; b = y; });
            WorkerSystem workers = WorkerSystem.Current;
            workers.TruckDrives.TryStart(a);
            workers.TruckDrives.TryStart(b);
            float deadline = Time.realtimeSinceStartup + 60f;
            while (!(_spots.HolderOf(Load).IsValid && _spots.LineOf(Load).Count == 1) && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }
            GameId holder = _spots.HolderOf(Load);
            Assert.IsTrue(holder.IsValid, "one truck holds the loading spot");
            GameId waiting = holder == a ? b : a;
            Assert.AreEqual(1, _spots.PlaceOf(Load, waiting), "the other waits first in line");

            Assert.AreEqual(TestDriveResult.Success, workers.TruckDrives.TryStop(waiting));
            Assert.AreEqual(0, _spots.LineOf(Load).Count, "Stop takes it out of the line");
            Assert.AreEqual(TestDriveResult.Success, workers.TruckDrives.TryStop(holder));
            Assert.AreEqual(GameId.None, _spots.HolderOf(Load), "Stop frees the spot");

            float parkDeadline = Time.realtimeSinceStartup + 40f;
            while ((Machine(a).WorkState != EquipmentWorkState.Parked || Machine(b).WorkState != EquipmentWorkState.Parked) && Time.realtimeSinceStartup < parkDeadline)
            {
                yield return null;
            }
            Assert.AreEqual(EquipmentWorkState.Parked, Machine(a).WorkState, "both drive home");
            Assert.AreEqual(EquipmentWorkState.Parked, Machine(b).WorkState);
        }

        [UnityTest]
        public IEnumerator StopWhileLoading_KeepsWhatIsLoaded_AndNothingIsLost()
        {
            GameId a = default, b = default;
            yield return TwoTrucks((x, y) => { a = x; b = y; });
            FillOreStorage(30_000);
            Inventory stock = InventorySystem.Current.Inventory;
            long totalKg = stock.TotalAmount(ResourceType.RawOre);
            long totalGold = stock.TotalOreGold(ResourceType.RawOre);
            WorkerSystem workers = WorkerSystem.Current;
            Assert.AreEqual(TestDriveResult.Success, workers.TruckDrives.TryStart(a));
            float deadline = Time.realtimeSinceStartup + 90f;
            while (!(workers.TruckDrives.IsLoadingAtSpot(a) && _fleet.LoadKilograms(a) >= 3_000) && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }
            Assert.IsTrue(workers.TruckDrives.IsLoadingAtSpot(a), "the truck is being loaded");
            Assert.AreEqual(TestDriveResult.Success, workers.TruckDrives.TryStop(a));
            long kept = _fleet.LoadKilograms(a);
            Assert.That(kept, Is.InRange(3_000, 9_000), "part of a load");
            Assert.AreEqual(GameId.None, _spots.HolderOf(Load), "Stop frees the loading spot");

            float parkDeadline = Time.realtimeSinceStartup + 40f;
            while (Machine(a).WorkState != EquipmentWorkState.Parked && Time.realtimeSinceStartup < parkDeadline)
            {
                yield return null;
            }
            Assert.AreEqual(EquipmentWorkState.Parked, Machine(a).WorkState, "it drives home");
            Assert.AreEqual(kept, _fleet.LoadKilograms(a), "what was loaded stays in the truck (developer decision)");
            Assert.AreEqual(totalKg, stock.TotalAmount(ResourceType.RawOre), "no ore made or lost");
            Assert.AreEqual(totalGold, stock.TotalOreGold(ResourceType.RawOre), "no gold made or lost");
        }

        [UnityTest]
        public IEnumerator HopperFull_TruckUnloadsWhatFits_WaitsAtTheSpot_AndStopTakesTheRestHome()
        {
            GameId a = default, b = default;
            yield return TwoTrucks((x, y) => { a = x; b = y; });
            GameId hopper = LogisticsSystem.Current.HopperStorageId;
            FillOre(hopper, 15_000); // room for 5 t only (the crusher does not process until STEP 083)
            FillOreStorage(30_000);
            Inventory stock = InventorySystem.Current.Inventory;
            long totalKg = stock.TotalAmount(ResourceType.RawOre);
            long totalGold = stock.TotalOreGold(ResourceType.RawOre);
            WorkerSystem workers = WorkerSystem.Current;
            Assert.AreEqual(TestDriveResult.Success, workers.TruckDrives.TryStart(a));
            float deadline = Time.realtimeSinceStartup + 120f;
            while (!workers.TruckDrives.IsBlockedAtSpot(a) && workers.TruckDrives.IsDriving(a) && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }
            Assert.IsTrue(workers.TruckDrives.IsBlockedAtSpot(a), "the truck waits at the unloading spot");
            Assert.AreEqual(20_000, stock.GetAmount(hopper, ResourceType.RawOre), "the hopper is full");
            Assert.AreEqual(5_000, _fleet.LoadKilograms(a), "it unloaded what fitted; 5 t stays aboard");
            Assert.AreEqual(a, _spots.HolderOf(Unload), "it keeps the unloading spot while it waits");
            Assert.IsTrue(_spawner.TryGetView(a, out EquipmentView view));
            _selection.SetSelection(view.Selectable);
            _panel.Refresh();
            Assert.AreEqual(EquipmentInfoFormat.HopperFull, _panel.StatusText.text);

            long waitUntil = GameTimeSystem.Current.Clock.TotalMinutes + 30;
            while (GameTimeSystem.Current.Clock.TotalMinutes < waitUntil)
            {
                yield return null;
            }
            Assert.IsTrue(workers.TruckDrives.IsBlockedAtSpot(a), "still waiting 30 game minutes later");
            Assert.AreEqual(5_000, _fleet.LoadKilograms(a));

            Assert.AreEqual(TestDriveResult.Success, workers.TruckDrives.TryStop(a));
            Assert.AreEqual(GameId.None, _spots.HolderOf(Unload), "Stop frees the unloading spot");
            float parkDeadline = Time.realtimeSinceStartup + 40f;
            while (Machine(a).WorkState != EquipmentWorkState.Parked && Time.realtimeSinceStartup < parkDeadline)
            {
                yield return null;
            }
            Assert.AreEqual(EquipmentWorkState.Parked, Machine(a).WorkState, "it drives home");
            Assert.AreEqual(5_000, _fleet.LoadKilograms(a), "with the rest of its load");
            Assert.AreEqual(totalKg, stock.TotalAmount(ResourceType.RawOre), "no ore made or lost");
            Assert.AreEqual(totalGold, stock.TotalOreGold(ResourceType.RawOre), "no gold made or lost");
        }
    }
}
