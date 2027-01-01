using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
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
    /// STEP 089 / STEP 132 balance report (not a pass/fail test: [Explicit], run by name). Each crew starts a new game with the
    /// starting money and runs <see cref="Days"/> whole game days in the real scene at 10x, playing like a careful player: every game
    /// hour it sells the gold in the vault and tops the fuel tank up with fuel packs (paid). Every money change is added up by its
    /// reason, so the table shows the setup cost, the money made and spent per day by kind, the profit per day, the days to pay the
    /// setup back and the lowest cash. Candidates are random (the best one of the wanted kind is picked), so numbers move a little.
    /// (인력·장비 조합 비교표: 조합마다 새 게임에서 게임 며칠을 돌려 투자·하루 수입·종류별 비용·이익·본전 기간·가장 낮은 잔고를 출력)
    /// </summary>
    [Explicit("STEP 132 balance report: slow, prints a table")]
    [Timeout(1_200_000)]
    public class BalanceReportTests
    {
        private const float FastSpeed = 10f;
        private const int DayMinutes = 24 * 60;
        private const int Days = 3;
        private const long FuelKeepMilliliters = 800_000;
        private const string Rookie = "worker.rookie";
        private const string Veteran = "worker.veteran";
        private static readonly StringBuilder Report = new StringBuilder();

        private readonly SortedDictionary<string, long> _money = new SortedDictionary<string, long>();
        private long _lowestCash;
        private long _minedKg;
        private long _hauledKg;
        private long _goldMg;
        private long _lastHour;
        private bool _running;

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            yield return SceneManager.LoadSceneAsync("TestMine", LoadSceneMode.Single);
            yield return null;
            MineSetup.ResetGame();
            _money.Clear();
            _lowestCash = EconomySystem.Current.Wallet.Balance;
            _running = false;
            GameBootstrap.Instance.Events.Subscribe<MoneyChangedEvent>(OnMoney);
            GameBootstrap.Instance.Events.Subscribe<InventoryChangedEvent>(OnStock);
            _minedKg = _hauledKg = _goldMg = 0;
            yield return null;
        }

        [TearDown]
        public void TearDown()
        {
            GameBootstrap.Instance?.Events?.Unsubscribe<MoneyChangedEvent>(OnMoney);
            GameBootstrap.Instance?.Events?.Unsubscribe<InventoryChangedEvent>(OnStock);
            GameBootstrap.Instance?.Events?.Unsubscribe<GameMinutePassedEvent>(OnMinute);
            if (GameTimeSystem.Current != null)
            {
                SetSpeedOptions(new[] { 1f, 2f, 3f });
                GameTimeSystem.Current.SetSpeed(1f);
                GameTimeSystem.Current.Resume();
            }
            MineSetup.ResetGame();
        }

        [UnityTest]
        public IEnumerator A_TruckAndThreeRookies()
        {
            yield return MineSetup.HaulingTruck();
            HireMiner(Rookie, MineSetup.VeinB);
            HireMiner(Rookie, MineSetup.VeinB);
            HireMiner(Rookie, MineSetup.VeinA);
            yield return Run("A truck + 3 rookie miners (2 on B, 1 on A)");
        }

        [UnityTest]
        public IEnumerator B_TruckAndThreeVeterans()
        {
            yield return MineSetup.HaulingTruck();
            HireMiner(Veteran, MineSetup.VeinB);
            HireMiner(Veteran, MineSetup.VeinB);
            HireMiner(Veteran, MineSetup.VeinA);
            yield return Run("B truck + 3 veteran miners (2 on B, 1 on A)");
        }

        [UnityTest]
        public IEnumerator C_ExcavatorAndTruck()
        {
            yield return MineSetup.ExcavatorAt(MineSetup.VeinB);
            yield return MineSetup.HaulingTruck();
            yield return Run("C excavator + truck (vein B)");
        }

        [UnityTest]
        public IEnumerator D_ExcavatorTruckAndThreeMiners()
        {
            yield return MineSetup.ExcavatorAt(MineSetup.VeinB);
            yield return MineSetup.HaulingTruck();
            HireMiner(null, MineSetup.VeinA);
            HireMiner(null, MineSetup.VeinA);
            HireMiner(null, MineSetup.VeinA);
            yield return Run("D excavator (B) + truck + 3 best miners (A)");
        }

        [UnityTest]
        public IEnumerator E_TwoExcavatorsTwoTrucks()
        {
            Assert.AreEqual(MoneyResult.Success, EconomySystem.Current.TryEarn(10_000, "dev.balance_report", out _));
            yield return MineSetup.ExcavatorAt(MineSetup.VeinB);
            yield return MineSetup.ExcavatorAt(MineSetup.VeinA);
            yield return MineSetup.HaulingTruck();
            yield return MineSetup.HaulingTruck();
            yield return Run("E 2 excavators (B + A) + 2 trucks (+$10,000 test money)");
        }

        [UnityTest]
        public IEnumerator F_ExcavatorAndTruckFromZeroCash()
        {
            yield return MineSetup.ExcavatorAt(MineSetup.VeinB);
            yield return MineSetup.HaulingTruck();
            long left = EconomySystem.Current.Wallet.Balance;
            Assert.AreEqual(MoneyResult.Success, EconomySystem.Current.TrySpend(left, "dev.balance_report", out _));
            yield return Run("F excavator + truck, all cash gone at the start ($" + left + " taken)");
        }

        [Test]
        public void Z_PrintReport()
        {
            Debug.Log("[Balance] STEP 132 crew comparison\n" + Report);
            TestContext.WriteLine(Report.ToString());
        }

        /// <summary>Hires the strongest candidate of <paramref name="typeId"/> (any kind when null; asking for new lists until one
        /// shows up) and sends it to dig <paramref name="vein"/> by hand.</summary>
        private static void HireMiner(string typeId, GameId vein)
        {
            WorkerSystem workers = WorkerSystem.Current;
            for (int tries = 0; tries < 500; tries++)
            {
                WorkerCandidate best = null;
                foreach (WorkerCandidate c in workers.Market.Candidates)
                {
                    if (c.Type != null && (typeId == null || c.Type.DefinitionId == typeId) && (best == null || c.Stats.Strength > best.Stats.Strength))
                    {
                        best = c;
                    }
                }
                if (best != null)
                {
                    Assert.AreEqual(HireResult.Success, workers.Hiring.TryHire(best.Id, out GameId worker));
                    Assert.AreEqual(AssignResult.Success, workers.Jobs.TryAssign(worker, vein));
                    return;
                }
                workers.Market.OnDayStarted(workers.Market.NextRefreshDay);
            }
            Assert.Fail("no " + (typeId ?? "") + " candidate showed up");
        }

        private IEnumerator Run(string crew)
        {
            long setup = Total("buy.") + Total("hire.") - Total("buy.fuel");
            _running = true;
            SetSpeedOptions(new[] { 1f, 2f, 3f, FastSpeed });
            GameBootstrap.Instance.Events.Subscribe<GameMinutePassedEvent>(OnMinute);
            long start = GameTimeSystem.Current.Clock.TotalMinutes;
            _lastHour = start / 60;
            Assert.IsTrue(GameTimeSystem.Current.SetSpeed(FastSpeed));
            GameTimeSystem.Current.Resume();
            float end = Time.realtimeSinceStartup + Days * 200f;
            while (GameTimeSystem.Current.Clock.TotalMinutes < start + (long)Days * DayMinutes && Time.realtimeSinceStartup < end)
            {
                yield return null;
            }
            GameTimeSystem.Current.Pause();
            GameBootstrap.Instance.Events.Unsubscribe<GameMinutePassedEvent>(OnMinute);
            SellGold();
            _running = false;
            long minutes = GameTimeSystem.Current.Clock.TotalMinutes - start;

            long revenue = Total("sale.");
            long wages = -Total("wage.");
            long machines = -Total("cost.equipment");
            long buildings = -Total("cost.building");
            long power = -Total("cost.power");
            long fuel = -Total("buy.fuel");
            long repairs = -Total("repair.");
            long costs = wages + machines + buildings + power + fuel + repairs - Total("cost.owed");
            long profit = revenue - costs;
            float perDay = profit / (float)Days;
            string payback = perDay > 0 ? (-setup / perDay).ToString("0.0") + " days" : "never";
            string line = crew + " | " + minutes + " min | setup $" + (-setup)
                + " | per day: mined " + (_minedKg / 1000f / Days).ToString("0.0") + " t, hauled " + (_hauledKg / 1000f / Days).ToString("0.0")
                + " t, gold " + (_goldMg / 1000f / Days).ToString("0.0") + " g"
                + ", sales $" + revenue / Days + ", wages $" + wages / Days + ", machines $" + machines / Days
                + ", buildings $" + buildings / Days + ", power $" + power / Days + ", fuel $" + fuel / Days + ", repairs $" + repairs / Days
                + ", costs $" + costs / Days + " (" + (revenue > 0 ? costs * 100 / revenue : 0) + "% of sales), profit $" + (long)perDay
                + " | payback " + payback + " | lowest cash $" + _lowestCash + " | end cash $" + EconomySystem.Current.Wallet.Balance
                + " | reasons: " + Reasons();
            Report.AppendLine(line);
            Debug.Log("[Balance] " + line);
            Assert.GreaterOrEqual(minutes, (long)Days * DayMinutes - 1, "the whole run finished (raise the time limit if not)");
        }

        private void OnMinute(GameMinutePassedEvent e)
        {
            long hour = GameTimeSystem.Current.Clock.TotalMinutes / 60;
            if (hour == _lastHour)
            {
                return;
            }
            _lastHour = hour;
            SellGold();
            InventorySystem inventory = InventorySystem.Current;
            GameId tank = inventory.FindStorageFor(ResourceType.Fuel);
            for (int i = 0; i < 20 && inventory.Inventory.GetAmount(tank, ResourceType.Fuel) < FuelKeepMilliliters; i++)
            {
                if (VehicleSystem.Current.Service.TryBuyFuel() != ServiceResult.Success)
                {
                    break;
                }
            }
        }

        private static void SellGold()
        {
            GoldSale sale = EconomySystem.Current.GoldSale;
            long sellable = sale.SellableMilligrams(MineSetup.VaultGold());
            if (sellable > 0)
            {
                sale.TrySell(InventorySystem.Current.NewTransactionId(), sellable, out _);
            }
        }

        private void OnStock(InventoryChangedEvent e)
        {
            if (!_running || e.Delta <= 0)
            {
                return;
            }
            if (e.Reason == Mining.MiningProduction.Reason && e.ResourceKey == ResourceUnits.Key(ResourceType.RawOre))
            {
                _minedKg += e.Delta;
            }
            else if (e.Reason == Logistics.TruckUnloading.Reason && e.ResourceKey == ResourceUnits.Key(ResourceType.RawOre))
            {
                _hauledKg += e.Delta;
            }
            else if (e.Reason == Processing.GoldPlantWork.Reason && e.ResourceKey == ResourceUnits.Key(ResourceType.Gold))
            {
                _goldMg += e.Delta;
            }
        }

        private void OnMoney(MoneyChangedEvent e)
        {
            string reason = e.Reason ?? "";
            _money[reason] = (_money.TryGetValue(reason, out long sum) ? sum : 0) + e.Delta;
            if (_running && e.NewBalance < _lowestCash)
            {
                _lowestCash = e.NewBalance;
            }
            if (!_running)
            {
                _lowestCash = e.NewBalance;
            }
        }

        /// <summary>Sum of the money changes whose reason starts with <paramref name="prefix"/> (spending is negative).</summary>
        private long Total(string prefix)
        {
            long sum = 0;
            foreach (var pair in _money)
            {
                if (pair.Key.StartsWith(prefix, System.StringComparison.Ordinal))
                {
                    sum += pair.Value;
                }
            }
            return sum;
        }

        private string Reasons()
        {
            var text = new StringBuilder();
            foreach (var pair in _money)
            {
                text.Append(pair.Key).Append(' ').Append(pair.Value).Append("; ");
            }
            return text.ToString();
        }

        private static void SetSpeedOptions(float[] options)
        {
            FieldInfo field = typeof(GameTimeSystem).GetField("_speedOptions", BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsNotNull(field, "GameTimeSystem._speedOptions");
            field.SetValue(GameTimeSystem.Current, options);
        }
    }
}
