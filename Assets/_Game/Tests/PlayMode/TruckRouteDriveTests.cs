using System.Collections;
using GoldMineFrontier.AI;
using GoldMineFrontier.Core;
using GoldMineFrontier.Economy;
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
    /// STEP 074: a truck drives the fixed test route in the real scene (done criterion: the truck drives the given route reliably)
    /// — the truck window picks an operator, Test Drive waits for it to get in, the truck passes the four route points in order
    /// along the walkable map, parks again and its operator gets out; Stop sends it home at once; a point it cannot reach makes
    /// it retry and then give up. The road is drawn between the points.
    /// (고정 경로 시험 주행 장면 통합: 운전원 → Test Drive → 지점 4개 차례로 → 주차·하차, Stop, 갈 수 없는 지점은 실패 처리)
    /// </summary>
    public class TruckRouteDriveTests
    {
        private EquipmentSpawner _spawner;
        private SelectionController _selection;
        private EquipmentInfoPanel _panel;
        private MinerPickerPanel _picker;
        private TruckRoute _route;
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
            _picker = Object.FindAnyObjectByType<MinerPickerPanel>(FindObjectsInactive.Include);
            _route = Object.FindAnyObjectByType<TruckRoute>();
            Assert.IsNotNull(_route, "the test route in the scene");
            _fleet = VehicleSystem.Current.Fleet;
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
            MiningSystem.Current?.Veins.ResetToNewGame();
            WorkerSystem.Current?.Jobs?.ResetToVeins();
            WorkerSystem.Current?.Roster.ResetToNewGame();
            WorkerSystem.Current?.Activities?.ResetToRoster();
            VehicleSystem.Current?.Fleet?.ResetToNewGame();
            WorkerSystem.Current?.EquipmentJobs?.ResetToVeins();
            WorkerSystem.Current?.TruckDrives?.Reset();
            EconomySystem.Current?.Wallet?.ResetToNewGame();
        }

        private static float Flat(Vector3 a, Vector3 b) => Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));

        private IEnumerator WaitFor(System.Func<bool> condition, float seconds)
        {
            float deadline = Time.realtimeSinceStartup + seconds;
            while (!condition() && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }
        }

        private EquipmentState Machine(GameId id)
        {
            Assert.IsTrue(_fleet.TryGet(id, out EquipmentState e));
            return e;
        }

        // Buys a truck, hires a miner, opens the truck window and picks the miner as its operator there.
        private IEnumerator TruckWithOperator(System.Action<GameId, GameId, EquipmentView> done)
        {
            Assert.AreEqual(BuyResult.Success, VehicleSystem.Current.Purchase.TryBuy("equipment.dump_truck_basic", out GameId truck));
            WorkerSystem workers = WorkerSystem.Current;
            Assert.AreEqual(HireResult.Success, workers.Hiring.TryHire(workers.Market.Candidates[0].Id, out GameId op));
            yield return null;
            yield return null;
            Assert.IsTrue(_spawner.TryGetView(truck, out EquipmentView view));
            _selection.SetSelection(view.Selectable);
            yield return null;
            Assert.IsTrue(_panel.IsOpen);
            Assert.IsTrue(_panel.DriveRow.activeSelf, "a truck has the Test Drive line");
            Assert.IsTrue(_panel.PickButton.gameObject.activeSelf);
            _panel.PickButton.onClick.Invoke();
            Assert.IsTrue(_picker.IsOpen && _picker.IsOperatorMode, "Pick opens the operator picker for the truck");
            Assert.AreEqual(truck, _picker.EquipmentId);
            yield return null;
            Assert.IsTrue(_picker.IsOpen, "stays open without a vein");
            Assert.AreEqual(OperatorResult.Success, _picker.PickOperator(op));
            done(truck, op, view);
        }

        [UnityTest]
        public IEnumerator TestDrive_PassesTheFourPointsInOrder_ParksAgain_AndTheOperatorGetsOut()
        {
            GameId truck = default, op = default;
            EquipmentView view = null;
            yield return TruckWithOperator((t, o, v) => { truck = t; op = o; view = v; });
            Assert.AreEqual(4, _route.Count);
            Assert.AreEqual(3, _route.RoadPieceCount, "a road between the four points");
            Vector3 parking = view.transform.position;
            WorkerSystem workers = WorkerSystem.Current;

            Assert.AreEqual(TestDriveResult.Success, workers.TruckDrives.TryStart(truck)); // STEP 080: the button is now Auto haul
            Assert.IsTrue(workers.TruckDrives.IsDriving(truck));
            yield return null;
            Assert.AreEqual("Auto haul: Off", _panel.DriveText.text);
            StringAssert.Contains("Operator walking", _panel.StatusText.text, "waits for its operator");
            Assert.AreEqual(EquipmentWorkState.Parked, Machine(truck).WorkState);

            // Each point in turn, close to it when the next one starts.
            for (int i = 0; i < _route.Count; i++)
            {
                int point = i;
                yield return WaitFor(() => !workers.TruckDrives.TryGetProgress(truck, out RouteProgress p) || p.Index > point, 60f);
                Assert.IsTrue(!workers.TruckDrives.TryGetProgress(truck, out RouteProgress r) || r.Index > point, "reached point " + (point + 1));
                Assert.LessOrEqual(Flat(view.transform.position, _route.PointAt(point)), CharacterMover.ArrivalRadius + 1.6f,
                    "at point " + (point + 1) + " when it moved on");
                if (point == 0)
                {
                    Assert.AreEqual(MinerActivity.Driving, workers.Activities.Get(op), "drives with its operator aboard");
                }
            }
            Assert.IsFalse(workers.TruckDrives.IsDriving(truck), "route done (done criterion)");
            Assert.IsNull(workers.TruckDrives.LastProblem(truck));

            yield return WaitFor(() => Machine(truck).WorkState == EquipmentWorkState.Parked, 40f);
            Assert.AreEqual(EquipmentWorkState.Parked, Machine(truck).WorkState, "parked again");
            Assert.AreEqual(9f, Machine(truck).Z, 0.01f, "on a parking spot (row z = 9)");
            Assert.Less(Flat(view.transform.position, new Vector3(Machine(truck).X, 0f, Machine(truck).Z)), 0.6f);
            yield return null;
            Assert.IsFalse(workers.Operators.OperatorOf(truck).IsValid, "home again: the operator gets out");
            Assert.AreEqual("Auto haul: Off", _panel.DriveText.text);
        }

        [UnityTest]
        public IEnumerator Stop_SendsTheTruckHome_AndAnUnreachablePointIsRetriedThenGivenUp()
        {
            GameId truck = default, op = default;
            EquipmentView view = null;
            yield return TruckWithOperator((t, o, v) => { truck = t; op = o; view = v; });
            WorkerSystem workers = WorkerSystem.Current;
            Assert.AreEqual(TestDriveResult.Success, workers.TruckDrives.TryStart(truck));
            yield return WaitFor(() => workers.TruckDrives.TryGetProgress(truck, out RouteProgress p) && p.Index >= 1, 60f);
            Assert.IsTrue(workers.TruckDrives.TryGetProgress(truck, out RouteProgress progress) && progress.Index >= 1, "on its way");
            Assert.AreEqual(TestDriveResult.Success, workers.TruckDrives.TryStop(truck)); // Stop
            Assert.IsFalse(workers.TruckDrives.IsDriving(truck));
            yield return WaitFor(() => Machine(truck).WorkState == EquipmentWorkState.Parked, 40f);
            Assert.AreEqual(9f, Machine(truck).Z, 0.01f, "Stop: back to a parking spot");

            // A point far outside the mine cannot be reached: retried, then the drive gives up and the truck stays home.
            Transform second = _route.transform.GetChild(1);
            Vector3 old = second.position;
            second.position = new Vector3(500f, 0f, 500f);
            try
            {
                Assert.AreEqual(OperatorResult.Success, workers.Operators.TryAssign(truck, op), "the operator got out at home: pick it again");
                Assert.AreEqual(TestDriveResult.Success, workers.TruckDrives.TryStart(truck));
                yield return WaitFor(() => !workers.TruckDrives.IsDriving(truck), 60f);
                Assert.IsFalse(workers.TruckDrives.IsDriving(truck), "gave up");
                StringAssert.Contains("route point 2", workers.TruckDrives.LastProblem(truck));
                yield return WaitFor(() => Machine(truck).WorkState == EquipmentWorkState.Parked, 40f);
                Assert.AreEqual(9f, Machine(truck).Z, 0.01f, "home again after the failure");
                yield return null;
                Assert.AreEqual("Test drive failed", _panel.StatusText.text);
            }
            finally
            {
                second.position = old;
            }
        }
    }
}
