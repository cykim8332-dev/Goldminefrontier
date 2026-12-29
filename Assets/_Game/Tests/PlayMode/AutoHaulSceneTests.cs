using System.Collections;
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
    /// STEP 080 in the real scene (done criterion: trucks repeat transport jobs by themselves) — two trucks switched to Auto haul carry
    /// the automatic requests until the crusher hopper is full and then wait at home with their operators aboard; a request cancelled
    /// before loading sends the truck home; a breakdown gives the request back and the repaired truck delivers the ore it still carries.
    /// (자동 운송 장면 통합: 트럭 2대가 스스로 반복 운반 → 투입구 20 t·대기, 싣기 전 취소, 고장 후 요청 되돌림·남은 광석 배달)
    /// </summary>
    public class AutoHaulSceneTests
    {
        private EquipmentSpawner _spawner;
        private SelectionController _selection;
        private EquipmentInfoPanel _panel;
        private EquipmentFleet _fleet;

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            yield return SceneManager.LoadSceneAsync("TestMine", LoadSceneMode.Single);
            yield return null;
            ResetGame();
            _spawner = Object.FindAnyObjectByType<EquipmentSpawner>();
            _selection = Object.FindAnyObjectByType<SelectionController>();
            _panel = Object.FindAnyObjectByType<EquipmentInfoPanel>();
            _fleet = VehicleSystem.Current.Fleet;
            Assert.IsNotNull(LogisticsSystem.Current.Hauls);
            Assert.AreSame(LogisticsSystem.Current.Hauls, VehicleSystem.Current.Hauls, "logistics plugs the haul jobs into the vehicles");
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
            EconomySystem.Current?.Wallet?.ResetToNewGame();
        }

        private static void FillOreStorage(long kilograms)
        {
            InventorySystem inventory = InventorySystem.Current;
            GameId source = LogisticsSystem.Current.SourceStorageId;
            Assert.IsTrue(source.IsValid, "an ore storage to load from");
            Assert.IsTrue(OreBatch.TryCreate(inventory.NewBatchId(), kilograms, kilograms * 5, GameId.None, out OreBatch batch));
            Assert.AreEqual(InventoryResult.Success,
                inventory.Inventory.TryAddOre(inventory.NewTransactionId(), source, ResourceType.RawOre, batch, "test ore"));
        }

        private static long HopperKg() =>
            InventorySystem.Current.Inventory.GetAmount(LogisticsSystem.Current.HopperStorageId, ResourceType.RawOre);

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

        private static IEnumerator WaitFor(System.Func<bool> done, float seconds)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (!done() && Time.realtimeSinceStartup < end)
            {
                yield return null;
            }
        }

        // Trucks with their operators assigned.
        private IEnumerator Trucks(int count, System.Action<GameId[], GameId[]> done)
        {
            WorkerSystem workers = WorkerSystem.Current;
            var trucks = new GameId[count];
            var ops = new GameId[count];
            for (int i = 0; i < count; i++)
            {
                Assert.AreEqual(BuyResult.Success, VehicleSystem.Current.Purchase.TryBuy("equipment.dump_truck_basic", out trucks[i]));
                Assert.AreEqual(HireResult.Success, workers.Hiring.TryHire(workers.Market.Candidates[0].Id, out ops[i]));
            }
            yield return null;
            yield return null;
            for (int i = 0; i < count; i++)
            {
                Assert.AreEqual(OperatorResult.Success, workers.Operators.TryAssign(trucks[i], ops[i]));
            }
            done(trucks, ops);
        }

        [UnityTest]
        public IEnumerator TwoTrucks_RepeatTheRequestsByThemselves_UntilTheHopperIsFull_ThenWaitAtHome()
        {
            GameId[] trucks = null, ops = null;
            yield return Trucks(2, (t, o) => { trucks = t; ops = o; });
            WorkerSystem workers = WorkerSystem.Current;
            TruckHauling hauling = workers.TruckHauling;

            // Truck A through the window's switch, truck B in code.
            Assert.IsTrue(_spawner.TryGetView(trucks[0], out EquipmentView viewA));
            _selection.SetSelection(viewA.Selectable);
            yield return null;
            Assert.AreEqual("Auto haul: Off", _panel.DriveText.text);
            Assert.IsTrue(_panel.DriveButton.interactable);
            _panel.DriveButton.onClick.Invoke();
            Assert.IsNull(_panel.LastMessage);
            Assert.AreEqual("Auto haul: On", _panel.DriveText.text);
            Assert.IsTrue(hauling.TrySetAuto(trucks[1], true));

            FillOreStorage(30_000);
            Inventory stock = InventorySystem.Current.Inventory;
            long totalKg = stock.TotalAmount(ResourceType.RawOre);
            long totalGold = stock.TotalOreGold(ResourceType.RawOre);
            bool sawToLoading = false, sawUnloading = false, sawInProgress = false, sawWaitingText = false;
            int bothOnTrips = 0;
            // STEP 118: the model shows the trip — wheels roll, the ore heap rides in the bed, the bed tips while unloading
            EquipmentMotion motion = viewA.Motion;
            Assert.IsNotNull(motion, "the truck model moves its parts");
            Assert.IsTrue(motion.IsTruck);
            Assert.AreEqual(4, motion.Wheels.Length, "four wheels");
            Assert.IsFalse(motion.Load.gameObject.activeSelf, "an empty bed at first");
            Quaternion wheelBefore = motion.Wheels[0].localRotation;
            bool sawLoadShown = false, sawTipWhileDriving = false;
            float mostTip = 0f;
            float end = Time.realtimeSinceStartup + 150f;
            while (Time.realtimeSinceStartup < end)
            {
                Assert.AreEqual(totalKg, stock.TotalAmount(ResourceType.RawOre), "ore is only moved, never made or lost");
                Assert.AreEqual(totalGold, stock.TotalOreGold(ResourceType.RawOre), "its gold moves with it");
                string status = _panel.StatusText.text;
                sawToLoading |= status == "To Loading spot";
                sawUnloading |= status.StartsWith("Unloading");
                foreach (TransportRequest r in LogisticsSystem.Current.Requests.Requests)
                {
                    sawInProgress |= r.State == TransportRequestState.InProgress;
                }
                if (hauling.IsOnTrip(trucks[0]) && hauling.IsOnTrip(trucks[1]))
                {
                    bothOnTrips++;
                }
                HaulState stateA = hauling.StateOf(trucks[0]);
                sawLoadShown |= motion.Load.gameObject.activeSelf && _fleet.LoadKilograms(trucks[0]) > 0;
                if (stateA == HaulState.Unloading)
                {
                    mostTip = Mathf.Max(mostTip, motion.BedAngle);
                }
                sawTipWhileDriving |= stateA == HaulState.ToUnloading && motion.BedAngle > 1f;
                if (HopperKg() >= 20_000 && LogisticsSystem.Current.Requests.Count == 0
                    && hauling.StateOf(trucks[0]) == HaulState.WaitingForWork && hauling.StateOf(trucks[1]) == HaulState.WaitingForWork)
                {
                    sawWaitingText = status == "Waiting for work";
                    if (sawWaitingText)
                    {
                        break;
                    }
                }
                yield return null;
            }
            Assert.AreEqual(20_000, HopperKg(), "two loads fill the 20 t hopper (done criterion: they repeated the job by themselves)");
            Assert.AreEqual(0, LogisticsSystem.Current.Requests.Count, "every request delivered, no new one while the hopper is full");
            Assert.IsTrue(sawToLoading && sawUnloading, "the window followed the trip");
            Assert.IsTrue(sawLoadShown, "the ore heap shows while the truck carries ore");
            Assert.Greater(mostTip, 10f, "the bed tipped up while unloading");
            Assert.IsFalse(sawTipWhileDriving, "the bed stays down on the way");
            Assert.AreNotEqual(wheelBefore, motion.Wheels[0].localRotation, "the wheels rolled");
            Assert.IsTrue(sawInProgress, "requests were taken by trucks");
            Assert.Greater(bothOnTrips, 0, "both trucks hauled at the same time");
            Assert.IsTrue(sawWaitingText, "nothing to do: \"Waiting for work\"");
            Assert.IsFalse(motion.Load.gameObject.activeSelf, "no heap in the empty bed");
            Assert.Less(motion.BedAngle, 1f, "the bed is down again");
            foreach (GameId t in trucks)
            {
                Assert.AreEqual(0, _fleet.LoadKilograms(t), "empty again");
                Assert.AreEqual(EquipmentWorkState.Parked, Machine(t).WorkState);
                Assert.AreEqual(9f, Machine(t).Z, 0.01f, "waits on its parking spot");
                Assert.IsTrue(workers.Operators.OperatorOf(t).IsValid, "on auto haul the operator stays aboard at home");
            }
            yield return new WaitForSeconds(1f);
            Assert.AreEqual(HaulState.WaitingForWork, hauling.StateOf(trucks[0]), "keeps waiting (no driving back and forth)");
            Assert.AreEqual(EquipmentWorkState.Parked, Machine(trucks[0]).WorkState);

            _panel.DriveButton.onClick.Invoke();
            Assert.AreEqual("Auto haul: Off", _panel.DriveText.text);
            yield return null;
            Assert.AreEqual(HaulState.Off, hauling.StateOf(trucks[0]));
        }

        [UnityTest]
        public IEnumerator CancelBeforeLoading_SendsTheTruckHome_EmptyAndWaiting()
        {
            GameId[] trucks = null, ops = null;
            yield return Trucks(1, (t, o) => { trucks = t; ops = o; });
            GameId truck = trucks[0];
            TruckHauling hauling = WorkerSystem.Current.TruckHauling;
            LogisticsSystem.Current.Requests.SetAutoEnabled(false); // only the hand-made request
            FillOreStorage(30_000);
            GameId request = ManualRequest();
            Assert.IsTrue(hauling.TrySetAuto(truck, true));
            yield return WaitFor(() => hauling.StateOf(truck) == HaulState.ToLoading, 30f);
            Assert.AreEqual(HaulState.ToLoading, hauling.StateOf(truck));
            Assert.IsTrue(LogisticsSystem.Current.Requests.TryGet(request, out TransportRequest r) && r.TruckId == truck);

            Assert.AreEqual(TransportResult.Success, LogisticsSystem.Current.Requests.TryCancel(request));
            yield return null;
            Assert.AreEqual(HaulState.Cancelled, hauling.StateOf(truck), "cancelled before loading");
            Assert.IsFalse(WorkerSystem.Current.TruckDrives.IsDriving(truck));
            yield return WaitFor(() => hauling.StateOf(truck) == HaulState.WaitingForWork, 60f);
            Assert.AreEqual(HaulState.WaitingForWork, hauling.StateOf(truck), "home again, waiting");
            Assert.AreEqual(0, _fleet.LoadKilograms(truck), "nothing was loaded");
            Assert.AreEqual(9f, Machine(truck).Z, 0.01f);
            Assert.AreEqual(0, HopperKg());
        }

        [UnityTest]
        public IEnumerator Breakdown_GivesTheRequestBack_TheRepairedTruckDeliversItsOre()
        {
            GameId[] trucks = null, ops = null;
            yield return Trucks(1, (t, o) => { trucks = t; ops = o; });
            GameId truck = trucks[0];
            WorkerSystem workers = WorkerSystem.Current;
            TruckHauling hauling = workers.TruckHauling;
            LogisticsSystem.Current.Requests.SetAutoEnabled(false);
            FillOreStorage(30_000);
            GameId request = ManualRequest();
            Assert.IsTrue(hauling.TrySetAuto(truck, true));
            yield return WaitFor(() => hauling.StateOf(truck) == HaulState.ToUnloading, 60f);
            Assert.AreEqual(HaulState.ToUnloading, hauling.StateOf(truck), "loaded, on the way to the crusher");
            long load = _fleet.LoadKilograms(truck);
            Assert.AreEqual(10_000, load);

            Assert.AreEqual(EquipmentResult.Success, _fleet.TryChangeState(truck, EquipmentWorkState.Broken));
            yield return null;
            yield return null;
            Assert.AreEqual(HaulState.Broken, hauling.StateOf(truck));
            Assert.IsTrue(LogisticsSystem.Current.Requests.TryGet(request, out TransportRequest r));
            Assert.AreEqual(TransportRequestState.Waiting, r.State, "the request waits in the list again");
            Assert.AreEqual(load, _fleet.LoadKilograms(truck), "the ore stays in the truck");
            Assert.IsFalse(workers.TruckDrives.IsDriving(truck), "it stopped where it is");

            Assert.AreEqual(EquipmentResult.Success, _fleet.TryChangeState(truck, EquipmentWorkState.Parked)); // repaired
            if (!workers.Operators.OperatorOf(truck).IsValid)
            {
                Assert.AreEqual(OperatorResult.Success, workers.Operators.TryAssign(truck, ops[0]), "the operator got out at the breakdown");
            }
            yield return WaitFor(() => HopperKg() >= 10_000, 90f);
            Assert.AreEqual(10_000, HopperKg(), "the repaired truck delivered the ore it carried");
            yield return WaitFor(() => HopperKg() >= 20_000 && LogisticsSystem.Current.Requests.Count == 0, 90f); // delivered when it leaves the spot
            Assert.AreEqual(20_000, HopperKg(), "then it took the waiting request and delivered it too");
            Assert.AreEqual(0, LogisticsSystem.Current.Requests.Count);
        }
    }
}
