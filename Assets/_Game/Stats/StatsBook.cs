using System;
using System.Collections.Generic;
using GoldMineFrontier.Core;
using GoldMineFrontier.Economy;
using GoldMineFrontier.Logistics;
using GoldMineFrontier.Mining;
using GoldMineFrontier.Processing;
using UnityEngine;

namespace GoldMineFrontier.Stats
{
    /// <summary>
    /// Today's and yesterday's statistics (STEP 088, developer decisions). It only counts what the game reports and never changes the
    /// game: stock changes by their reason (mining, truck unloading, crusher, gold plant), money changes by their reason
    /// (<see cref="Classify"/>), and once a minute the machines and the workers who dug. At midnight today becomes yesterday — after the
    /// payroll and operating costs, which listen first, so the night's wages and costs belong to the day that ended.
    /// Saved as section "stats.daily". (경영 통계 장부: 오늘·어제)
    /// </summary>
    public sealed class StatsBook : ISaveable
    {
        private static readonly string OreKey = ResourceUnits.Key(ResourceType.RawOre);
        private static readonly string CrushedKey = ResourceUnits.Key(ResourceType.CrushedOre);
        private static readonly string GoldKey = ResourceUnits.Key(ResourceType.Gold);

        private readonly HashSet<long> _todayMiners = new HashSet<long>();

        public StatsBook(int currentDay)
        {
            ResetToNewGame(currentDay);
        }

        public string SaveKey => "stats.daily";

        public int SaveDataVersion => 1;

        /// <summary>The day so far.</summary>
        public DailyStats Today { get; private set; }

        /// <summary>The whole previous day, or null on the first day.</summary>
        public DailyStats Yesterday { get; private set; }

        /// <summary>How a money change counts, by its reason (sale.* = revenue, buy.equipment* / hire.* = investment, dev.* or none = ignored, anything else = cost).</summary>
        public static StatsMoneyKind Classify(string reason)
        {
            if (string.IsNullOrEmpty(reason) || reason.StartsWith("dev.", StringComparison.Ordinal))
            {
                return StatsMoneyKind.Ignore;
            }
            if (reason.StartsWith("sale.", StringComparison.Ordinal))
            {
                return StatsMoneyKind.Revenue;
            }
            if (reason.StartsWith("buy.equipment", StringComparison.Ordinal) || reason.StartsWith("hire.", StringComparison.Ordinal))
            {
                return StatsMoneyKind.Investment;
            }
            return StatsMoneyKind.Cost;
        }

        /// <summary>Counts a stock change (only the production reasons matter).</summary>
        public void Record(InventoryChangedEvent e)
        {
            long delta = e.Delta;
            DailyStats t = Today;
            switch (e.Reason)
            {
                case MiningProduction.Reason:
                    if (delta > 0 && e.ResourceKey == OreKey)
                    {
                        t.minedKg = Add(t.minedKg, delta);
                    }
                    break;
                case TruckUnloading.Reason:
                    if (delta > 0 && e.ResourceKey == OreKey)
                    {
                        t.hauledKg = Add(t.hauledKg, delta);
                    }
                    break;
                case CrusherWork.Reason:
                    if (delta > 0 && e.ResourceKey == CrushedKey)
                    {
                        t.crushedKg = Add(t.crushedKg, delta);
                    }
                    break;
                case GoldPlantWork.Reason:
                    if (delta < 0 && e.ResourceKey == CrushedKey)
                    {
                        t.processedKg = Add(t.processedKg, -delta);
                    }
                    else if (delta > 0 && e.ResourceKey == GoldKey)
                    {
                        t.goldMg = Add(t.goldMg, delta);
                    }
                    break;
            }
        }

        /// <summary>Counts a money change as revenue, cost or investment (<see cref="Classify"/>).</summary>
        public void Record(MoneyChangedEvent e)
        {
            long delta = e.Delta;
            switch (Classify(e.Reason))
            {
                case StatsMoneyKind.Revenue:
                    Today.revenue = Add(Today.revenue, delta);
                    break;
                case StatsMoneyKind.Cost:
                    Today.costs = Add(Today.costs, -delta);
                    break;
                case StatsMoneyKind.Investment:
                    Today.investment = Add(Today.investment, -delta);
                    break;
            }
        }

        /// <summary>One game minute of machines: <paramref name="owned"/> machines, <paramref name="running"/> of them running.</summary>
        public void RecordMachines(int owned, int running)
        {
            if (owned <= 0)
            {
                return;
            }
            running = Math.Max(0, Math.Min(running, owned));
            Today.equipmentMinutes = Add(Today.equipmentMinutes, owned);
            Today.runningMinutes = Add(Today.runningMinutes, running);
        }

