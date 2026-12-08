using System;
using System.Collections.Generic;

namespace GoldMineFrontier.Economy
{
    /// <summary>
    /// Remembers which Transaction ids were already applied, so the same request never runs twice
    /// (STEP 040 wallet, STEP 042 inventory). Keeps the most recent <see cref="Capacity"/> numbers;
    /// older numbers are forgotten to keep memory and saves small, and any number up to the highest
    /// forgotten one is still treated as processed.
    /// (처리한 거래 번호 기록: 같은 요청은 한 번만. 최근 번호만 기억하고 더 오래된 번호도 거절)
    /// </summary>
    public sealed class TransactionLog
    {
        private readonly HashSet<long> _processed = new HashSet<long>();
        private readonly Queue<long> _order = new Queue<long>();

        public TransactionLog(int capacity)
        {
            if (capacity <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(capacity), "Capacity must be at least 1.");
            }
            Capacity = capacity;
        }

        /// <summary>How many numbers are remembered at most.</summary>
        public int Capacity { get; }

        /// <summary>Numbers currently remembered.</summary>
        public int Count => _processed.Count;

        /// <summary>Highest number that was forgotten (0 if none).</summary>
        public long ForgottenUpTo { get; private set; }

        /// <summary>True if this number was applied before (or is older than what is remembered).</summary>
        public bool Contains(long number) => _processed.Contains(number) || (number > 0 && number <= ForgottenUpTo);

        /// <summary>Marks a number as applied. Call only after the change succeeded.</summary>
        public void Remember(long number)
        {
            if (!_processed.Add(number))
            {
                return;
            }
            _order.Enqueue(number);
            while (_order.Count > Capacity)
            {
                long oldest = _order.Dequeue();
                _processed.Remove(oldest);
                ForgottenUpTo = Math.Max(ForgottenUpTo, oldest);
            }
        }

        /// <summary>Remembered numbers, oldest first (for saving).</summary>
        public List<long> ToList() => new List<long>(_order);

        public void Clear()
        {
            _processed.Clear();
            _order.Clear();
            ForgottenUpTo = 0;
        }

        /// <summary>Checks saved data without changing anything. Null error = valid.</summary>
        public static string Validate(IList<long> numbers, long forgottenUpTo, int capacity)
        {
            if (forgottenUpTo < 0)
            {
                return "Forgotten transaction number cannot be negative.";
            }
            if (numbers == null)
            {
                return null;
            }
            if (numbers.Count > capacity)
            {
                return "Too many remembered transactions (" + numbers.Count + ").";
            }
            var seen = new HashSet<long>();
            foreach (long n in numbers)
            {
                if (n <= 0 || !seen.Add(n))
                {
                    return "Transaction number " + n + " is invalid or repeated.";
                }
            }
            return null;
        }

        /// <summary>Replaces the contents with validated saved data (see <see cref="Validate"/>).</summary>
        public void Restore(IList<long> numbers, long forgottenUpTo)
        {
            Clear();
            if (numbers != null)
            {
                foreach (long n in numbers)
                {
                    _processed.Add(n);
                    _order.Enqueue(n);
                }
            }
            ForgottenUpTo = forgottenUpTo;
        }
    }
}
