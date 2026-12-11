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
    /// STEP 081 in the real scene (done criterion: with several vehicles permanent jams become rarer and are noticed) — two trucks on
    /// auto haul keep their gap (one waits for the other ahead) and still fill the hopper without a jam; a truck that cannot move for
    /// 20 s + 20 s gives up its drive (spot freed, request back in the list, "Stuck, recovering") and, able to move again, drives home
    /// and delivers the request after all.
    /// (차량 정체 장면 통합: 트럭 2대 간격 유지·정체 없이 운송, 움직이지 못하는 트럭 → 단계적 복구 → 귀가 후 다시 배달)
    /// </summary>
    public class TruckTrafficSceneTests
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
            Assert.IsNotNull(WorkerSystem.Current.Traffic, "workers keep the trucks' traffic state");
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

        private static void FillOreStorage(long kilograms)
        {
            InventorySystem inventory = InventorySystem.Current;
            GameId source = LogisticsSystem.Current.SourceStorageId;
            Assert.IsTrue(OreBatch.TryCreate(inventory.NewBatchId(), kilograms, kilograms * 5, GameId.None, out OreBatch batch));
            Assert.AreEqual(InventoryResult.Success,
                inventory.Inventory.TryAddOre(inventory.NewTransactionId(), source, ResourceType.RawOre, batch, "test ore"));
        }

        private static long HopperKg() =>
            InventorySystem.Current.Inventory.GetAmount(LogisticsSystem.Current.HopperStorageId, ResourceType.RawOre);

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

        private IEnumerator Trucks(int count, System.Action<GameId[]> done)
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
            done(trucks);
        }

        [UnityTest]
        public IEnumerator TwoTrucks_KeepTheirGap_OneWaitsForTheOther_AndNoneJams()
        {
            GameId[] trucks = null;
            yield return Trucks(2, t => trucks = t);
            WorkerSystem workers = WorkerSystem.Current;
            TruckTraffic traffic = workers.Traffic;
            Assert.IsTrue(_spawner.TryGetView(trucks[0], out EquipmentView viewA));
            Assert.IsTrue(_spawner.TryGetView(trucks[1], out EquipmentView viewB));
            FillOreStorage(30_000);
            Assert.IsTrue(workers.TruckHauling.TrySetAuto(trucks[0], true));
            Assert.IsTrue(workers.TruckHauling.TrySetAuto(trucks[1], true));

            bool sawHeld = false, sawRecovering = false;
            float closestDriving = float.MaxValue;
            float end = Time.realtimeSinceStartup + 150f;
            while (Time.realtimeSinceStartup < end)
            {
                foreach (GameId t in trucks)
                {
                    sawHeld |= traffic.IsHeld(t);
                    sawRecovering |= traffic.IsRecovering(t);
                }
                if (viewA.Mover.State == MoveState.Moving && viewB.Mover.State == MoveState.Moving && !viewA.Mover.IsHeld && !viewB.Mover.IsHeld)
                {
                    Vector3 d = viewA.transform.position - viewB.transform.position;
                    d.y = 0f;
                    closestDriving = Mathf.Min(closestDriving, d.magnitude);
                }
                if (HopperKg() >= 20_000 && LogisticsSystem.Current.Requests.Count == 0
                    && Machine(trucks[0]).WorkState == EquipmentWorkState.Parked && Machine(trucks[1]).WorkState == EquipmentWorkState.Parked)
                {
                    break;
                }
                yield return null;
            }
            Debug.Log("[Tests] STEP 081 two trucks: held seen " + sawHeld + ", closest while both drove " + closestDriving + " m.");
            Assert.AreEqual(20_000, HopperKg(), "both trucks hauled and filled the hopper");
            Assert.IsFalse(sawRecovering, "no jam on the way");
            Assert.IsTrue(sawHeld, "the trucks met and one waited for the other ahead");
            Assert.Greater(closestDriving, 2f, "two driving trucks never ran into each other");
            Assert.IsFalse(viewA.Mover.IsHeld || viewB.Mover.IsHeld, "nobody waits once parked");
        }

        [UnityTest]
        public IEnumerator TruckThatCannotMove_RecoversStepByStep_ThenDeliversAfterAll()
        {
            GameId[] trucks = null;
            yield return Trucks(1, t => trucks = t);
            GameId truck = trucks[0];
            WorkerSystem workers = WorkerSystem.Current;
            TruckHauling hauling = workers.TruckHauling;
            TruckTraffic traffic = workers.Traffic;
            LogisticsSystem logistics = LogisticsSystem.Current;
            logistics.Requests.SetAutoEnabled(false);
            FillOreStorage(30_000);
            Assert.AreEqual(TransportResult.Success, logistics.Requests.TryCreate(logistics.SourceStorageId, logistics.HopperStorageId,
                ResourceType.RawOre, 10_000, TransportPriority.Normal, GameTimeSystem.Current.Clock.TotalMinutes, out GameId request));
            Assert.IsTrue(_spawner.TryGetView(truck, out EquipmentView view));
            _selection.SetSelection(view.Selectable);
            Assert.IsTrue(hauling.TrySetAuto(truck, true));
            yield return WaitFor(() => hauling.StateOf(truck) == HaulState.ToLoading && view.Mover.State == MoveState.Moving, 30f);
            Assert.AreEqual(HaulState.ToLoading, hauling.StateOf(truck));

            // Something keeps the truck where it is (it should drive but cannot move).
            float speed = view.Mover.Agent.speed;
            view.Mover.Agent.speed = 0f;
            view.Mover.Agent.velocity = Vector3.zero;
            yield return WaitFor(() => traffic.Jams.LevelOf(truck) == 1, 30f);
            Assert.AreEqual(1, traffic.Jams.LevelOf(truck), "20 s: it tried to find its way again first");
            Assert.IsTrue(workers.TruckDrives.IsDriving(truck), "still on its drive after the first step");
            yield return WaitFor(() => traffic.IsRecovering(truck), 30f);
            Assert.IsTrue(traffic.IsRecovering(truck), "20 s more: it gave up");
            yield return null;
            yield return null;
            Assert.IsFalse(workers.TruckDrives.IsDriving(truck), "the drive ended");
            Assert.AreEqual(0, logistics.Reservations.HeldBy(truck).Count, "its work spot is free for others");
            Assert.IsTrue(logistics.Requests.TryGet(request, out TransportRequest r));
            Assert.AreEqual(TransportRequestState.Waiting, r.State, "the request waits in the list again");
            Assert.AreEqual("Stuck, recovering", _panel.StatusText.text);

            // Able to move again: home, then the request after all.
            view.Mover.Agent.speed = speed;
            yield return WaitFor(() => !traffic.IsRecovering(truck), 60f);
            Assert.IsFalse(traffic.IsRecovering(truck), "home again");
            yield return WaitFor(() => HopperKg() >= 10_000 && logistics.Requests.Count == 0, 120f);
            Assert.AreEqual(10_000, HopperKg(), "the request was delivered after all");
            Assert.AreEqual(0, logistics.Requests.Count);
        }
    }
}
