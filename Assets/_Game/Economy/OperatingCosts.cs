using System;
using System.Collections.Generic;
using GoldMineFrontier.Core;
using UnityEngine;

namespace GoldMineFrontier.Economy
{
    /// <summary>
    /// The central operating cost ledger (STEP 087; developer decisions: billed at game midnight after the wages, power by the tonnes
    /// processed, unpaid costs are kept as owed and nothing stops). Domain systems register <see cref="IOperatingCostSource"/>s; at
    /// midnight <see cref="BillDay"/> pays the costs owed from before first, then equipment upkeep, building operating costs and power,
    /// each as much as the wallet allows, and keeps the rest as <see cref="Owed"/> (paid first next midnight). Each finished day is billed
    /// once: <see cref="PaidThroughDay"/> is remembered and saved, so a repeated or old day event bills nothing. Every payment is its own
    /// wallet transaction (reasons "cost.owed", "cost.equipment", "cost.building", "cost.power"). Saved as "economy.operating_costs".
    /// (중앙 운영비 장부: 자정에 밀린 비용 → 장비 유지비 → 시설 운영비 → 전력비, 모자라면 밀린 비용, 하루 한 번)
    /// </summary>
    public sealed class OperatingCosts : ISaveable
    {
        public const string OwedReason = "cost.owed";
        public const string EquipmentReason = "cost.equipment";
        public const string BuildingReason = "cost.building";
        public const string PowerReason = "cost.power";
        private const string LogCategory = "Economy";

        private readonly EventBus _events;
        private readonly Wallet _wallet;
        private readonly Func<GameId> _newTransactionId;
        private readonly List<IOperatingCostSource> _sources = new List<IOperatingCostSource>();

        /// <param name="currentDay">Today's game day: a new game counts the days before today as billed.</param>
        public OperatingCosts(EventBus events, Wallet wallet, Func<GameId> newTransactionId, int currentDay)
        {
            _events = events;
            _wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));
            _newTransactionId = newTransactionId ?? throw new ArgumentNullException(nameof(newTransactionId));
            ResetToNewGame(currentDay);
        }

        public string SaveKey => "economy.operating_costs";

        public int SaveDataVersion => 1;

        /// <summary>The last finished day that was billed.</summary>
        public int PaidThroughDay { get; private set; }

        /// <summary>Costs billed but not paid yet, dollars (paid first next midnight).</summary>
        public long Owed { get; private set; }

        public int SourceCount => _sources.Count;

        /// <summary>Registers a cost source (once). True if added.</summary>
        public bool AddSource(IOperatingCostSource source)
        {
            if (source == null || _sources.Contains(source))
            {
                return false;
            }
            _sources.Add(source);
            return true;
        }

        public bool RemoveSource(IOperatingCostSource source) => source != null && _sources.Remove(source);

        /// <summary>A new game day started (midnight): bills the finished day(s) once. Returns false if they were already billed.</summary>
        public bool OnDayStarted(int newDay) => BillDay(newDay - 1);

        /// <summary>Bills every finished day up to <paramref name="finishedDay"/> not billed yet. False (nothing changes) if already billed.</summary>
        public bool BillDay(int finishedDay)
        {
            if (finishedDay <= PaidThroughDay)
            {
                return false;
            }
            int days = finishedDay - PaidThroughDay;
            PaidThroughDay = finishedDay;

            long equipment = 0, building = 0, power = 0;
            foreach (IOperatingCostSource source in _sources.ToArray())
            {
                long due = Math.Max(0, source.TakeDueCost(days));
                switch (source.Kind)
                {
                    case OperatingCostKind.Equipment: equipment = Sum(equipment, due); break;
                    case OperatingCostKind.Building: building = Sum(building, due); break;
                    default: power = Sum(power, due); break;
                }
            }
            if (equipment + building + power == 0 && Owed == 0)
            {
                return true;
            }

            long paid = 0;
            long owedBefore = Owed;
            Owed = 0;
            long left = Pay(owedBefore, OwedReason, ref paid);
            left = Sum(left, Pay(equipment, EquipmentReason, ref paid));
            left = Sum(left, Pay(building, BuildingReason, ref paid));
            left = Sum(left, Pay(power, PowerReason, ref paid));
            Owed = left;

            if (Owed > 0)
            {
                GameLog.Warning(LogCategory, "Day " + finishedDay + " costs: paid $" + paid + ", $" + Owed + " owed (not enough money).");
            }
            else
            {
                GameLog.Info(LogCategory, "Day " + finishedDay + " costs: paid $" + paid + " (equipment $" + equipment + ", buildings $"
                    + building + ", power $" + power + ").");
            }
            _events?.Publish(new OperatingCostsPaidEvent(finishedDay, equipment, building, power, paid, Owed));
            return true;
        }

        // Pays as much of amount as the wallet allows; returns the unpaid part.
        private long Pay(long amount, string reason, ref long paid)
        {
            if (amount <= 0)
            {
                return 0;
            }
            long now = Math.Min(amount, _wallet.Balance);
            if (now > 0 && _wallet.TrySpend(_newTransactionId(), now, reason) == MoneyResult.Success)
            {
                paid += now;
                return amount - now;
            }
            return amount;
        }

        private static long Sum(long a, long b) => Money.TryAdd(a, b, out long total) ? total : Money.MaxAmount;

        // ---------- Saving (ISaveable) ----------

        public string CaptureJson() => JsonUtility.ToJson(new OperatingCostsSaveData { paidThroughDay = PaidThroughDay, owed = Owed });

        public bool TryValidateJson(string json, int version, out string error) => TryParse(json, version, out _, out error);

        public void RestoreJson(string json, int version)
        {
            if (!TryParse(json, version, out OperatingCostsSaveData data, out string error))
            {
                throw new InvalidOperationException("RestoreJson called with invalid data: " + error);
            }
            PaidThroughDay = data.paidThroughDay;
            Owed = data.owed;
        }

        /// <summary>Nothing owed; the days before today (game clock, 1 before it runs) count as billed (also used when a save has no
        /// operating cost section).</summary>
        public void ResetToNewGame()
        {
            GameClock clock = GameTimeSystem.Current != null ? GameTimeSystem.Current.Clock : null;
            ResetToNewGame(clock != null ? clock.Day : 1);
        }

        /// <summary>Nothing owed; the days before <paramref name="currentDay"/> count as billed.</summary>
        public void ResetToNewGame(int currentDay)
        {
            PaidThroughDay = Math.Max(0, currentDay - 1);
            Owed = 0;
        }

        private static bool TryParse(string json, int version, out OperatingCostsSaveData data, out string error)
        {
            data = null;
            if (version != 1)
            {
                error = "Unsupported operating cost data version " + version + " (this game reads 1).";
                return false;
            }
            if (string.IsNullOrWhiteSpace(json))
            {
                error = "Operating cost data is empty.";
                return false;
            }
            try
            {
                data = JsonUtility.FromJson<OperatingCostsSaveData>(json);
            }
            catch (Exception e)
            {
                error = "Operating cost data is not valid JSON: " + e.Message;
                return false;
            }
            if (data == null)
            {
                error = "Operating cost data is missing.";
                return false;
            }
            if (data.paidThroughDay < 0 || data.owed < 0 || data.owed > Money.MaxAmount)
            {
                error = "Operating cost data has a negative day or an invalid owed amount.";
                data = null;
                return false;
            }
            error = null;
            return true;
        }
    }
}
