using System.Collections;
using System.Collections.Generic;
using GoldMineFrontier.Core;
using GoldMineFrontier.Economy;
using GoldMineFrontier.Logistics;
using GoldMineFrontier.Mining;
using GoldMineFrontier.Processing;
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
    /// STEP 087 in the real scene — the cost sources are registered (buildings $65 a day from the building list since STEP 090, upkeep of the bought machines,
    /// power from the crusher and gold plant), midnight pays the wages first and then the costs through the central wallet, each day
    /// once, and the notice shows the bill. (운영비 장면 통합: 비용 출처, 자정 급여 → 비용 순서, 하루 한 번, 알림)
    /// </summary>
    public class OperatingCostsSceneTests
    {
        private readonly List<string> _reasons = new List<string>();
        private EventBus _events;

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            yield return SceneManager.LoadSceneAsync("TestMine", LoadSceneMode.Single);
            yield return null;
            ResetGame();
            LogisticsSystem.Current.Requests.SetAutoEnabled(false);
            GameTimeSystem.Current.Pause(); // midnights only when a test sends them
            _reasons.Clear();
            _events = GameBootstrap.Instance.Events;
            _events.Subscribe<MoneyChangedEvent>(OnMoney);
            yield return null;
        }

        [TearDown]
        public void TearDown()
        {
            _events?.Unsubscribe<MoneyChangedEvent>(OnMoney);
            _events = null;
            if (GameTimeSystem.Current != null)
            {
                GameTimeSystem.Current.SetSpeed(1f);
                GameTimeSystem.Current.Resume();
            }
            ResetGame();
        }

        private void OnMoney(MoneyChangedEvent e) => _reasons.Add(e.Reason);

        private static void ResetGame()
        {
            InventorySystem.Current?.Inventory?.ResetToNewGame();
            ProcessingSystem.Current?.Crusher?.ResetToNewGame();
            ProcessingSystem.Current?.GoldPlant?.ResetToNewGame();
            ProcessingSystem.Current?.Power?.ResetToNewGame();
            LogisticsSystem.Current?.Requests?.ResetToNewGame();
            LogisticsSystem.Current?.Hauls?.ResetToNewGame();
            MiningSystem.Current?.Veins.ResetToNewGame();
            WorkerSystem.Current?.Jobs?.ResetToVeins();
            WorkerSystem.Current?.Roster.ResetToNewGame();
            WorkerSystem.Current?.Market.ResetToNewGame();
            WorkerSystem.Current?.Payroll?.ResetToNewGame();
            WorkerSystem.Current?.Activities?.ResetToRoster();
            VehicleSystem.Current?.Fleet?.ResetToNewGame();
            WorkerSystem.Current?.EquipmentJobs?.ResetToVeins();
            WorkerSystem.Current?.TruckDrives?.Reset();
            WorkerSystem.Current?.TruckHauling?.Reset();
            WorkerSystem.Current?.Traffic?.Reset();
            EconomySystem.Current?.Wallet?.ResetToNewGame();
            EconomySystem.Current?.OperatingCosts?.ResetToNewGame();
        }

        private static OperatingCosts Costs => EconomySystem.Current.OperatingCosts;
        private static Wallet Wallet => EconomySystem.Current.Wallet;

        [Test]
        public void CostSources_AreRegistered_WithTheCardValues()
        {
            Assert.IsNotNull(Costs, "the ledger runs");
            Assert.IsNotNull(Object.FindAnyObjectByType<OperatingCostBilling>(), "midnight billing in the scene");
            Assert.IsNotNull(Object.FindAnyObjectByType<OperatingCostsNotice>(), "notice in the HUD");
            Assert.AreEqual(3, Costs.SourceCount, "buildings, equipment upkeep, power");
            Assert.AreEqual(65, InventorySystem.Current.BuildingCosts.CostPerDay, "crusher $20 + vault $10 + ore storage $10 + fuel tank $5 + gold plant $15 + guard post $5 (STEP 090)");
            Assert.AreEqual(0, VehicleSystem.Current.Upkeep.CostPerDay, "no machines yet");
            Assert.AreEqual(BuyResult.Success, VehicleSystem.Current.Purchase.TryBuy("equipment.excavator_basic", out _));
            Assert.AreEqual(BuyResult.Success, VehicleSystem.Current.Purchase.TryBuy("equipment.dump_truck_basic", out _));
            Assert.AreEqual(250, VehicleSystem.Current.Upkeep.CostPerDay, "excavator $150 + truck $100 (STEP 132)");
            Assert.AreEqual(2, ProcessingSystem.Current.Power.CrushDollarsPerTonne);
            Assert.AreEqual(3, ProcessingSystem.Current.Power.PlantDollarsPerTonne);
        }

        [UnityTest]
        public IEnumerator Midnight_PaysWagesFirst_ThenTheCosts_Once_AndShowsTheNotice()
        {
            WorkerSystem workers = WorkerSystem.Current;
            Assert.AreEqual(HireResult.Success, workers.Hiring.TryHire(workers.Market.Candidates[0].Id, out _));
            Assert.AreEqual(BuyResult.Success, VehicleSystem.Current.Purchase.TryBuy("equipment.dump_truck_basic", out _));
            ProcessingSystem.Current.Power.AddCrushed(10_000); // $20
            yield return null;
            _reasons.Clear();
            long before = Wallet.Balance;
            int today = GameTimeSystem.Current.Clock.Day;

            _events.Publish(new GameDayStartedEvent(today + 1, 0));
            yield return null;
            int wage = _reasons.IndexOf("wage.daily");
            int upkeep = _reasons.IndexOf("cost.equipment");
            Assert.GreaterOrEqual(wage, 0, "the worker was paid");
            Assert.Greater(upkeep, wage, "wages first, then costs");
            CollectionAssert.IsSubsetOf(new[] { "cost.building", "cost.power" }, _reasons);
            Assert.AreEqual(today, Costs.PaidThroughDay);
            Assert.AreEqual(0, Costs.Owed);
            long wages = before - Wallet.Balance - (100 + 65 + 20);
            Assert.Greater(wages, 0, "money left = wages + $185 of costs");

            OperatingCostsNotice notice = Object.FindAnyObjectByType<OperatingCostsNotice>();
            Assert.IsTrue(notice.IsShowing);
            Assert.AreEqual("Daily costs: -$185 (equipment $100, buildings $65, power $20)", notice.Text.text);

            long after = Wallet.Balance;
            _events.Publish(new GameDayStartedEvent(today + 1, 0));
            yield return null;
            Assert.AreEqual(after, Wallet.Balance, "the same midnight twice bills nothing");
        }
    }
}
