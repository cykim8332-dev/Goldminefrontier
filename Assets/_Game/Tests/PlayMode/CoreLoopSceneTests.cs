using System.Collections;
using GoldMineFrontier.Core;
using GoldMineFrontier.Economy;
using GoldMineFrontier.Logistics;
using GoldMineFrontier.Mining;
using GoldMineFrontier.Processing;
using GoldMineFrontier.Stats;
using GoldMineFrontier.Vehicles;
using GoldMineFrontier.Workers;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GoldMineFrontier.Tests.PlayMode
{
    /// <summary>
    /// STEP 089 core loop from hiring to the gold sale in the real scene, with nobody touching anything after the set-up: two workers,
    /// an excavator on vein B and a truck on Auto haul. The ore storage starts with 9 t of vein B grade ore so the first load leaves
    /// within minutes; the excavator digs the rest. Checks that ore and gold are never lost or made up, that the statistics match the
    /// real stock and wallet, and that midnight bills the wages and costs once.
    /// (핵심 경영 루프 통합: 채용 → 채굴 → 운송 → 쇄석 → 금 가공 → 판매, 총량·통계·자정 확인)
    /// </summary>
    public class CoreLoopSceneTests
    {
        private const long StartOreKg = 9_000;
        private const long GoldPerKgMg = 9; // vein B: 9 g/t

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
        public IEnumerator HireToSale_RunsByItself_NothingLost_StatsMatch()
        {
            InventorySystem inventory = InventorySystem.Current;
            GameId store = LogisticsSystem.Current.SourceStorageId;
            Assert.IsTrue(OreBatch.TryCreate(inventory.NewBatchId(), StartOreKg, StartOreKg * GoldPerKgMg, GameId.None, out OreBatch batch));
            Assert.AreEqual(InventoryResult.Success, inventory.Inventory.TryAddOre(inventory.NewTransactionId(), store, ResourceType.RawOre, batch, "test ore"));
            long startMoney = EconomySystem.Current.Wallet.Balance;

            yield return MineSetup.ExcavatorAt(MineSetup.VeinB);
            yield return MineSetup.HaulingTruck();
            StatsBook stats = StatsSystem.Current.Book;
            Assert.AreEqual(startMoney - EconomySystem.Current.Wallet.Balance, stats.Today.investment, "two hires and two machines are investment");

            GameTimeSystem.Current.SetSpeed(3f);
            GameTimeSystem.Current.Resume();
            GoldPlantWork plant = ProcessingSystem.Current.GoldPlant;
            float end = Time.realtimeSinceStartup + 240f;
            while (Time.realtimeSinceStartup < end && !(stats.Today.processedKg >= 10_000 && MineSetup.CrushedOreEverywhere() == 0))
            {
                yield return null;
            }
            GameTimeSystem.Current.Pause();

            DailyStats t = stats.Today;
            Assert.Greater(t.minedKg, 1_000, "the excavator dug ore (the first load needs at least 1 t more)");
            Assert.AreEqual(10_000, t.hauledKg, "one full truck load reached the crusher");
            Assert.AreEqual(10_000, t.crushedKg);
            Assert.AreEqual(10_000, t.processedKg, "the plant took all of it");
            Assert.AreEqual(StartOreKg + t.minedKg, MineSetup.RawOreEverywhere() + MineSetup.CrushedOreEverywhere() + t.processedKg,
                "every kilogram is somewhere: storage, truck, hopper, crusher output or processed");
            Assert.AreEqual(t.goldMg, MineSetup.VaultGold(), "gold made = gold in the vault");
            Assert.AreEqual(plant.GoldMade, t.goldMg);
            Assert.AreEqual(76_500, t.goldMg, 500, "about 10 t × 9 g/t × 85 %");
            Assert.Greater(t.RunningPercent, 0);
            Assert.AreEqual(1, t.MinerCount, "the excavator driver dug");

            long gold = MineSetup.VaultGold();
            long sellable = EconomySystem.Current.GoldSale.SellableMilligrams(gold);
            long before = EconomySystem.Current.Wallet.Balance;
            Assert.AreEqual(GoldSaleResult.Success, EconomySystem.Current.GoldSale.TrySell(inventory.NewTransactionId(), sellable, out long dollars));
            Assert.AreEqual(sellable * 25 / 1000, dollars, "$25 a gram (STEP 132)");
            Assert.AreEqual(before + dollars, EconomySystem.Current.Wallet.Balance);
            Assert.AreEqual(dollars, t.revenue);
            Assert.AreEqual(t.revenue - t.costs, t.NetProfit);

            long beforeMidnight = EconomySystem.Current.Wallet.Balance;
            long costsBefore = t.costs;
            int day = GameTimeSystem.Current.Clock.Day;
            GameBootstrap.Instance.Events.Publish(new GameDayStartedEvent(day + 1, 0));
            yield return null;
            DailyStats y = stats.Yesterday;
            Assert.AreSame(t, y, "today became yesterday");
            Assert.AreEqual(beforeMidnight - EconomySystem.Current.Wallet.Balance, y.costs - costsBefore,
                "the night's wages and operating costs are the money that left at midnight");
            Assert.Greater(y.costs - costsBefore, 135, "two wages plus $135 of equipment ($70) and buildings ($65)");
            GameBootstrap.Instance.Events.Publish(new GameDayStartedEvent(day + 1, 0));
            yield return null;
            Assert.AreEqual(0, stats.Today.costs, "the same midnight twice bills nothing");
        }

        // STEP 089 fix: a driver picked for a parked truck before Auto haul is switched on stays aboard (before, the truck "drove
        // home" to where it already stood and the driver got out at once, leaving the truck waiting for an operator for good).
        [UnityTest]
        public IEnumerator TruckDriverPickedBeforeAutoHaul_StaysAboard()
        {
            Assert.AreEqual(BuyResult.Success, VehicleSystem.Current.Purchase.TryBuy(MineSetup.Truck, out GameId truck));
            GameId driver = MineSetup.Hire(true);
            yield return null;
            EquipmentOperators operators = WorkerSystem.Current.Operators;
            Assert.AreEqual(OperatorResult.Success, operators.TryAssign(truck, driver));

            GameTimeSystem.Current.SetSpeed(3f);
            GameTimeSystem.Current.Resume();
            float end = Time.realtimeSinceStartup + 60f;
            while (Time.realtimeSinceStartup < end && !operators.IsDriven(truck))
            {
                yield return null;
            }
            Assert.IsTrue(operators.IsDriven(truck), "the driver reached the truck");
            yield return new WaitForSecondsRealtime(5f);
            Assert.IsTrue(VehicleSystem.Current.Fleet.TryGet(truck, out EquipmentState state));
            Assert.AreEqual(driver, state.OperatorId, "the driver is still the truck's operator");
            Assert.IsTrue(operators.IsDriven(truck), "and still at the wheel");

            Assert.IsTrue(WorkerSystem.Current.TruckHauling.TrySetAuto(truck, true));
            yield return new WaitForSecondsRealtime(1f);
            GameTimeSystem.Current.Pause();
            Assert.AreEqual(HaulState.WaitingForWork, WorkerSystem.Current.TruckHauling.StateOf(truck), "ready for the next request");
            Assert.IsTrue(operators.IsDriven(truck));
        }
    }
}
