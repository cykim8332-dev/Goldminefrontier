using System;
using System.Collections.Generic;
using GoldMineFrontier.Core;
using GoldMineFrontier.Economy;
using UnityEngine;

namespace GoldMineFrontier.Workers
{
    /// <summary>
    /// Daily wages (STEP 060, developer decisions: every game midnight each worker hired at that moment is paid one full daily
    /// salary; when money runs short the workers who could not be paid keep the debt as owed wages, are "Unpaid" and do not work
    /// until paid; owed wages are paid first at the next midnight). The only place wages are paid.
    /// Each day is paid once: <see cref="PaidThroughDay"/> remembers the last paid day (also in saves), so a repeated or old day
    /// event pays nothing. Every payment is its own wallet transaction (reasons "wage.backpay" and "wage.daily"), in roster order.
    /// The wallet never goes below zero. Owed wages of a dismissed worker are dropped (firing is free, STEP 059).
    /// Saved as section "workers.payroll".
    /// (하루 급여: 자정마다 고용된 광부에게 하루치, 돈이 모자라면 밀린 급여로 기록·일 멈춤, 다음 자정에 밀린 급여부터, 하루 한 번만)
    /// </summary>
    public sealed class Payroll : ISaveable
    {
        public const string DailyReason = "wage.daily";
        public const string BackPayReason = "wage.backpay";

        private const string LogCategory = "Workers";

        private readonly WorkerRoster _roster;
        private readonly Wallet _wallet;
        private readonly Func<GameId> _newTransactionId;
        private readonly Func<int> _currentDay;
        private readonly EventBus _events;
        private readonly Dictionary<GameId, long> _owed = new Dictionary<GameId, long>();

