using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text;
using GoldMineFrontier.Construction;
using GoldMineFrontier.Core;
using GoldMineFrontier.Economy;
using GoldMineFrontier.Mining;
using GoldMineFrontier.Processing;
using GoldMineFrontier.Raid;
using GoldMineFrontier.Save;
using GoldMineFrontier.Stats;
using GoldMineFrontier.UI;
using GoldMineFrontier.Workers;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GoldMineFrontier.Tests.PlayMode
{
    /// <summary>
    /// STEP 110 long run (slow, about 9 real minutes: [Explicit], run by name before an MVP check): a new game with a hand miner, an
    /// excavator, a truck on Auto haul and a guard runs 7 game days at 10x with nobody touching it except selling the gold at noon. Every
    /// frame the money is never below zero and no vein goes below empty; every midnight the ore and gold add up (dug = stored + hauled +
    /// crushed + processed; made = vault + sold + lost to thieves), the stolen gold ledger balances, the day was billed and the money
    /// moved exactly as the statistics say (sales − costs − investment). Random raids may come on their own. Prints one line a day.
    /// (장시간 플레이: 게임 속 7일을 10배속으로 — 매 프레임 자금·매장량, 매일 자정 광석·금·도난 장부·청구·자금 흐름 확인)
    /// </summary>
    [Explicit("STEP 110 long run: about 9 real minutes")]
    public class MvpLongRunTests
    {
        private const float FastSpeed = 10f;
        private const int Days = 7;

        private SaveSystem _saver;
        private ThiefController _thieves;
        private string _folder;
        private long _startMinute;

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            yield return SceneManager.LoadSceneAsync("TestMine", LoadSceneMode.Single);
            yield return null;
            _saver = SaveSystem.Current;
            _thieves = Object.FindAnyObjectByType<ThiefController>();
            _folder = Path.Combine(Path.GetTempPath(), "gmf_long_test_" + System.Guid.NewGuid().ToString("N"));
            _saver.UseStore(new SaveFileStore(_folder));
            _startMinute = GameTimeSystem.Current.Clock.TotalMinutes;
            yield return null;
        }

        [TearDown]
        public void TearDown()
        {
            Object.FindAnyObjectByType<RaidResultPanel>()?.Close();
            Object.FindAnyObjectByType<ThiefSpawner>()?.Clear();
            if (GameTimeSystem.Current != null)
            {
                SetSpeedOptions(new[] { 1f, 2f, 3f });
                GameTimeSystem.Current.SetSpeed(1f);
                GameTimeSystem.Current.Resume();
            }
            SaveSystem.Current?.StartNewGame();
            GameTimeSystem.Current?.Clock?.SetTime(_startMinute);
            SaveSystem.Current?.UseStore(null);
            if (_folder != null && Directory.Exists(_folder))
            {
                Directory.Delete(_folder, true);
            }
        }

        private static void SetSpeedOptions(float[] options)
        {
            FieldInfo field = typeof(GameTimeSystem).GetField("_speedOptions", BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsNotNull(field, "GameTimeSystem._speedOptions");
            field.SetValue(GameTimeSystem.Current, options);
        }

        private static long Money => EconomySystem.Current.Wallet.Balance;

        private static long MinedEverywhere(out long leastRemaining)
        {
            long total = 0;
            leastRemaining = long.MaxValue;
            OreVeins veins = MiningSystem.Current.Veins;
            foreach (GameId id in veins.VeinIds)
            {
                Assert.IsTrue(veins.TryGet(id, out OreVeinState v));
                total += v.ProducedKilograms;
                leastRemaining = System.Math.Min(leastRemaining, v.RemainingKilograms);
            }
            return total;
        }

        private static long Flow(DailyStats d) => d.revenue - d.costs - d.investment;

        [UnityTest]
        [Timeout(1_200_000)]
        public IEnumerator SevenGameDays_NothingLostOrMadeUp_MoneyNeverBelowZero()
        {
            Assert.IsTrue(_saver.StartNewGame());
            yield return null;
            long startMoney = Money;
            MineSetup.Miner(MineSetup.VeinA);
            yield return MineSetup.ExcavatorAt(MineSetup.VeinB);
            yield return MineSetup.HaulingTruck();
            Assert.AreEqual(GuardResult.Success, GuardSystem.Current.Hiring.TryHire(out _));

            GameClock clock = GameTimeSystem.Current.Clock;
            StatsBook stats = StatsSystem.Current.Book;
            GoldPlantWork plant = ProcessingSystem.Current.GoldPlant;
            StolenGoldLedger ledger = _thieves.Ledger;
            long lostBefore = ledger.TotalLost;
            long goldSold = 0;
            long flowOfPastDays = 0;
            int soldOnDay = 0;
            int day = clock.Day;
            int endDay = day + Days;
            var report = new StringBuilder("STEP 110 long run (day: money, mined t, gold made g, sold g, lost g, costs, raids)\n");
            var lowestMoney = long.MaxValue;
            var frameTimes = new List<float>();

            SetSpeedOptions(new[] { 1f, 2f, 3f, FastSpeed });
            Assert.IsTrue(GameTimeSystem.Current.SetSpeed(FastSpeed));
            GameTimeSystem.Current.Resume();
            float end = Time.realtimeSinceStartup + 1_100f;
            while (clock.Day < endDay && Time.realtimeSinceStartup < end)
            {
                yield return null;
                frameTimes.Add(Time.unscaledDeltaTime);
                lowestMoney = System.Math.Min(lowestMoney, Money);
                Assert.GreaterOrEqual(Money, 0, "money never below zero");
                MinedEverywhere(out long least);
                Assert.GreaterOrEqual(least, 0, "no vein below empty");

                if (clock.Hour >= 12 && soldOnDay != clock.Day)
                {
                    soldOnDay = clock.Day;
                    long sellable = EconomySystem.Current.GoldSale.SellableMilligrams(MineSetup.VaultGold());
                    if (sellable > 0)
                    {
                        long before = Money;
                        Assert.AreEqual(GoldSaleResult.Success, EconomySystem.Current.GoldSale.TrySell(InventorySystem.Current.NewTransactionId(), sellable, out long dollars));
                        Assert.AreEqual(before + dollars, Money);
                        goldSold += sellable;
                    }
                }

                if (clock.Day != day)
                {
                    yield return null; // the statistics roll over on the same event
                    DailyStats y = stats.Yesterday;
                    Assert.IsNotNull(y, "yesterday's statistics");
                    Assert.AreEqual(day, y.day);
                    Assert.Greater(y.costs, 0, "day " + day + " was billed (wages and running costs)");
                    flowOfPastDays += Flow(y);
                    day = clock.Day;
                    GameTimeSystem.Current.Pause();
                    long mined = MinedEverywhere(out _);
                    long lost = ledger.TotalLost - lostBefore;
                    Assert.AreEqual(mined, MineSetup.RawOreEverywhere() + MineSetup.CrushedOreEverywhere() + plant.OreProcessed,
                        "day " + y.day + ": every kilogram dug is somewhere");
                    Assert.AreEqual(plant.GoldMade, MineSetup.VaultGold() + goldSold + lost + ledger.TotalCarried + ledger.TotalReturning,
                        "day " + y.day + ": every milligram of gold is somewhere");
                    Assert.IsTrue(ledger.IsBalanced, "the stolen gold ledger");
                    Assert.AreEqual(Money - startMoney, flowOfPastDays + Flow(stats.Today),
                        "day " + y.day + ": money moved exactly as the statistics say");
                    report.AppendLine("Day " + y.day + ": $" + Money + ", " + mined / 1000 + " t, " + plant.GoldMade / 1000 + " g, sold " + goldSold / 1000
                        + " g, lost " + lost / 1000 + " g, costs $" + y.costs + ", raids " + Object.FindAnyObjectByType<RaidDirector>().RaidsEnded);
                    Object.FindAnyObjectByType<RaidResultPanel>()?.Close();
                    GameTimeSystem.Current.Resume();
                }
            }
            GameTimeSystem.Current.Pause();
            Assert.AreEqual(endDay, clock.Day, "7 game days passed in time");
            frameTimes.Sort();
            float median = frameTimes[frameTimes.Count / 2];
            float worst = frameTimes[frameTimes.Count * 99 / 100];
            report.AppendLine("Lowest money $" + lowestMoney + ", frames " + frameTimes.Count + ", median " + (median * 1000f).ToString("0.0")
                + " ms, 99% " + (worst * 1000f).ToString("0.0") + " ms (editor)");
            Debug.Log(report.ToString());
            Assert.Greater(plant.GoldMade, 0, "gold was made");
            Assert.Greater(goldSold, 0, "gold was sold");
        }
    }
}
