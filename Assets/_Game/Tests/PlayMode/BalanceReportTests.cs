using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using GoldMineFrontier.Core;
using GoldMineFrontier.Economy;
using GoldMineFrontier.Raid;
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
    /// hour it sells the gold in the vault, tops the fuel tank up with fuel packs (paid) and repairs a machine below 35% durability (paid). Every money change is added up by its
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
        private const long RepairBelowPercent = 35;
        private const string Rookie = "worker.rookie";
        private const string Veteran = "worker.veteran";
        private static readonly StringBuilder Report = new StringBuilder();

        private readonly SortedDictionary<string, long> _money = new SortedDictionary<string, long>();
        private long _lowestCash;
        private long _minedKg;
        private long _hauledKg;
        private long _goldMg;
        private long _lostMg;
        private int _wantGuards;
        private readonly StringBuilder _daily = new StringBuilder();
        private readonly StringBuilder _raids = new StringBuilder();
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
            _wantGuards = 0;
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
            GameBootstrap.Instance?.Events?.Unsubscribe<GameDayStartedEvent>(OnDay);
            GameBootstrap.Instance?.Events?.Unsubscribe<RaidEndedEvent>(OnRaid);
            if (GameTimeSystem.Current != null)
            {
                SetSpeedOptions(new[] { 1f, 2f, 3f });
                GameTimeSystem.Current.SetSpeed(1f);
                GameTimeSystem.Current.Resume();
            }
            Object.FindAnyObjectByType<UI.RaidResultPanel>()?.Close();
            Object.FindAnyObjectByType<ThiefSpawner>()?.Clear();
            Object.FindAnyObjectByType<RaidDirector>()?.ResetToNewGame();
            Object.FindAnyObjectByType<RaidTarget>()?.ResetToNewGame();
            GuardSystem.Current?.ResetToNewGame();
            Combat.CombatSystem.Current?.ResetToNewGame();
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

        /// <summary>STEP 133: a long game — the D crew with two guards on patrol for 15 game days, random raids on (their real rules).</summary>
        [UnityTest]
        [Timeout(3_600_000)]
        public IEnumerator G_FifteenDaysWithTwoGuardsAndRaids()
        {
            yield return MineSetup.ExcavatorAt(MineSetup.VeinB);
            yield return MineSetup.HaulingTruck();
            HireMiner(null, MineSetup.VeinA);
            HireMiner(null, MineSetup.VeinA);
            HireMiner(null, MineSetup.VeinA);
            Assert.AreEqual(GuardResult.Success, GuardSystem.Current.Hiring.TryHire(out _));
            _wantGuards = 2; // the second guard from day 3 (the first raid day), when the money is there
            yield return Run("G D crew + 1 guard, a 2nd from day 3 (Auto), 15 days with raids", 15);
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

        private IEnumerator Run(string crew, int days = Days)
        {
            long setup = Total("buy.") + Total("hire.") - Total("buy.fuel");
            _running = true;
            SetSpeedOptions(new[] { 1f, 2f, 3f, FastSpeed });
            GameBootstrap.Instance.Events.Subscribe<GameMinutePassedEvent>(OnMinute);
            GameBootstrap.Instance.Events.Subscribe<GameDayStartedEvent>(OnDay);
            GameBootstrap.Instance.Events.Subscribe<RaidEndedEvent>(OnRaid);
            _daily.Clear();
            if (_wantGuards == 0)
            {
                _wantGuards = GuardSystem.Current.Hiring.Count;
            }
            _raids.Clear();
            _lostMg = 0;
            long start = GameTimeSystem.Current.Clock.TotalMinutes;
            _lastHour = start / 60;
            Assert.IsTrue(GameTimeSystem.Current.SetSpeed(FastSpeed));
            GameTimeSystem.Current.Resume();
            float end = Time.realtimeSinceStartup + days * 200f;
            while (GameTimeSystem.Current.Clock.TotalMinutes < start + (long)days * DayMinutes && Time.realtimeSinceStartup < end)
            {
                yield return null;
            }
            GameTimeSystem.Current.Pause();
            GameBootstrap.Instance.Events.Unsubscribe<GameMinutePassedEvent>(OnMinute);
            GameBootstrap.Instance.Events.Unsubscribe<GameDayStartedEvent>(OnDay);
            GameBootstrap.Instance.Events.Unsubscribe<RaidEndedEvent>(OnRaid);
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
            float perDay = profit / (float)days;
            string payback = perDay > 0 ? (-setup / perDay).ToString("0.0") + " days" : "never";
            string line = crew + " | " + minutes + " min | setup $" + (-setup)
                + " | per day: mined " + (_minedKg / 1000f / days).ToString("0.0") + " t, hauled " + (_hauledKg / 1000f / days).ToString("0.0")
                + " t, gold " + (_goldMg / 1000f / days).ToString("0.0") + " g"
                + ", sales $" + revenue / days + ", wages $" + wages / days + ", machines $" + machines / days
                + ", buildings $" + buildings / days + ", power $" + power / days + ", fuel $" + fuel / days + ", repairs $" + repairs / days
                + ", costs $" + costs / days + " (" + (revenue > 0 ? costs * 100 / revenue : 0) + "% of sales), profit $" + (long)perDay
                + " | payback " + payback + " | lowest cash $" + _lowestCash + " | end cash $" + EconomySystem.Current.Wallet.Balance
                + (_raids.Length > 0 ? " | raids: " + _raids + "lost " + (_lostMg / 1000f).ToString("0.0") + " g" : "")
                + (_daily.Length > 0 ? " | each midnight: " + _daily : "")
                + " | reasons: " + Reasons();
            Report.AppendLine(line);
            Debug.Log("[Balance] " + line);
            Assert.GreaterOrEqual(minutes, (long)days * DayMinutes - 1, "the whole run finished (raise the time limit if not)");
        }

        private void OnDay(GameDayStartedEvent e)
        {
            if (e.Day >= 3 && GuardSystem.Current.Hiring.Count < _wantGuards && GuardSystem.Current.Hiring.TryHire(out _) == GuardResult.Success)
            {
                _daily.Append("(hired a guard) ");
            }
            _daily.Append("day ").Append(e.Day).Append(" $").Append(EconomySystem.Current.Wallet.Balance)
                .Append(" A ").Append(VeinLeftTonnes(MineSetup.VeinA)).Append(" t B ").Append(VeinLeftTonnes(MineSetup.VeinB)).Append(" t; ");
        }

        private void OnRaid(RaidEndedEvent e)
        {
            RaidSummary r = e.Summary;
            _lostMg += r.Lost;
            _raids.Append("day ").Append(r.Day).Append(' ').Append(r.Caught).Append('/').Append(r.Thieves).Append(" caught, lost ")
                .Append((r.Lost / 1000f).ToString("0.0")).Append(" g; ");
        }

        private static string VeinLeftTonnes(GameId vein) =>
            Mining.MiningSystem.Current.Veins.TryGet(vein, out Mining.OreVeinState v) ? (v.RemainingKilograms / 1000).ToString() : "?";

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
            // like a careful player: repair a machine before it gets worn enough to break down (below 30 durability)
            EquipmentFleet fleet = VehicleSystem.Current.Fleet;
            foreach (GameId id in fleet.EquipmentIds)
            {
                if (fleet.TryGet(id, out EquipmentState m) && m.Model != null
                    && m.DurabilityFine * 100 < EquipmentFleet.FullDurabilityFine(m.Model) * RepairBelowPercent)
                {
                    VehicleSystem.Current.Service.TryRepair(id);
                }
            }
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
