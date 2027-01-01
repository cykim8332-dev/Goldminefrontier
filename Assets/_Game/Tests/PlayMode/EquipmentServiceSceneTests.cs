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
    /// STEP 075 in the real scene (done criterion: running costs and upkeep of the machines count in the business) — a truck that runs
    /// dry on a test drive stops where it is, the drive ends and its operator gets out; Refuel in its window fills it from the fuel
    /// tank building and it is Parked again; a worn machine shows red "Worn"; a broken one is repaired from its window for the missing
    /// share of 20% of its price; tapping the fuel tank opens its window and Buy adds 100 L for $200 (STEP 132).
    /// (연료·수리 장면 통합: 주행 중 연료 없음 → 그 자리 정지·하차, Refuel, Worn 표시, 수리, 연료 탱크 창 구매)
    /// </summary>
    public class EquipmentServiceSceneTests
    {
        private const long Full = 100 * EquipmentFleet.DurabilityScale;

        private EquipmentSpawner _spawner;
        private SelectionController _selection;
        private EquipmentInfoPanel _panel;
        private FuelTankPanel _fuelPanel;
        private EquipmentFleet _fleet;
        private EquipmentService _service;

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            yield return SceneManager.LoadSceneAsync("TestMine", LoadSceneMode.Single);
            yield return null;
            ResetGame();
            _spawner = Object.FindAnyObjectByType<EquipmentSpawner>();
            _selection = Object.FindAnyObjectByType<SelectionController>();
            _panel = Object.FindAnyObjectByType<EquipmentInfoPanel>();
            _fuelPanel = Object.FindAnyObjectByType<FuelTankPanel>();
            Assert.IsNotNull(_fuelPanel, "the fuel tank window in the HUD");
            _fleet = VehicleSystem.Current.Fleet;
            _service = VehicleSystem.Current.Service;
            Assert.IsNotNull(_service);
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
            InventorySystem.Current?.Inventory?.ResetToNewGame();
            VehicleSystem.Current?.Service?.Reset();
            WorkerSystem.Current?.EquipmentJobs?.ResetToVeins();
            WorkerSystem.Current?.TruckDrives?.Reset();
            EconomySystem.Current?.Wallet?.ResetToNewGame();
        }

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
        public IEnumerator DryTruck_StopsWhereItIs_ThenRefuelAndRepairFromItsWindow()
        {
            Assert.AreEqual(BuyResult.Success, VehicleSystem.Current.Purchase.TryBuy("equipment.dump_truck_basic", out GameId truck));
            WorkerSystem workers = WorkerSystem.Current;
            Assert.AreEqual(HireResult.Success, workers.Hiring.TryHire(workers.Market.Candidates[0].Id, out GameId op));
            yield return null;
            yield return null;
            Assert.IsTrue(_spawner.TryGetView(truck, out EquipmentView view));
            Assert.AreEqual(OperatorResult.Success, workers.Operators.TryAssign(truck, op));
            Assert.AreEqual(TestDriveResult.Success, workers.TruckDrives.TryStart(truck));
            yield return WaitFor(() => Machine(truck).WorkState == EquipmentWorkState.Moving, 60f);
            Assert.AreEqual(EquipmentWorkState.Moving, Machine(truck).WorkState, "on its way");

            // Wait until it is well away from its parking spot (there it would refuel by itself), then leave about one minute of fuel.
            Vector3 home = view.transform.position;
            yield return WaitFor(() => Vector3.Distance(home, view.transform.position) > 4f, 30f);
            Assert.Greater(Vector3.Distance(home, view.transform.position), 4f, "left the parking spot");
            EquipmentState machine = Machine(truck);
            long drain = _fleet.FuelMilliliters(truck) - 150;
            Assert.AreEqual(InventoryResult.Success, InventorySystem.Current.Inventory.TryRemove(InventorySystem.Current.NewTransactionId(),
                machine.TankStorageId, ResourceType.Fuel, drain, "test.drain"));
            yield return WaitFor(() => machine.WorkState == EquipmentWorkState.OutOfFuel, 20f);
            Assert.AreEqual(EquipmentWorkState.OutOfFuel, machine.WorkState, "ran dry");
            Assert.AreEqual(0, _fleet.FuelMilliliters(truck));
            yield return null;
            yield return null;
            Assert.IsFalse(workers.TruckDrives.IsDriving(truck), "the test drive ended");
            StringAssert.Contains("fuel", workers.TruckDrives.LastProblem(truck));
            Assert.IsFalse(workers.Operators.OperatorOf(truck).IsValid, "the operator got out");
            Vector3 stoppedAt = view.transform.position;
            yield return new WaitForSeconds(0.5f);
            Assert.Less(Vector3.Distance(stoppedAt, view.transform.position), 0.3f, "it stays where it stopped");

            // Refuel from its window.
            _selection.SetSelection(view.Selectable);
            yield return null;
            Assert.IsTrue(_panel.IsOpen);
            Assert.AreEqual("Out of fuel", _panel.StatusText.text);
            Assert.AreEqual("Refuel", _panel.RefuelText.text);
            Assert.IsTrue(_panel.RefuelButton.interactable);
            long stock = _service.FuelInStock();
            _panel.RefuelButton.onClick.Invoke();
            Assert.IsNull(_panel.LastMessage);
            Assert.AreEqual(160_000, _fleet.FuelMilliliters(truck), "filled up");
            Assert.AreEqual(stock - 160_000, _service.FuelInStock(), "taken from the fuel tank building");
            Assert.AreEqual(EquipmentWorkState.Parked, machine.WorkState, "it can work again");
            yield return null;
            Assert.AreEqual("Tank full", _panel.RefuelText.text);
            Assert.IsFalse(_panel.RefuelButton.interactable);

            // Worn, then broken and repaired from its window.
            _fleet.TryChangeDurability(truck, 25 * EquipmentFleet.DurabilityScale - machine.DurabilityFine);
            yield return null;
            Assert.AreEqual("25 / 100 Worn", _panel.DurabilityText.text, "below 30: red warning");
            Assert.AreEqual(EquipmentWorkState.Parked, machine.WorkState);
            Assert.AreEqual(EquipmentResult.Success, _fleet.TryChangeState(truck, EquipmentWorkState.Broken));
            yield return null;
            Assert.AreEqual("Broken", _panel.StatusText.text);
            Assert.AreEqual(450, _service.RepairCost(truck), "75% of $600");
            Assert.AreEqual("Repair $450", _panel.RepairText.text);
            long money = EconomySystem.Current.Wallet.Balance;
            _panel.RepairButton.onClick.Invoke();
            Assert.IsNull(_panel.LastMessage);
            Assert.AreEqual(money - 450, EconomySystem.Current.Wallet.Balance, "paid once");
            Assert.AreEqual(Full, machine.DurabilityFine);
            Assert.AreEqual(EquipmentWorkState.Parked, machine.WorkState, "repaired: it can work again");
            yield return null;
            Assert.AreEqual("Repair", _panel.RepairText.text);
            Assert.IsFalse(_panel.RepairButton.interactable, "nothing to repair");
        }

        [UnityTest]
        public IEnumerator TappingTheFuelTank_OpensItsWindow_AndBuyAdds100LitresFor200()
        {
            Assert.IsNotNull(_fuelPanel.FuelTank, "the fuel tank building is linked");
            Assert.AreEqual(EntityKind.Building, _fuelPanel.FuelTank.Kind);
            Assert.IsNotNull(_fuelPanel.FuelTank.GetComponentInChildren<Collider>(), "it can be tapped");
            _selection.SetSelection(_fuelPanel.FuelTank);
            yield return null;
            Assert.IsTrue(_fuelPanel.IsOpen);
            Assert.IsFalse(_panel.IsOpen, "only one window");
            Assert.AreEqual("500.0 / 2,000.0 L", _fuelPanel.StockText.text);
            Assert.AreEqual("$2.00 / L", _fuelPanel.PriceText.text);
            Assert.AreEqual("Buy 100 L ($200)", _fuelPanel.BuyText.text);
            long money = EconomySystem.Current.Wallet.Balance;
            _fuelPanel.BuyButton.onClick.Invoke();
            Assert.IsNull(_fuelPanel.LastMessage);
            Assert.AreEqual(money - 200, EconomySystem.Current.Wallet.Balance);
            yield return null;
            Assert.AreEqual("600.0 / 2,000.0 L", _fuelPanel.StockText.text);
            _selection.SetSelection(null);
            yield return null;
            Assert.IsFalse(_fuelPanel.IsOpen);
        }
    }
}
