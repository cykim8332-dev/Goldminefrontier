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
    /// STEP 076 in the real scene (done criterion: a transport job from the mine to the processing facility can be made) — the logistics
    /// system starts after the workers, the crusher has an empty 20 t hopper that the top bar leaves out, raw ore in the ore storage makes
    /// one-truck-load requests by itself (up to the hopper's room), and the crusher window lists them with priority and Cancel buttons and
    /// switches automatic requests.
    /// (운송 요청 장면 통합: 물류 시스템, 쇄석기 투입구, 자동 요청, 쇄석기 창의 목록·우선순위·취소·자동 켜기/끄기)
    /// </summary>
    public class CrusherPanelSceneTests
    {
        private const long Ton = 1_000;

        private LogisticsSystem _logistics;
        private Inventory _inventory;
        private SelectionController _selection;
        private CrusherPanel _panel;

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            yield return SceneManager.LoadSceneAsync("TestMine", LoadSceneMode.Single);
            yield return null;
            GameTimeSystem.Current.Pause(); // the test drives the planner minute by minute
            ResetGame();
            _logistics = LogisticsSystem.Current;
            Assert.IsNotNull(_logistics, "the logistics system runs in TestMine");
            _inventory = InventorySystem.Current.Inventory;
            _selection = Object.FindAnyObjectByType<SelectionController>();
            _panel = Object.FindAnyObjectByType<CrusherPanel>();
            Assert.IsNotNull(_panel, "the crusher window in the HUD");
            yield return null;
        }

        [TearDown]
        public void TearDown()
        {
            Object.FindAnyObjectByType<SelectionController>()?.SetSelection(null);
            ResetGame();
            GameTimeSystem.Current?.Resume();
        }

        private static void ResetGame()
        {
            MiningSystem.Current?.Veins.ResetToNewGame();
            WorkerSystem.Current?.Jobs?.ResetToVeins();
            VehicleSystem.Current?.Fleet?.ResetToNewGame();
            InventorySystem.Current?.Inventory?.ResetToNewGame();
            ProcessingSystem.Current?.Crusher?.SetOn(false); // STEP 083: these tests check the hopper without the crusher taking ore
            LogisticsSystem.Current?.Requests?.ResetToNewGame();
        }

        [Test]
        public void LogisticsSystem_HasTheCrusherHopper_LeftOutOfTheTopBar()
        {
            Assert.AreSame(GameBootstrap.Instance.transform, _logistics.transform.parent, "child of GameBootstrap");
            Assert.Greater(_logistics.InitOrder, WorkerSystem.Current.InitOrder, "starts after the workers");
            GameId hopper = _logistics.HopperStorageId;
            Assert.IsTrue(hopper.IsValid);
            Assert.AreEqual("쇄석기", _inventory.GetName(hopper));
            Assert.AreEqual(20 * Ton, _inventory.GetCapacity(hopper, ResourceType.RawOre));
            Assert.AreEqual(0, _inventory.GetAmount(hopper, ResourceType.RawOre));
            Assert.AreEqual(InventorySystem.Current.FindStorageFor(ResourceType.RawOre), _logistics.SourceStorageId, "the ore storage (mined ore goes there)");
            Assert.AreEqual("광석 저장소", _inventory.GetName(_logistics.SourceStorageId));
            Assert.AreEqual(10 * Ton, _logistics.Planner.LoadAmount, "one dump truck load");
            Assert.IsTrue(_logistics.IsHopper(hopper));

            HudController hud = Object.FindAnyObjectByType<HudController>();
            hud.Refresh();
            StringAssert.EndsWith("/ 200 t", hud.OreText.text, "the top bar stays at the ore storage size");
        }

        [Test]
        public void OreInStorage_MakesRequests_ShownAndChangedInTheCrusherWindow()
        {
            GameId source = _logistics.SourceStorageId;
            Assert.AreEqual(InventoryResult.Success,
                _inventory.TryAdd(InventorySystem.Current.NewTransactionId(), source, ResourceType.RawOre, 30 * Ton, "test.ore"));
            Assert.IsTrue(_logistics.Planner.PassMinute(400).IsValid);
            Assert.IsTrue(_logistics.Planner.PassMinute(401).IsValid);
            Assert.AreEqual(GameId.None, _logistics.Planner.PassMinute(402), "the 20 t hopper takes two loads");
            Assert.AreEqual(2, _logistics.Requests.Count);
            Assert.AreEqual(30 * Ton, _inventory.GetAmount(source, ResourceType.RawOre), "nothing moves before trucks carry it");

            _selection.SetSelection(_panel.Crusher);
            _panel.Refresh();
            Assert.IsTrue(_panel.IsOpen, "tapping the crusher opens its window");
            Assert.AreEqual("Hopper 0.00 / 20.00 t", _panel.HopperText.text);
            Assert.AreEqual("Auto requests: On", _panel.AutoText.text);
            Assert.AreEqual("Transport requests (2)", _panel.RequestsTitleText.text);
            Assert.IsTrue(_panel.RequestRow(0).activeSelf);
            Assert.IsTrue(_panel.RequestRow(1).activeSelf);
            Assert.IsFalse(_panel.RequestRow(2).activeSelf, "no third request");
            Assert.AreEqual("Raw ore 10.00 t · Ore Storage to Crusher", _panel.RequestText(0).text);
            Assert.AreEqual("Normal", _panel.PriorityText(0).text);

            GameId second = _panel.ShownRequest(1);
            _panel.PriorityButton(1).onClick.Invoke();
            Assert.AreEqual(second, _panel.ShownRequest(0), "High moves it to the top");
            Assert.AreEqual("High", _panel.PriorityText(0).text);

            _panel.CancelButton(0).onClick.Invoke();
            Assert.IsFalse(_logistics.Requests.TryGet(second, out _), "Cancel takes it out");
            Assert.AreEqual("Transport requests (1)", _panel.RequestsTitleText.text);
            Assert.IsFalse(_panel.RequestRow(1).activeSelf);

            _panel.AutoButton.onClick.Invoke();
            Assert.IsFalse(_logistics.Requests.IsAutoEnabled);
            Assert.AreEqual("Auto requests: Off", _panel.AutoText.text);
            Assert.AreEqual(GameId.None, _logistics.Planner.PassMinute(403), "Auto off makes nothing");
            _panel.AutoButton.onClick.Invoke();
            Assert.IsTrue(_logistics.Planner.PassMinute(404).IsValid, "Auto on again refills the list");

            _selection.SetSelection(null);
            _panel.Refresh();
            Assert.IsFalse(_panel.IsOpen);
        }
    }
}
