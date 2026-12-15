using System;
using System.Collections.Generic;
using GoldMineFrontier.Core;
using GoldMineFrontier.Economy;

namespace GoldMineFrontier.Workers
{
    /// <summary>
    /// Guard wages (STEP 100 — developer decision: the same rules as the miners). At every game midnight, after the miners, each
    /// guard hired at that moment is paid one full daily wage; owed wages first. When money runs short the guards who could not
    /// be paid keep the debt as owed wages and are "Unpaid" (they do not patrol or fight from STEP 101 until paid). Each day is
    /// paid once. Owed wages of a fired guard are dropped. Every payment is its own wallet transaction ("wage.guard",
    /// "wage.guard.backpay"). Not saved yet (STEP 107).
    /// (경비원 급여: 자정마다 하루치, 모자라면 밀린 급여·Unpaid, 다음 자정에 밀린 급여부터, 하루 한 번만)
    /// </summary>
    public sealed class GuardPayroll
    {
        public const string DailyReason = "wage.guard";
        public const string BackPayReason = "wage.guard.backpay";

        private const string LogCategory = "Workers";

        private readonly GuardHiring _guards;
        private readonly Wallet _wallet;
        private readonly Func<GameId> _newTransactionId;
        private readonly Func<int> _currentDay;
        private readonly Dictionary<GameId, long> _owed = new Dictionary<GameId, long>();

        public GuardPayroll(GuardHiring guards, Wallet wallet, Func<GameId> newTransactionId, Func<int> currentDay)
        {
            _guards = guards ?? throw new ArgumentNullException(nameof(guards));
            _wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));
            _newTransactionId = newTransactionId ?? throw new ArgumentNullException(nameof(newTransactionId));
            _currentDay = currentDay ?? throw new ArgumentNullException(nameof(currentDay));
            ResetToNewGame();
        }

        /// <summary>The last game day whose guard wages were handled.</summary>
        public int PaidThroughDay { get; private set; }

        /// <summary>Dollars this guard is owed (0 when paid up or not hired).</summary>
        public long Owed(GameId guardId) =>
            _guards.Contains(guardId) && _owed.TryGetValue(guardId, out long amount) ? amount : 0;

        /// <summary>True when the guard is owed wages.</summary>
        public bool IsUnpaid(GameId guardId) => Owed(guardId) > 0;

        /// <summary>All wages owed to hired guards, dollars.</summary>
        public long TotalOwed
        {
            get
            {
                long total = 0;
                foreach (GuardRecord g in _guards.Guards)
                {
                    total = Add(total, Owed(g.Id));
                }
                return total;
            }
        }

        /// <summary>A new game day started: pays the day that just ended (day − 1) once. True when wages were handled now.</summary>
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
            foreach (GuardRecord g in _guards.Guards)
            {
                if (_owed.TryGetValue(g.Id, out long owed) && owed > 0 && Pay(owed, BackPayReason))
                {
                    _owed.Remove(g.Id);
                    paidTotal = Add(paidTotal, owed);
                }
            }
            int paid = 0;
            int unpaid = 0;
            foreach (GuardRecord g in _guards.Guards)
            {
                if (g.DailyWage <= 0)
                {
                    continue;
                }
                if (Pay(g.DailyWage, DailyReason))
                {
                    paid++;
                    paidTotal = Add(paidTotal, g.DailyWage);
                }
                else
                {
                    _owed.TryGetValue(g.Id, out long owed);
                    _owed[g.Id] = Add(owed, g.DailyWage);
                }
            }
            foreach (GuardRecord g in _guards.Guards)
            {
                if (IsUnpaid(g.Id))
                {
                    unpaid++;
                }
            }
            if (unpaid > 0)
            {
                GameLog.Warning(LogCategory, "Day " + payDay + " guard wages: not enough money, " + unpaid + " guard(s) unpaid, $" + TotalOwed + " owed.");
            }
            else if (paidTotal > 0)
            {
                GameLog.Info(LogCategory, "Day " + payDay + " guard wages: paid $" + paidTotal + " to " + paid + " guard(s).");
            }
            return true;
        }

        /// <summary>Puts saved wages back (STEP 107 loading): the last day handled and what each guard is owed.</summary>
        public void Restore(int paidThroughDay, IEnumerable<KeyValuePair<GameId, long>> owed)
        {
            _owed.Clear();
            PaidThroughDay = Math.Max(0, paidThroughDay);
            if (owed != null)
            {
                foreach (KeyValuePair<GameId, long> pair in owed)
                {
                    if (pair.Value > 0)
                    {
                        _owed[pair.Key] = pair.Value;
                    }
                }
            }
        }

        /// <summary>A new game: nothing owed, the days before today count as paid.</summary>
        public void ResetToNewGame()
        {
            _owed.Clear();
            PaidThroughDay = Math.Max(0, _currentDay() - 1);
        }

        private bool Pay(long amount, string reason) =>
            _wallet.CanAfford(amount) && _wallet.TrySpend(_newTransactionId(), amount, reason) == MoneyResult.Success;

        private void DropFired()
        {
            var gone = new List<GameId>();
            foreach (GameId id in _owed.Keys)
            {
                if (!_guards.Contains(id))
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
    }
}
