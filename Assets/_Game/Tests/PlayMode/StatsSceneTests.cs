using System.Collections;
using GoldMineFrontier.Core;
using GoldMineFrontier.Economy;
using GoldMineFrontier.Logistics;
using GoldMineFrontier.Mining;
using GoldMineFrontier.Processing;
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
    /// STEP 088 in the real scene — the statistics system runs, real stock and money changes reach it with their reasons, midnight turns
    /// today into yesterday after the wages, the Stats button opens the window, and a switched-off crusher shows as the red bottleneck.
    /// (통계 장면 통합: 실제 알림 집계, 자정, Stats 창, 병목 빨간 표시)
    /// </summary>
    public class StatsSceneTests
    {
        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            yield return SceneManager.LoadSceneAsync("TestMine", LoadSceneMode.Single);
            yield return null;
            ResetGame();
            LogisticsSystem.Current.Requests.SetAutoEnabled(false);
            GameTimeSystem.Current.Pause(); // minutes and midnights only when a test sends them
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
            ResetGame();
        }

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
            StatsSystem.Current?.Book?.ResetToNewGame();
            StatsSystem.Current?.Bottlenecks.Clear();
        }

        [UnityTest]
        public IEnumerator RealChanges_AreCounted_AndMidnightMakesYesterday()
        {
            StatsSystem stats = StatsSystem.Current;
            Assert.IsNotNull(stats, "statistics run in the scene");
            InventorySystem inventory = InventorySystem.Current;
            GameId oreStore = inventory.FindStorageFor(ResourceType.RawOre);
            GameId vault = inventory.FindStorageFor(ResourceType.Gold);

            Assert.AreEqual(InventoryResult.Success,
                inventory.Inventory.TryAdd(inventory.NewTransactionId(), oreStore, ResourceType.RawOre, 3_000, MiningProduction.Reason));
            Assert.AreEqual(InventoryResult.Success,
                inventory.Inventory.TryAdd(inventory.NewTransactionId(), vault, ResourceType.Gold, 100_000, GoldPlantWork.Reason));
            Assert.AreEqual(GoldSaleResult.Success, EconomySystem.Current.GoldSale.TrySell(inventory.NewTransactionId(), 100_000, out long sold));
            Assert.AreEqual(2_500, sold, "100 g x $25 (STEP 132)");
            WorkerSystem workers = WorkerSystem.Current;
            Assert.AreEqual(HireResult.Success, workers.Hiring.TryHire(workers.Market.Candidates[0].Id, out _));
            yield return null;

            DailyStats today = stats.Book.Today;
            Assert.AreEqual(3_000, today.minedKg);
            Assert.AreEqual(100_000, today.goldMg);
            Assert.AreEqual(2_500, today.revenue);
            Assert.Greater(today.investment, 0, "the hiring fee is investment");
            Assert.AreEqual(0, today.costs);

            int day = GameTimeSystem.Current.Clock.Day;
            GameBootstrap.Instance.Events.Publish(new GameDayStartedEvent(day + 1, 0));
            yield return null;
            DailyStats yesterday = stats.Book.Yesterday;
            Assert.IsNotNull(yesterday);
            Assert.AreEqual(day, yesterday.day);
            Assert.AreEqual(3_000, yesterday.minedKg);
            Assert.Greater(yesterday.costs, 0, "the night's wage and building costs belong to the day that ended");
            Assert.AreEqual(2_500 - yesterday.costs, yesterday.NetProfit);
            Assert.AreEqual(day + 1, stats.Book.Today.day);
            Assert.AreEqual(0, stats.Book.Today.costs);
        }

        [UnityTest]
        public IEnumerator StatsButton_OpensTheWindow_AndAnOffCrusherIsTheRedBottleneck()
        {
            StatsPanel panel = Object.FindAnyObjectByType<StatsPanel>();
            Assert.IsNotNull(panel, "window script on the HUD");
            Assert.IsFalse(panel.IsOpen);
            Assert.IsTrue(panel.OpenButton.gameObject.activeInHierarchy, "Stats button on screen");

            ProcessingSystem.Current.Crusher.SetOn(false);
            for (int i = 0; i < BottleneckTracker.MinMinutes; i++)
            {
                GameBootstrap.Instance.Events.Publish(new GameMinutePassedEvent(100 + i));
            }
            Assert.AreEqual(Bottleneck.CrusherOff, StatsSystem.Current.Bottlenecks.Current(out int minutes));
            Assert.AreEqual(BottleneckTracker.MinMinutes, minutes);

            panel.OpenButton.onClick.Invoke();
            yield return null;
            Assert.IsTrue(panel.IsOpen);
            Assert.IsFalse(panel.OpenButton.gameObject.activeSelf, "the Stats button hides while open");
            GameObject shop = panel.transform.Find("SafeArea/ShopButton").gameObject;
            Assert.IsFalse(shop.activeSelf, "the Shop button hides too");
            StringAssert.Contains("Today (Day " + GameTimeSystem.Current.Clock.Day + ")", panel.TableText.text);
            StringAssert.Contains("<color=" + StatsFormat.Red + ">3. Crushing<indent=30%>Crusher is off</indent></color>", panel.StagesText.text);
            StringAssert.Contains("Bottleneck: Crushing", panel.SummaryText.text);

            panel.CloseButton.onClick.Invoke();
            yield return null;
            Assert.IsFalse(panel.IsOpen);
            Assert.IsTrue(panel.OpenButton.gameObject.activeSelf);
            Assert.IsTrue(shop.activeSelf, "the Shop button comes back");
            ProcessingSystem.Current.Crusher.SetOn(true);
        }
    }
}