        /// <summary>Notes a worker who dug ore today (counted once a day).</summary>
        public void RecordMiner(GameId workerId)
        {
            if (workerId.IsValid && _todayMiners.Add(workerId.Value))
            {
                Today.miners.Add(workerId.Value);
            }
        }

        /// <summary>
        /// Starts game day <paramref name="day"/>: today becomes yesterday (an empty yesterday if days were skipped).
        /// False (nothing changes) if that day already started.
        /// </summary>
        public bool StartDay(int day)
        {
            if (day <= Today.day)
            {
                return false;
            }
            Yesterday = day == Today.day + 1 ? Today : new DailyStats { day = day - 1 };
            Today = new DailyStats { day = day };
            _todayMiners.Clear();
            return true;
        }

        // ---------- Saving (ISaveable, section "stats.daily") ----------

        public string CaptureJson() => JsonUtility.ToJson(new StatsSaveData
        {
            today = Today,
            hasYesterday = Yesterday != null,
            yesterday = Yesterday ?? new DailyStats { day = Math.Max(1, Today.day - 1) },
        });

        public bool TryValidateJson(string json, int version, out string error) => TryParse(json, version, out _, out error);

        public void RestoreJson(string json, int version)
        {
            if (!TryParse(json, version, out StatsSaveData data, out string error))
            {
                throw new InvalidOperationException("RestoreJson called with invalid data: " + error);
            }
            Today = data.today;
            Yesterday = data.hasYesterday ? data.yesterday : null;
            _todayMiners.Clear();
            foreach (long id in Today.miners)
            {
                _todayMiners.Add(id);
            }
        }

        /// <summary>Empty statistics starting today (game clock day, 1 before it runs).</summary>
        public void ResetToNewGame()
        {
            GameClock clock = GameTimeSystem.Current != null ? GameTimeSystem.Current.Clock : null;
            ResetToNewGame(clock != null ? clock.Day : 1);
        }

        /// <summary>Empty statistics starting on <paramref name="currentDay"/>, no yesterday.</summary>
        public void ResetToNewGame(int currentDay)
        {
            Today = new DailyStats { day = Math.Max(1, currentDay) };
            Yesterday = null;
            _todayMiners.Clear();
        }

        private static long Add(long a, long b)
        {
            long sum = a + b;
            // Saturate instead of wrapping (a statistic must never jump to the other sign).
            if (((a ^ sum) & (b ^ sum)) < 0)
            {
                return a < 0 ? long.MinValue : long.MaxValue;
            }
            return sum;
        }

        private static bool TryParse(string json, int version, out StatsSaveData data, out string error)
        {
            data = null;
            if (version != 1)
            {
                error = "Unsupported statistics data version " + version + " (this game reads 1).";
                return false;
            }
            if (string.IsNullOrWhiteSpace(json))
            {
                error = "Statistics data is empty.";
                return false;
            }
            try
            {
                data = JsonUtility.FromJson<StatsSaveData>(json);
            }
            catch (Exception e)
            {
                error = "Statistics data is not valid JSON: " + e.Message;
                return false;
            }
            if (data == null || data.today == null)
            {
                error = "Statistics data is missing today.";
                data = null;
                return false;
            }
            error = Check(data.today, "today");
            if (error == null && data.hasYesterday)
            {
                error = data.yesterday == null ? "Statistics data is missing yesterday."
                    : data.yesterday.day != data.today.day - 1 ? "Yesterday is day " + data.yesterday.day + " but today is day " + data.today.day + "."
                    : Check(data.yesterday, "yesterday");
            }
            if (error != null)
            {
                data = null;
                return false;
            }
            return true;
        }

        private static string Check(DailyStats d, string label)
        {
            if (d.day < 1)
            {
                return "Statistics " + label + " has day " + d.day + ".";
            }
            if (d.minedKg < 0 || d.hauledKg < 0 || d.crushedKg < 0 || d.processedKg < 0 || d.goldMg < 0 || d.revenue < 0)
            {
                return "Statistics " + label + " has a negative amount.";
            }
            if (d.equipmentMinutes < 0 || d.runningMinutes < 0 || d.runningMinutes > d.equipmentMinutes)
            {
                return "Statistics " + label + " has impossible machine minutes.";
            }
            if (d.miners == null)
            {
                d.miners = new List<long>();
            }
            var seen = new HashSet<long>();
            foreach (long id in d.miners)
            {
                if (id <= 0 || !seen.Add(id))
                {
                    return "Statistics " + label + " has a bad or repeated miner id " + id + ".";
                }
            }
            return null;
        }
    }
}
