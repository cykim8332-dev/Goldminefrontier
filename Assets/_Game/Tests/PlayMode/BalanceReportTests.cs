using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using GoldMineFrontier.Core;
using GoldMineFrontier.Economy;
using GoldMineFrontier.Stats;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GoldMineFrontier.Tests.PlayMode
{
    /// <summary>
    /// STEP 089 balance report (not a pass/fail test: [Explicit], run by name). Each crew runs one whole game day (06:00 to 06:00, one
    /// midnight bill) in the real scene at 10x and prints ore, gold, value at $60/g, the day's costs, profit, payback days and the
    /// bottleneck. Candidates are random, so the numbers move a little between runs.
    /// (인력 조합 비교표: 조합마다 게임 하루를 10배속으로 돌려 생산·이익·회수 기간·병목을 출력)
    /// </summary>
    [Explicit("STEP 089 balance report: slow, prints a table")]
    public class BalanceReportTests
    {
        private const float FastSpeed = 10f;
        private const int DayMinutes = 24 * 60;
        private static readonly StringBuilder Report = new StringBuilder();

        private readonly Dictionary<Bottleneck, int> _held = new Dictionary<Bottleneck, int>();

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            yield return SceneManager.LoadSceneAsync("TestMine", LoadSceneMode.Single);
            yield return null;
            MineSetup.ResetGame();
            _held.Clear();
            yield return null;
        }

        [TearDown]
        public void TearDown()
        {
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
        public IEnumerator A_TwoMinersByHand()
        {
            MineSetup.Miner(MineSetup.VeinB);
            MineSetup.Miner(MineSetup.VeinB);
            yield return RunDay("2 miners by hand (vein B)");
        }

        [UnityTest]
        public IEnumerator B_ExcavatorOnly()
        {
            yield return MineSetup.ExcavatorAt(MineSetup.VeinB);
            yield return RunDay("excavator, no truck");
        }

        [UnityTest]
        public IEnumerator C_ExcavatorAndTruck()
        {
            yield return MineSetup.ExcavatorAt(MineSetup.VeinB);
            yield return MineSetup.HaulingTruck();
            yield return RunDay("excavator + 1 truck");
        }

        [UnityTest]
        public IEnumerator D_ExcavatorTruckAndTwoMiners()
        {
            yield return MineSetup.ExcavatorAt(MineSetup.VeinB);
            yield return MineSetup.HaulingTruck();
            MineSetup.Miner(MineSetup.VeinB);
            MineSetup.Miner(MineSetup.VeinB);
            yield return RunDay("excavator + 1 truck + 2 miners");
        }

        [UnityTest]
        public IEnumerator E_TwoExcavatorsTwoTrucks()
        {
            Assert.AreEqual(MoneyResult.Success, EconomySystem.Current.TryEarn(10_000, "dev.balance_report", out _));
            yield return MineSetup.ExcavatorAt(MineSetup.VeinB);
            yield return MineSetup.ExcavatorAt(MineSetup.VeinA);
            yield return MineSetup.HaulingTruck();
            yield return MineSetup.HaulingTruck();
            yield return RunDay("2 excavators (B + A) + 2 trucks (+$10,000 test money)");
        }

        [Test]
        public void Z_PrintReport()
        {
            Debug.Log("[Balance] STEP 089 crew comparison\n" + Report);
            TestContext.WriteLine(Report.ToString());
        }

        private IEnumerator RunDay(string crew)
        {
            StatsBook book = StatsSystem.Current.Book;
            long investment = book.Today.investment;
            SetSpeedOptions(new[] { 1f, 2f, 3f, FastSpeed });
            GameBootstrap.Instance.Events.Subscribe<GameMinutePassedEvent>(OnMinute);
            long start = GameTimeSystem.Current.Clock.TotalMinutes;
            Assert.IsTrue(GameTimeSystem.Current.SetSpeed(FastSpeed));
            GameTimeSystem.Current.Resume();
            float end = Time.realtimeSinceStartup + 300f;
            while (GameTimeSystem.Current.Clock.TotalMinutes < start + DayMinutes && Time.realtimeSinceStartup < end)
            {
                yield return null;
            }
            GameTimeSystem.Current.Pause();
            GameBootstrap.Instance.Events.Unsubscribe<GameMinutePassedEvent>(OnMinute);
            long minutes = GameTimeSystem.Current.Clock.TotalMinutes - start;

            DailyStats y = book.Yesterday ?? new DailyStats();
            DailyStats t = book.Today;
            long mined = y.minedKg + t.minedKg;
            long hauled = y.hauledKg + t.hauledKg;
            long gold = y.goldMg + t.goldMg;
            long value = gold * 60 / 1000;
            long costs = y.costs + t.costs;
            long profit = value - costs;
            long equipment = y.equipmentMinutes + t.equipmentMinutes;
            int running = equipment > 0 ? (int)((y.runningMinutes + t.runningMinutes) * 100 / equipment) : 0;
            string payback = profit > 0 ? ((float)investment / profit).ToString("0.0") + " days" : "never";
            Bottleneck worst = Bottleneck.None;
            int worstMinutes = 0;
            foreach (var pair in _held)
            {
                if (pair.Key != Bottleneck.None && pair.Value > worstMinutes)
                {
                    worst = pair.Key;
                    worstMinutes = pair.Value;
                }
            }
            string line = crew + " | " + minutes + " min | invest $" + investment + " | mined " + Tonnes(mined) + " | hauled " + Tonnes(hauled)
                + " | gold " + (gold / 1000f).ToString("0.00") + " g = $" + value + " | costs $" + costs + " | profit $" + profit
                + " | payback " + payback + " | machines running " + running + "% | bottleneck " + worst + " " + worstMinutes + " min"
                + " | ore left in storage " + Tonnes(MineSetup.RawOreEverywhere());
            Report.AppendLine(line);
            Debug.Log("[Balance] " + line);
            Assert.GreaterOrEqual(minutes, DayMinutes - 1, "a whole game day ran (raise the time limit if not)");
        }

        private void OnMinute(GameMinutePassedEvent e)
        {
            Bottleneck b = StatsSystem.Current.Bottlenecks.Latest;
            _held[b] = _held.TryGetValue(b, out int n) ? n + 1 : 1;
        }

        private static string Tonnes(long kg) => (kg / 1000f).ToString("0.00") + " t";

        private static void SetSpeedOptions(float[] options)
        {
            FieldInfo field = typeof(GameTimeSystem).GetField("_speedOptions", BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsNotNull(field, "GameTimeSystem._speedOptions");
            field.SetValue(GameTimeSystem.Current, options);
        }
    }
}
