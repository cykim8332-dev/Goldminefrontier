using System.Collections;
using GoldMineFrontier.Core;
using GoldMineFrontier.Economy;
using GoldMineFrontier.Mining;
using GoldMineFrontier.Stats;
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
    /// STEP 122-B equipment and business windows in the real scene: the shop, stats, equipment and vein windows wear the theme;
    /// the machine window shows fuel, load (trucks only) and durability bars in the rule colours; the vein window shows the
    /// remaining reserve; a new bottleneck gives a notice and a red mark on Stats that goes when Stats opens; a machine running out
    /// of fuel gives a red notice whose tap opens that machine's window; the shop and stats windows bring back only the buttons
    /// they hid.
    /// (장비·경영 화면: 테마, 장비 막대 색, 광맥 남은 양 막대, 병목·연료 알림, 개발용 버튼 복원)
    /// </summary>
    public class ManagementUiSceneTests
    {
        private Transform _safe;
        private UiTheme _theme;
        private ShopPanel _shop;
        private StatsPanel _stats;
        private EquipmentInfoPanel _equipment;
        private VeinInfoPanel _vein;
        private AlertNotice _alert;
        private SelectionController _selection;

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            yield return SceneManager.LoadSceneAsync("TestMine", LoadSceneMode.Single);
            yield return null;
            ResetGame();
            _safe = Object.FindAnyObjectByType<HudController>().transform.Find("SafeArea");
            _theme = _safe.Find("ShopPanel").GetComponent<ThemedImage>().Theme;
            Assert.IsNotNull(_theme, "the shop window uses the theme");
            _shop = Object.FindAnyObjectByType<ShopPanel>();
            _stats = Object.FindAnyObjectByType<StatsPanel>();
            _equipment = Object.FindAnyObjectByType<EquipmentInfoPanel>();
            _vein = Object.FindAnyObjectByType<VeinInfoPanel>();
            _alert = Object.FindAnyObjectByType<AlertNotice>();
            _selection = Object.FindAnyObjectByType<SelectionController>();
            Assert.IsNotNull(_alert, "the alert notice lives on the HUD");
            _alert.Hide();
            _alert.Bottlenecks.Reset();
        }

        [TearDown]
        public void TearDown()
        {
            _shop?.Close();
            _stats?.Close();
            _alert?.Hide();
            StatsSystem.Current?.Bottlenecks?.Clear();
            GameTimeSystem.Current?.Resume();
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
            InventorySystem.Current?.Inventory?.ResetToNewGame();
            VehicleSystem.Current?.Service?.Reset();
            WorkerSystem.Current?.EquipmentJobs?.ResetToVeins();
            WorkerSystem.Current?.TruckDrives?.Reset();
            EconomySystem.Current?.Wallet?.ResetToNewGame();
        }

        private SelectableObject SelectableOf(GameId id)
        {
            foreach (SelectableObject s in Object.FindObjectsByType<SelectableObject>(FindObjectsSortMode.None))
            {
                if (s.Id == id)
                {
                    return s;
                }
            }
            return null;
        }

        private IEnumerator Buy(string definitionId, System.Action<GameId> done)
        {
            Assert.AreEqual(BuyResult.Success, VehicleSystem.Current.Purchase.TryBuy(definitionId, out GameId id));
            yield return null;
            yield return null;
            done(id);
        }

        private static void Drain(EquipmentState machine, long keepMilliliters)
        {
            long fuel = VehicleSystem.Current.Fleet.FuelMilliliters(machine.Id);
            Assert.AreEqual(InventoryResult.Success, InventorySystem.Current.Inventory.TryRemove(InventorySystem.Current.NewTransactionId(),
                machine.TankStorageId, ResourceType.Fuel, fuel - keepMilliliters, "test.drain"));
        }

        [Test]
        public void Windows_WearTheTheme()
        {
            foreach (string name in new[] { "ShopPanel", "StatsPanel", "EquipmentPanel", "VeinPanel" })
            {
                var image = _safe.Find(name).GetComponent<ThemedImage>();
                Assert.IsNotNull(image, name + " has a themed panel");
                Assert.AreSame(_theme, image.Theme, name);
            }
            foreach (ThemedButton buy in _safe.Find("ShopPanel").GetComponentsInChildren<ThemedButton>(true))
            {
                if (buy.name == "BuyButton")
                {
                    Assert.AreEqual(ButtonRole.Primary, buy.Role, "Buy is the yellow button");
                }
            }
            Assert.AreEqual(ButtonRole.Primary, _safe.Find("VeinPanel/ButtonRow/AssignButton").GetComponent<ThemedButton>().Role, "Assign yellow");
            Assert.AreEqual(ButtonRole.Secondary, _safe.Find("VeinPanel/ButtonRow/StopButton").GetComponent<ThemedButton>().Role, "Stop grey");
            Assert.AreEqual(ButtonRole.Primary, _safe.Find("EquipmentPanel/ServiceRow/RefuelButton").GetComponent<ThemedButton>().Role);
            Assert.AreEqual(ButtonRole.Primary, _safe.Find("EquipmentPanel/ServiceRow/RepairButton").GetComponent<ThemedButton>().Role);
        }

        [UnityTest]
        public IEnumerator TruckWindow_ShowsFuelLoadAndDurabilityBars_InTheRuleColours()
        {
            GameId truck = GameId.None;
            yield return Buy("equipment.dump_truck_basic", id => truck = id);
            EquipmentFleet fleet = VehicleSystem.Current.Fleet;
            Assert.IsTrue(fleet.TryGet(truck, out EquipmentState machine));
            _selection.SetSelection(SelectableOf(truck));
            yield return null;
            yield return null;
            Assert.IsTrue(_equipment.IsOpen);
            Assert.AreEqual(1f, _equipment.FuelBar.Fraction, 1e-4f, "a new truck is full");
            Assert.AreEqual(UiColorRole.Money, _equipment.FuelBar.FillColor);
            Assert.IsTrue(_equipment.LoadBar.gameObject.activeInHierarchy, "a truck shows its load");
            Assert.AreEqual(0f, _equipment.LoadBar.Fraction, 1e-4f, "nothing loaded yet");
            Assert.AreEqual(UiColorRole.Money, _equipment.DurabilityBar.FillColor, "new: green");

            GameTimeSystem.Current.Pause(); // a parked truck tops itself up while the clock runs
            long capacity = fleet.FuelCapacityMilliliters(truck);
            Drain(machine, capacity * 30 / 100);
            long fine = EquipmentFleet.FullDurabilityFine(machine.Model) / machine.Model.MaxDurability;
            Assert.AreEqual(EquipmentResult.Success, fleet.TryChangeDurability(truck, -55 * fine));
            yield return null;
            yield return null;
            Assert.AreEqual(0.30f, _equipment.FuelBar.Fraction, 0.01f);
            Assert.AreEqual(UiColorRole.Gold, _equipment.FuelBar.FillColor, "30% fuel: yellow");
            Assert.AreEqual(0.45f, _equipment.DurabilityBar.Fraction, 0.01f);
            Assert.AreEqual(UiColorRole.Gold, _equipment.DurabilityBar.FillColor, "45 durability: yellow");

            Drain(machine, capacity * 10 / 100);
            Assert.AreEqual(EquipmentResult.Success, fleet.TryChangeDurability(truck, -20 * fine));
            yield return null;
            yield return null;
            Assert.AreEqual(UiColorRole.Danger, _equipment.FuelBar.FillColor, "10% fuel: red");
            Assert.AreEqual(UiColorRole.Danger, _equipment.DurabilityBar.FillColor, "25 durability may break down: red");
        }

        [UnityTest]
        public IEnumerator ExcavatorWindow_HasNoLoadBar()
        {
            GameId excavator = GameId.None;
            yield return Buy("equipment.excavator_basic", id => excavator = id);
            _selection.SetSelection(SelectableOf(excavator));
            yield return null;
            yield return null;
            Assert.IsTrue(_equipment.IsOpen);
            Assert.IsFalse(_equipment.LoadBar.gameObject.activeInHierarchy, "an excavator carries nothing");
            Assert.IsTrue(_equipment.FuelBar.gameObject.activeInHierarchy);
        }

        [UnityTest]
        public IEnumerator VeinWindow_ShowsTheRemainingReserve()
        {
            foreach (OreVeinView view in Object.FindObjectsByType<OreVeinView>(FindObjectsSortMode.None))
            {
                view.Link(); // new ids after the reset
            }
            var vein = GameObject.Find("TestMine/OreVeins/Vein_TestA").GetComponent<SelectableObject>();
            _selection.SetSelection(vein);
            yield return null;
            yield return null;
            Assert.IsTrue(_vein.IsOpen);
            Assert.AreEqual(1f, _vein.RemainingBar.Fraction, 1e-4f, "an untouched vein is full");
            Assert.AreEqual(UiColorRole.Accent, _vein.RemainingBar.FillColor);
            var send = _safe.Find("VeinPanel/ExcavatorRow/ActionButton").GetComponent<ThemedButton>();
            Assert.AreEqual(ButtonRole.Primary, send.Role, "Send keeps the theme's yellow, not its old dark green");
        }

        [UnityTest]
        public IEnumerator NewBottleneck_GivesANoticeAndAMark_ThatOpeningStatsClears()
        {
            GameTimeSystem.Current.Pause(); // no live minutes mixed in
            BottleneckTracker tracker = StatsSystem.Current.Bottlenecks;
            tracker.Clear();
            for (int i = 0; i < 20; i++)
            {
                tracker.Add(Bottleneck.Hauling);
            }
            Bottleneck now = tracker.Current(out int _);
            Assert.AreEqual(Bottleneck.Hauling, now);
            _alert.CheckBottleneck(1000);
            yield return null;
            Assert.IsTrue(_alert.IsShowing, "a new bottleneck is told");
            Assert.AreEqual(StatsFormat.AlertText(now), _alert.Text.text);
            Assert.IsTrue(_alert.StatsMark.activeSelf, "Stats gets the red mark");
            Assert.IsFalse(_alert.FuelTarget.IsValid, "a bottleneck notice opens nothing");

            _alert.Hide();
            _alert.CheckBottleneck(1001);
            yield return null;
            Assert.IsFalse(_alert.IsShowing, "the same bottleneck is not told again");

            _stats.Open();
            yield return null;
            yield return null;
            Assert.IsFalse(_alert.Bottlenecks.HasMark, "opening Stats clears the mark");
            Assert.IsFalse(_alert.StatsMark.activeSelf);
        }

        [UnityTest]
        public IEnumerator OutOfFuel_GivesARedNotice_WhoseTapOpensTheMachine()
        {
            GameId truck = GameId.None;
            yield return Buy("equipment.dump_truck_basic", id => truck = id);
            GameBootstrap.Instance.Events.Publish(new EquipmentChangedEvent(truck, EquipmentChange.StateChanged, EquipmentWorkState.OutOfFuel));
            yield return null;
            Assert.IsTrue(_alert.IsShowing, "the notice shows");
            Assert.AreEqual(truck, _alert.FuelTarget);
            StringAssert.Contains("out of fuel", _alert.Text.text);
            Assert.AreEqual(UiColorRole.Danger, _safe.Find("AlertNotice").GetComponent<ThemedImage>().ColorRole, "a red notice");

            _alert.Button.onClick.Invoke();
            yield return null;
            yield return null;
            Assert.IsFalse(_alert.IsShowing, "a tap closes the notice");
            Assert.IsTrue(_equipment.IsOpen, "and opens the machine's window");
            Assert.AreEqual(truck, _selection.Current.Id);
        }

        [UnityTest]
        public IEnumerator ShopAndStats_BringBackOnlyWhatTheyHid()
        {
            GameObject grid = _safe.Find("DevGridButton").gameObject;
            GameObject hire = _safe.Find("HireButton").gameObject;
            bool gridWasShown = grid.activeSelf;
            _shop.Open();
            yield return null;
            Assert.IsFalse(grid.activeSelf, "developer buttons hide under the shop");
            _shop.Close();
            Assert.AreEqual(gridWasShown, grid.activeSelf, "back as it was");
            Assert.IsTrue(hire.activeSelf);

            grid.SetActive(false); // as in a release build
            _stats.Open();
            yield return null;
            _stats.Close();
            Assert.IsFalse(grid.activeSelf, "a button that was off stays off");
            grid.SetActive(gridWasShown);
        }
    }
}