        /// <param name="newTransactionId">Issues new Transaction ids, one per payment.</param>
        /// <param name="currentDay">Today's game day (a new game counts the days before today as paid).</param>
        /// <param name="events">Bus for <see cref="PayrollPaidEvent"/> (may be null in tests).</param>
        public Payroll(WorkerRoster roster, Wallet wallet, Func<GameId> newTransactionId, Func<int> currentDay, EventBus events)
        {
            _roster = roster ?? throw new ArgumentNullException(nameof(roster));
            _wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));
            _newTransactionId = newTransactionId ?? throw new ArgumentNullException(nameof(newTransactionId));
            _currentDay = currentDay ?? throw new ArgumentNullException(nameof(currentDay));
            _events = events;
            ResetToNewGame();
        }

        public string SaveKey => "workers.payroll";

        public int SaveDataVersion => 1;

        /// <summary>The last game day whose wages were handled (0 = none yet).</summary>
        public int PaidThroughDay { get; private set; }

        /// <summary>Dollars this worker is owed (0 when paid up or not hired).</summary>
        public long Owed(GameId workerId)
        {
            return _roster.Contains(workerId) && _owed.TryGetValue(workerId, out long amount) ? amount : 0;
        }

        /// <summary>True when the worker is owed wages: it does not work until paid (work rules from STEP 064).</summary>
        public bool IsUnpaid(GameId workerId) => Owed(workerId) > 0;

        /// <summary>All wages owed to hired workers, dollars.</summary>
        public long TotalOwed
        {
            get
            {
                long total = 0;
                foreach (KeyValuePair<GameId, long> pair in _owed)
                {
                    if (_roster.Contains(pair.Key))
                    {
                        total = Add(total, pair.Value);
                    }
                }
                return total;
            }
        }

        /// <summary>Hired workers who are owed wages.</summary>
        public int UnpaidCount
        {
            get
            {
                int count = 0;
                foreach (GameId id in _roster.WorkerIds)
                {
                    if (IsUnpaid(id))
                    {
                        count++;
                    }
                }
                return count;
            }
        }

        /// <summary>
        /// A new game day started: pays the day that just ended (day − 1) once. Days already paid are ignored.
        /// Returns true when wages were handled now.
        /// </summary>
        public bool OnDayStarted(int day)
        {
            int payDay = day - 1;
            if (payDay <= PaidThroughDay)
            {
                return false;
            }
            PaidThroughDay = payDay;
            DropFired();

            long paidTotal = 0;
            // 1) Back pay first, in roster order.
            foreach (GameId id in _roster.WorkerIds)
            {
                if (_owed.TryGetValue(id, out long owed) && owed > 0 && Pay(owed, BackPayReason))
                {
                    _owed.Remove(id);
                    paidTotal = Add(paidTotal, owed);
                }
            }
            // 2) The day's wage; anyone who cannot be paid owes it.
            int paidWorkers = 0;
            foreach (GameId id in _roster.WorkerIds)
            {
                if (!_roster.TryGet(id, out WorkerState worker) || worker.DailySalary <= 0)
                {
                    continue;
                }
                if (Pay(worker.DailySalary, DailyReason))
                {
                    paidWorkers++;
                    paidTotal = Add(paidTotal, worker.DailySalary);
                }
                else
                {
                    _owed.TryGetValue(id, out long owed);
                    _owed[id] = Add(owed, worker.DailySalary);
                }
            }

            int unpaid = UnpaidCount;
            long owedTotal = TotalOwed;
            if (unpaid > 0)
            {
                GameLog.Warning(LogCategory, "Day " + payDay + " wages: not enough money, " + unpaid + " worker(s) unpaid, $" + owedTotal + " owed.");
            }
            else if (paidTotal > 0)
            {
                GameLog.Info(LogCategory, "Day " + payDay + " wages: paid $" + paidTotal + " to " + paidWorkers + " worker(s).");
            }
            _events?.Publish(new PayrollPaidEvent(payDay, paidTotal, paidWorkers, unpaid, owedTotal));
            return true;
        }

        private bool Pay(long amount, string reason)
        {
            return _wallet.CanAfford(amount) && _wallet.TrySpend(_newTransactionId(), amount, reason) == MoneyResult.Success;
        }

        // Owed wages of workers who left are dropped (their ids are never reused).
        private void DropFired()
        {
            if (_owed.Count == 0)
            {
                return;
            }
            var gone = new List<GameId>();
            foreach (GameId id in _owed.Keys)
            {
                if (!_roster.Contains(id))
                {
                    gone.Add(id);
                }
            }
            foreach (GameId id in gone)
            {
                _owed.Remove(id);
            }
        }

        private static long Add(long a, long b) => Money.TryAdd(a, b, out long sum) ? sum : Money.MaxAmount;

        // ---------- Saving (ISaveable) ----------

        public string CaptureJson()
        {
            var data = new PayrollSaveData { paidThroughDay = PaidThroughDay };
            foreach (GameId id in _roster.WorkerIds)
            {
                if (_owed.TryGetValue(id, out long amount) && amount > 0)
                {
                    data.owed.Add(new OwedWageSaveData { workerId = id.Value, amount = amount });
                }
            }
            return JsonUtility.ToJson(data);
        }

        public bool TryValidateJson(string json, int version, out string error)
        {
            return TryParse(json, version, out _, out error);
        }

        public void RestoreJson(string json, int version)
        {
            if (!TryParse(json, version, out PayrollSaveData data, out string error))
            {
                throw new InvalidOperationException("RestoreJson called with invalid data: " + error);
            }
            _owed.Clear();
            PaidThroughDay = data.paidThroughDay;
            foreach (OwedWageSaveData o in data.owed)
            {
                _owed[new GameId(EntityKind.Worker, o.workerId)] = o.amount;
            }
        }

        public void ResetToNewGame()
        {
            _owed.Clear();
            PaidThroughDay = Math.Max(0, _currentDay() - 1);
        }

        private bool TryParse(string json, int version, out PayrollSaveData data, out string error)
        {
            data = null;
            if (version != SaveDataVersion)
            {
                error = "Unsupported payroll data version " + version + " (this game reads " + SaveDataVersion + ").";
                return false;
            }
            if (string.IsNullOrWhiteSpace(json))
            {
                error = "Payroll data is empty.";
                return false;
            }
            try
            {
                data = JsonUtility.FromJson<PayrollSaveData>(json);
            }
            catch (ArgumentException e)
            {
                error = "Payroll data is not valid JSON: " + e.Message;
                return false;
            }
            if (data == null)
            {
                error = "Payroll data is missing.";
                return false;
            }
            if (data.paidThroughDay < 0)
            {
                error = "Paid-through day " + data.paidThroughDay + " is negative.";
                return false;
            }
            data.owed = data.owed ?? new List<OwedWageSaveData>();
            var ids = new HashSet<long>();
            foreach (OwedWageSaveData o in data.owed)
            {
                if (o == null)
                {
                    error = "An owed wage entry is empty.";
                    return false;
                }
                if (o.workerId <= 0 || !ids.Add(o.workerId))
                {
                    error = "Owed wage worker id " + o.workerId + " is invalid or used twice.";
                    return false;
                }
                if (o.amount <= 0 || !Money.IsValidAmount(o.amount))
                {
                    error = "Owed wage " + o.amount + " for worker " + o.workerId + " is invalid.";
                    return false;
                }
            }
            error = null;
            return true;
        }
    }
}
