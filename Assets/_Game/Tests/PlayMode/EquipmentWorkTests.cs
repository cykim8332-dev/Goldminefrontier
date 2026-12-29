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
    /// STEP 071: an excavator in the real scene (done criterion: ore can be produced with an excavator) — a bought machine appears
    /// at its parking spot; the vein window's Excavator line sends it (developer decision), it drives along the map at its card
    /// speed, digs only once it arrived (Working), the shown rate matches, ore reaches the storage; Recall drives it back to a
    /// parking spot (Parked). The Send button is grey while there is no free excavator.
    /// STEP 072: it waits for its operator ("Needs operator"); "Pick" on the Operator line opens the picker in operator mode, the
    /// miner walks over, gets in and rides along, the machine drives and digs, the ore goes on the operator's record, and back at
    /// the parking spot the operator gets out.
    /// (굴착기 장면 통합: 구매 → 주차장에 나타남, 광맥 창 Send → 길 따라 이동 → 도착 후 채굴 → Recall → 주차)
    /// </summary>
    public class EquipmentWorkTests
    {
        private EquipmentSpawner _spawner;
        private EquipmentWorkController _controller;
        private VeinExcavatorView _line;
        private VeinOperatorView _seatLine;
        private MinerPickerPanel _picker;
        private SelectionController _selection;
        private EquipmentFleet _fleet;
        private GameId _veinB;

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            yield return SceneManager.LoadSceneAsync("TestMine", LoadSceneMode.Single);
            yield return null;
            ResetGame();
            _spawner = Object.FindAnyObjectByType<EquipmentSpawner>();
            _controller = Object.FindAnyObjectByType<EquipmentWorkController>();
            _line = Object.FindAnyObjectByType<VeinExcavatorView>();
            _seatLine = Object.FindAnyObjectByType<VeinOperatorView>();
            _picker = Object.FindAnyObjectByType<MinerPickerPanel>(FindObjectsInactive.Include);
            _selection = Object.FindAnyObjectByType<SelectionController>();
            Assert.IsNotNull(_spawner, "equipment spawner in the scene");
            Assert.IsNotNull(_controller, "equipment controller in the scene");
            Assert.IsNotNull(_line, "excavator line in the vein window");
            Assert.IsNotNull(_seatLine, "operator line in the vein window");
            Assert.IsNotNull(_picker, "miner picker");
            _fleet = VehicleSystem.Current.Fleet;
            _veinB = MiningSystem.Current.Veins.FindBySite("test_b");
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

        [UnityTest]
        public IEnumerator BoughtExcavator_DrivesToTheVein_DigsOre_AndDrivesBackOnRecall()
        {
            OreVeinView veinView = GameObject.Find("TestMine/OreVeins/Vein_TestB").GetComponent<OreVeinView>();
            veinView.Link(); // the veins were reset to a new game: new ids
            _selection.SetSelection(veinView.GetComponent<SelectableObject>());
            yield return null;
            Assert.AreEqual(_veinB, Object.FindAnyObjectByType<VeinInfoPanel>().ShownVeinId);
            Assert.AreEqual("None", _line.StatusText.text);
            Assert.AreEqual("Send", _line.ActionText.text);
            Assert.IsFalse(_line.ActionButton.interactable, "no excavator owned: Send is grey");
            var button = (RectTransform)_line.ActionButton.transform;
            var row = (RectTransform)button.parent;
            Assert.LessOrEqual(button.rect.height, row.rect.height + 0.5f, "the button stays inside its line (does not touch Assign)");

            Assert.AreEqual(BuyResult.Success, VehicleSystem.Current.Purchase.TryBuy("equipment.excavator_basic", out GameId ex));
            yield return null;
            yield return null;
            Assert.IsTrue(_spawner.TryGetView(ex, out EquipmentView view), "the bought machine appears");
            Vector3 parking = view.transform.position;
            Assert.Less(Flat(parking, new Vector3(4f, 0f, 9f)), 0.5f, "at the first parking spot");
            Assert.AreEqual(1.5f, view.Mover.Agent.speed, 0.001f, "card speed 1.5 m/s");
            Assert.IsTrue(_line.ActionButton.interactable, "a free excavator: Send works");

            long oreBefore = MiningSystem.Current.Production.MinedKilograms;
            _line.ActionButton.onClick.Invoke();
            Assert.AreEqual(_veinB, MiningSystem.Current.Veins.FindVeinOfEquipment(ex), "sent to vein B");
            yield return null;
            // STEP 072: no operator yet: it waits at the parking spot.
            Assert.AreEqual(EquipmentWorkState.Parked, Machine(ex).WorkState, "no operator: stays parked");
            Assert.AreEqual("Needs operator", _line.StatusText.text);
            Assert.AreEqual("None", _seatLine.SeatText.text);
            Assert.AreEqual("Pick", _seatLine.PickText.text);
            Assert.IsFalse(_seatLine.ReleaseButton.interactable);
            var seatButton = (RectTransform)_seatLine.PickButton.transform;
            Assert.LessOrEqual(seatButton.rect.height, ((RectTransform)seatButton.parent).rect.height + 0.5f, "the Pick button stays inside its line");

            WorkerSystem workers = WorkerSystem.Current;
            Assert.AreEqual(HireResult.Success, workers.Hiring.TryHire(workers.Market.Candidates[0].Id, out GameId op));
            _seatLine.PickButton.onClick.Invoke();
            Assert.IsTrue(_picker.IsOpen && _picker.IsOperatorMode, "Pick opens the picker for the operator");
            Assert.AreEqual(ex, _picker.EquipmentId);
            yield return null;
            StringAssert.StartsWith("Operator for ", _picker.TitleText.text);
            Assert.IsTrue(_picker.Rows[0].IsAvailable);
            StringAssert.StartsWith("TEC ", _picker.Rows[0].MiningText.text);
            Assert.AreEqual(OperatorResult.Success, _picker.PickOperator(op));
            Assert.IsFalse(_picker.IsOpen, "closes after picking");
            Assert.AreEqual(op, workers.Operators.OperatorOf(ex));
            Assert.AreEqual(AssignResult.Busy, workers.Jobs.Check(op, _veinB), "an operator takes no vein job");
            yield return null;
            yield return null;
            StringAssert.EndsWith("Walking", _seatLine.SeatText.text);
            Assert.AreEqual("Operator walking", _line.StatusText.text);
            Assert.AreEqual(EquipmentWorkState.Parked, Machine(ex).WorkState, "waits for its operator");

            yield return WaitFor(() => workers.Activities.Get(op) == MinerActivity.Driving, 30f);
            Assert.AreEqual(MinerActivity.Driving, workers.Activities.Get(op), "walked over and got in");
            MinerView minerView = System.Array.Find(Object.FindObjectsByType<MinerView>(FindObjectsSortMode.None), m => m.WorkerId == op);
            Assert.IsNotNull(minerView);
            yield return null;
            Assert.IsTrue(minerView.IsRiding, "rides inside the machine");
            Assert.AreEqual("Change", _seatLine.PickText.text);
            Assert.IsTrue(_seatLine.ReleaseButton.interactable);
            yield return WaitFor(() => Machine(ex).WorkState == EquipmentWorkState.Moving, 5f);
            Assert.AreEqual(EquipmentWorkState.Moving, Machine(ex).WorkState, "drives to the vein with its operator");
            Assert.AreEqual(MoveState.Moving, view.Mover.State);
            Assert.AreEqual("On the way", _line.StatusText.text);
            Assert.AreEqual("Recall", _line.ActionText.text);

            yield return WaitFor(() => Flat(view.transform.position, parking) > 2f, 10f);
            Assert.AreEqual(EquipmentWorkState.Moving, Machine(ex).WorkState);
            Assert.AreEqual(oreBefore, MiningSystem.Current.Production.MinedKilograms, "nothing dug while driving");

            yield return WaitFor(() => Machine(ex).WorkState == EquipmentWorkState.Working, 30f);
            Assert.AreEqual(EquipmentWorkState.Working, Machine(ex).WorkState, "arrives and works");
            Assert.IsTrue(_controller.TryGetVeinSpot(_veinB, out Vector3 spot, out _));
            Assert.LessOrEqual(Flat(view.transform.position, spot), CharacterMover.ArrivalRadius + 0.05f, "at the vein's excavator spot");
            yield return null;
            StringAssert.StartsWith("Digging ", _line.StatusText.text);
            Assert.Greater(MiningSystem.Current.Production.EquipmentRate(VeinB), 0);
            Assert.Less(Flat(minerView.transform.position, view.transform.position), 0.5f, "the operator rode along");

            // STEP 118: the excavator model digs while it works
            EquipmentMotion motion = view.Motion;
            Assert.IsNotNull(motion, "the excavator model moves its parts");
            Assert.IsTrue(motion.IsExcavator);
            Quaternion boomBefore = motion.Boom.localRotation;
            yield return new WaitForSeconds(1f);
            Assert.IsTrue(motion.Digging, "digs while working");
            Assert.AreNotEqual(boomBefore, motion.Boom.localRotation, "the boom moved");

            yield return WaitFor(() => MiningSystem.Current.Production.MinedKilograms > oreBefore + 50, 20f);
            Assert.Greater(MiningSystem.Current.Production.MinedKilograms, oreBefore + 50, "done criterion: the excavator produces ore");
            Assert.AreEqual(VeinB.ProducedKilograms, MiningSystem.Current.Production.MinedKilograms - oreBefore, "all of it from vein B");
            Assert.IsTrue(workers.Roster.TryGet(op, out WorkerState driver));
            Assert.AreEqual(VeinB.ProducedKilograms, driver.MinedKilograms, "the excavator's ore is on its operator's record");
            Assert.Greater(driver.Experience, 0, "and gives it experience");

            _line.ActionButton.onClick.Invoke(); // Recall
            Assert.IsFalse(VeinB.HasEquipment);
            yield return null;
            Assert.AreEqual(EquipmentWorkState.Moving, Machine(ex).WorkState, "drives back");
            long dug = VeinB.ProducedKilograms;
            yield return WaitFor(() => Machine(ex).WorkState == EquipmentWorkState.Parked, 30f);
            Assert.AreEqual(EquipmentWorkState.Parked, Machine(ex).WorkState, "parked again");
            Assert.Less(Flat(view.transform.position, new Vector3(Machine(ex).X, 0f, Machine(ex).Z)), 0.5f, "at its parking spot");
            Assert.AreEqual(9f, Machine(ex).Z, 0.01f, "a parking spot (row z = 9)");
            Assert.AreEqual(dug, VeinB.ProducedKilograms, "no digging after the recall");
            Assert.IsFalse(motion.Digging, "the arm rests when parked");
            yield return WaitFor(() => !workers.Operators.OperatorOf(ex).IsValid, 5f);
            Assert.IsFalse(workers.Operators.OperatorOf(ex).IsValid, "back home, the operator gets out");
            yield return null;
            Assert.IsFalse(minerView.IsRiding, "walks again");
            Assert.AreNotEqual(MinerActivity.Driving, workers.Activities.Get(op));
        }

        [UnityTest]
        public IEnumerator ReleasingTheOperator_OnTheWay_StopsTheMachine_AndTheMinerGetsOut()
        {
            OreVeinView veinView = GameObject.Find("TestMine/OreVeins/Vein_TestB").GetComponent<OreVeinView>();
            veinView.Link();
            _selection.SetSelection(veinView.GetComponent<SelectableObject>());
            Assert.AreEqual(BuyResult.Success, VehicleSystem.Current.Purchase.TryBuy("equipment.excavator_basic", out GameId ex));
            WorkerSystem workers = WorkerSystem.Current;
            Assert.AreEqual(HireResult.Success, workers.Hiring.TryHire(workers.Market.Candidates[0].Id, out GameId op));
            yield return null;
            yield return null;
            Assert.AreEqual(EquipmentJobResult.Success, workers.EquipmentJobs.TrySend(_veinB, ex));
            Assert.AreEqual(OperatorResult.Success, workers.Operators.TryAssign(ex, op));
            yield return WaitFor(() => Machine(ex).WorkState == EquipmentWorkState.Moving, 40f);
            Assert.AreEqual(EquipmentWorkState.Moving, Machine(ex).WorkState, "got in and drives");
            Assert.IsTrue(_spawner.TryGetView(ex, out EquipmentView view));
            yield return WaitFor(() => Flat(view.transform.position, new Vector3(4f, 0f, 9f)) > 1.5f, 10f);

            yield return null;
            _seatLine.ReleaseButton.onClick.Invoke(); // X
            Assert.IsFalse(workers.Operators.OperatorOf(ex).IsValid);
            Assert.AreEqual(MinerActivity.Idle, workers.Activities.Get(op), "out of the seat");
            yield return null;
            yield return null;
            Assert.AreEqual(EquipmentWorkState.Parked, Machine(ex).WorkState, "no driver: stops where it is");
            Vector3 stopped = view.transform.position;
            MinerView minerView = System.Array.Find(Object.FindObjectsByType<MinerView>(FindObjectsSortMode.None), m => m.WorkerId == op);
            Assert.IsFalse(minerView.IsRiding, "got out");
            Assert.AreEqual("Needs operator", _line.StatusText.text);
            yield return new WaitForSeconds(1f);
            Assert.Less(Flat(view.transform.position, stopped), 0.05f, "stays put without a driver");
            Assert.AreEqual(_veinB, MiningSystem.Current.Veins.FindVeinOfEquipment(ex), "keeps its job; a new operator drives on");
        }

        private OreVeinState VeinB
        {
            get
            {
                Assert.IsTrue(MiningSystem.Current.Veins.TryGet(_veinB, out OreVeinState vein));
                return vein;
            }
        }
    }
}
