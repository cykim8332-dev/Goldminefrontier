using System.Collections;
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
    /// STEP 073: dump trucks in the real scene (done criterion: a dump truck can be made and selected) — bought trucks appear at
    /// their parking spots; tapping one selects exactly that truck and opens the equipment window (Dump truck, Parked, None,
    /// fuel full, Load 0.00 / 10.00 t); an excavator can be selected too (Work: its vein); the vein window and the equipment
    /// window replace each other; the top bar's ore maximum stays 200 t with trucks bought (developer decision, KI-022).
    /// (덤프트럭 장면 통합: 구매 → 주차장 → 눌러서 그 트럭 선택 → 장비 창, 굴착기도 선택, 광맥 창과 서로 바뀜, 위쪽 바 200 t 유지)
    /// </summary>
    public class EquipmentSelectionTests
    {
        private EquipmentSpawner _spawner;
        private SelectionController _selection;
        private EquipmentInfoPanel _panel;
        private VeinInfoPanel _veinPanel;

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            yield return SceneManager.LoadSceneAsync("TestMine", LoadSceneMode.Single);
            yield return null;
            Camera.main.GetComponent<QuarterViewCamera>().FitWholeArea(); // the game opens closer (STEP 111); these tests use the whole-mine view
            ResetGame();
            _spawner = Object.FindAnyObjectByType<EquipmentSpawner>();
            _selection = Object.FindAnyObjectByType<SelectionController>();
            _panel = Object.FindAnyObjectByType<EquipmentInfoPanel>();
            _veinPanel = Object.FindAnyObjectByType<VeinInfoPanel>();
            Assert.IsNotNull(_panel, "equipment window in the scene");
            yield return null;
        }

        [TearDown]
        public void TearDown()
        {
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

        // Taps the middle of a machine as the player would (a ray from the camera through its screen position).
        private bool Tap(EquipmentView view, out SelectableObject picked)
        {
            Vector3 screen = Camera.main.WorldToScreenPoint(view.transform.position + Vector3.up * 1.5f);
            return _selection.TryPick(new Vector2(screen.x, screen.y), out picked);
        }

        [UnityTest]
        public IEnumerator BoughtTrucks_CanBeTapped_AndOpenTheEquipmentWindow()
        {
            Assert.AreEqual(BuyResult.Success, VehicleSystem.Current.Purchase.TryBuy("equipment.dump_truck_basic", out GameId truckA));
            Assert.AreEqual(BuyResult.Success, VehicleSystem.Current.Purchase.TryBuy("equipment.dump_truck_basic", out GameId truckB));
            yield return null;
            yield return null;
            Assert.IsTrue(_spawner.TryGetView(truckA, out EquipmentView viewA), "the bought truck appears");
            Assert.IsTrue(_spawner.TryGetView(truckB, out EquipmentView viewB));
            Assert.AreEqual(5f, viewA.Mover.Agent.speed, 0.001f, "card speed 5 m/s");
            StringAssert.EndsWith("/ 200 t", Object.FindAnyObjectByType<HudController>().OreText.text, "truck beds are not in the top bar");

            Assert.IsTrue(Tap(viewB, out SelectableObject picked), "the second truck can be tapped");
            Assert.AreEqual(truckB, picked.Id, "exactly the tapped truck (done criterion)");
            Assert.AreEqual(EntityKind.Equipment, picked.Kind);
            _selection.SetSelection(picked);
            yield return null;
            Assert.IsTrue(_panel.IsOpen);
            Assert.AreEqual(truckB, _panel.ShownEquipmentId);
            Assert.AreEqual("Basic Dump Truck", _panel.TitleText.text);
            Assert.AreEqual("Parked", _panel.StatusText.text);
            Assert.AreEqual("Dump truck", _panel.KindText.text);
            Assert.AreEqual("None", _panel.OperatorText.text);
            Assert.AreEqual("160.0 / 160.0 L", _panel.FuelText.text, "a full tank");
            Assert.AreEqual("Load", _panel.LoadLabel.text);
            Assert.AreEqual("0.00 / 10.00 t", _panel.LoadText.text);
            Assert.AreEqual("100 / 100", _panel.DurabilityText.text);

            Assert.IsTrue(Tap(viewA, out picked));
            Assert.AreEqual(truckA, picked.Id, "the other truck");
            _selection.SetSelection(picked);
            yield return null;
            Assert.AreEqual(truckA, _panel.ShownEquipmentId, "follows the selection");

            // A vein replaces the equipment window, and the other way round.
            OreVeinView veinView = GameObject.Find("TestMine/OreVeins/Vein_TestB").GetComponent<OreVeinView>();
            veinView.Link();
            _selection.SetSelection(veinView.GetComponent<SelectableObject>());
            yield return null;
            Assert.IsTrue(_veinPanel.IsOpen);
            Assert.IsFalse(_panel.IsOpen, "only one window");
            _selection.SetSelection(viewA.Selectable);
            yield return null;
            Assert.IsTrue(_panel.IsOpen);
            Assert.IsFalse(_veinPanel.IsOpen);

            _panel.CloseButton.onClick.Invoke();
            yield return null;
            Assert.IsFalse(_panel.IsOpen, "X closes it");
            Assert.IsNull(_selection.Current);
        }

        [UnityTest]
        public IEnumerator Excavator_CanBeSelectedToo_AndShowsItsVein()
        {
            Assert.AreEqual(BuyResult.Success, VehicleSystem.Current.Purchase.TryBuy("equipment.excavator_basic", out GameId ex));
            yield return null;
            yield return null;
            Assert.IsTrue(_spawner.TryGetView(ex, out EquipmentView view));
            Assert.IsTrue(Tap(view, out SelectableObject picked));
            Assert.AreEqual(ex, picked.Id);
            _selection.SetSelection(picked);
            yield return null;
            Assert.AreEqual("Excavator", _panel.KindText.text);
            Assert.AreEqual("Work", _panel.LoadLabel.text);
            Assert.AreEqual("None", _panel.LoadText.text);
            GameId veinB = MiningSystem.Current.Veins.FindBySite("test_b");
            Assert.AreEqual(EquipmentJobResult.Success, WorkerSystem.Current.EquipmentJobs.TrySend(veinB, ex));
            yield return null;
            Assert.AreEqual("Test Vein B", _panel.LoadText.text, "the vein it is sent to");
        }
    }
}
