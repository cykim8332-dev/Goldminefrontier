using System.Collections;
using GoldMineFrontier.Core;
using GoldMineFrontier.Economy;
using GoldMineFrontier.Vehicles;
using GoldMineFrontier.Workers;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GoldMineFrontier.Tests.PlayMode
{
    /// <summary>
    /// STEP 089 (developer decision): an excavator at work with 20 % fuel or less drives home by itself, fills up at its parking spot
    /// from the fuel tank building and drives back to its vein — keeping its job and its operator, without fuel made up.
    /// (굴착기 자동 주유: 연료 20% 이하 → 차고에서 주유 → 광맥 복귀)
    /// </summary>
    public class RefuelTripSceneTests
    {
        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            yield return SceneManager.LoadSceneAsync("TestMine", LoadSceneMode.Single);
            yield return null;
            MineSetup.ResetGame();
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
            MineSetup.ResetGame();
        }

        [UnityTest]
        public IEnumerator LowFuel_DrivesHome_FillsUp_AndGoesBackToTheVein()
        {
            VehicleSystem vehicles = VehicleSystem.Current;
            EquipmentFleet fleet = vehicles.Fleet;
            EquipmentService service = vehicles.Service;
            Inventory stock = InventorySystem.Current.Inventory;
            var controller = Object.FindAnyObjectByType<EquipmentWorkController>();
            Assert.IsNotNull(controller);
            while (service.FuelInStock() < 250_000 && service.TryBuyFuel() == ServiceResult.Success)
            {
            }
            Assert.GreaterOrEqual(service.FuelInStock(), 200_000, "the fuel tank building has fuel");

            GameId vein = MineSetup.VeinB;
            yield return MineSetup.ExcavatorAt(vein);
            GameId machine = fleet.EquipmentIds[0];
            GameTimeSystem.Current.SetSpeed(3f);
            GameTimeSystem.Current.Resume();
            yield return WaitFor(() => fleet.TryGet(machine, out EquipmentState s) && s.WorkState == EquipmentWorkState.Working, 60f);
            Assert.IsTrue(fleet.TryGet(machine, out EquipmentState state));
            Assert.AreEqual(EquipmentWorkState.Working, state.WorkState, "digging at the vein");
            GameId driver = state.OperatorId;

            // Down to 20 % (the test takes the fuel out through the central inventory).
            long capacity = fleet.FuelCapacityMilliliters(machine);
            long target = capacity * EquipmentWorkController.RefuelBelowPercent / 100;
            Assert.AreEqual(InventoryResult.Success, stock.TryRemove(InventorySystem.Current.NewTransactionId(), state.TankStorageId,
                ResourceType.Fuel, fleet.FuelMilliliters(machine) - target, "test drain"));
            long fuelBefore = service.FuelInStock() + fleet.FuelMilliliters(machine);

            yield return WaitFor(() => controller.IsOnRefuelTrip(machine), 10f);
            Assert.IsTrue(controller.IsOnRefuelTrip(machine), "it sets off home to refuel");
            Assert.AreEqual(vein, WorkerSystem.Current.EquipmentJobs.FindVeinOf(machine), "it keeps its vein job");

            yield return WaitFor(() => !controller.IsOnRefuelTrip(machine)
                && fleet.TryGet(machine, out EquipmentState s) && s.WorkState == EquipmentWorkState.Working, 150f);
            GameTimeSystem.Current.Pause();
            Assert.IsFalse(controller.IsOnRefuelTrip(machine), "the trip is over");
            Assert.AreEqual(EquipmentWorkState.Working, state.WorkState, "back at work at the vein");
            Assert.AreEqual(vein, WorkerSystem.Current.EquipmentJobs.FindVeinOf(machine));
            Assert.AreEqual(driver, state.OperatorId, "the same operator is still aboard");
            Assert.Greater(fleet.FuelMilliliters(machine), capacity * 90 / 100, "the tank was filled up");
            Assert.LessOrEqual(service.FuelInStock() + fleet.FuelMilliliters(machine), fuelBefore,
                "the fuel came out of the fuel tank building (none made up)");
        }

        private static IEnumerator WaitFor(System.Func<bool> done, float seconds)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < end && !done())
            {
                yield return null;
            }
        }
    }
}
