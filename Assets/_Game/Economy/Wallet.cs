using System;
using System.Collections.Generic;
using GoldMineFrontier.Core;
using UnityEngine;

namespace GoldMineFrontier.Economy
{
    /// <summary>
    /// The player's money — the ONLY place the balance changes (STEP 040, rule 32). Pure C#, fully testable.
    /// Every change needs a Transaction id, a positive whole-dollar amount and a reason. A transaction id is applied
    /// at most once (double taps and repeated events cannot pay twice). A failed change leaves everything as it was
    /// and is not remembered, so the same id can be retried (e.g. after earning more money).
    /// After every successful change a <see cref="MoneyChangedEvent"/> is published.
    /// Saves as section "economy.wallet".
    /// (플레이어 자금. 잔액이 바뀌는 유일한 곳: 거래 번호·금액·사유 필수, 같은 거래는 한 번만, 실패하면 그대로)
    /// </summary>
    public sealed class Wallet : ISaveable
    {
        /// <summary>
        /// How many processed transaction ids are remembered. Older ones are forgotten to keep memory and saves small;
        /// a forgotten (very old) id is still refused as a duplicate.
        /// </summary>
        public const int RememberedTransactions = 4096;

        private const string LogCategory = "Economy";

        private readonly EventBus _events;
        private readonly long _startingBalance;
        private readonly HashSet<long> _processed = new HashSet<long>();
        private readonly Queue<long> _processedOrder = new Queue<long>();
        private long _forgottenUpTo;

        /// <param name="events">Bus for MoneyChangedEvent (null = no events, e.g. in calculations).</param>
        /// <param name="startingBalance">Money at the start of a new game (whole dollars).</param>
        /// <param name="maxBalance">Highest allowed balance (at most Money.MaxAmount).</param>
        public Wallet(EventBus events, long startingBalance, long maxBalance)
        {
            if (!Money.IsValidAmount(maxBalance) || maxBalance == 0)
            {
                throw new ArgumentOutOfRangeException(nameof(maxBalance), "Max balance must be $1 to " + Money.Format(Money.MaxAmount) + ".");
            }
            if (!Money.IsValidAmount(startingBalance) || startingBalance > maxBalance)
            {
                throw new ArgumentOutOfRangeException(nameof(startingBalance), "Starting balance must be $0 to the max balance.");
            }
            _events = events;
            _startingBalance = startingBalance;
            MaxBalance = maxBalance;
            Balance = startingBalance;
        }

        /// <summary>Money now, in whole dollars (never negative, never above <see cref="MaxBalance"/>).</summary>
        public long Balance { get; private set; }

        /// <summary>Highest allowed balance.</summary>
        public long MaxBalance { get; }

        /// <summary>Number of processed transaction ids currently remembered.</summary>
        public int RememberedCount => _processed.Count;

        public string SaveKey => "economy.wallet";

        public int SaveDataVersion => 1;

        /// <summary>True if <paramref name="cost"/> is a valid amount the player can pay now.</summary>
        public bool CanAfford(long cost) => Money.IsValidAmount(cost) && cost <= Balance;

        /// <summary>True if this transaction was already applied (or is too old to accept).</summary>
        public bool IsProcessed(GameId transactionId) =>
            _processed.Contains(transactionId.Value) || (transactionId.Value > 0 && transactionId.Value <= _forgottenUpTo);

        /// <summary>Adds money (sales, rewards). Fails without change if the balance would pass the maximum.</summary>
        public MoneyResult TryAdd(GameId transactionId, long amount, string reason)
        {
            MoneyResult check = Check(transactionId, amount, reason);
            if (check != MoneyResult.Success)
            {
                return Report(check, "add", transactionId, amount, reason);
            }
            if (!Money.TryAdd(Balance, amount, out long newBalance) || newBalance > MaxBalance)
            {
                return Report(MoneyResult.ExceedsMaximum, "add", transactionId, amount, reason);
            }
            Apply(transactionId, newBalance, reason);
            return MoneyResult.Success;
        }

        /// <summary>Takes money (purchases, wages, costs). Fails without change if there is not enough.</summary>
        public MoneyResult TrySpend(GameId transactionId, long amount, string reason)
        {
            MoneyResult check = Check(transactionId, amount, reason);
            if (check != MoneyResult.Success)
            {
                return Report(check, "spend", transactionId, amount, reason);
            }
            if (!Money.TrySubtract(Balance, amount, out long newBalance))
            {
                return Report(MoneyResult.InsufficientFunds, "spend", transactionId, amount, reason);
            }
            Apply(transactionId, newBalance, reason);
            return MoneyResult.Success;
        }

        private MoneyResult Check(GameId transactionId, long amount, string reason)
        {
            if (!transactionId.IsValid || transactionId.Kind != EntityKind.Transaction)
            {
                return MoneyResult.InvalidTransactionId;
            }
            if (string.IsNullOrWhiteSpace(reason))
            {
                return MoneyResult.MissingReason;
            }
            if (amount <= 0 || amount > Money.MaxAmount)
            {
                return MoneyResult.InvalidAmount;
            }
            if (IsProcessed(transactionId))
            {
                return MoneyResult.DuplicateTransaction;
            }
            return MoneyResult.Success;
        }

        private void Apply(GameId transactionId, long newBalance, string reason)
        {
            long old = Balance;
            Remember(transactionId.Value);
            Balance = newBalance;
            _events?.Publish(new MoneyChangedEvent(old, newBalance, transactionId, reason)); // after the change is final
        }

        private void Remember(long number)
        {
            _processed.Add(number);
            _processedOrder.Enqueue(number);
            while (_processedOrder.Count > RememberedTransactions)
            {
                long oldest = _processedOrder.Dequeue();
                _processed.Remove(oldest);
                _forgottenUpTo = Math.Max(_forgottenUpTo, oldest);
            }
        }

        private MoneyResult Report(MoneyResult result, string action, GameId transactionId, long amount, string reason)
        {
            // Not enough money is a normal game situation; everything else points to a bug in the caller.
            if (result != MoneyResult.InsufficientFunds)
            {
                GameLog.Warning(LogCategory, "Refused to " + action + " " + amount + " (" + reason + ", " + transactionId + "): " + result + ".");
            }
            return result;
        }

        // ---------- Saving (ISaveable) ----------

        public WalletSaveData CaptureState()
        {
            return new WalletSaveData
            {
                balance = Balance,
                recentTransactions = new List<long>(_processedOrder),
                forgottenUpTo = _forgottenUpTo,
            };
        }

        public string CaptureJson() => JsonUtility.ToJson(CaptureState());

        public bool TryValidateJson(string json, int version, out string error)
        {
            return TryParse(json, version, out _, out error);
        }

        public void RestoreJson(string json, int version)
        {
            if (!TryParse(json, version, out WalletSaveData data, out string error))
            {
                throw new InvalidOperationException("RestoreJson called with invalid data: " + error);
            }
            Balance = data.balance;
            _processed.Clear();
            _processedOrder.Clear();
            foreach (long n in data.recentTransactions)
            {
                _processed.Add(n);
                _processedOrder.Enqueue(n);
            }
            _forgottenUpTo = data.forgottenUpTo;
        }

        public void ResetToNewGame()
        {
            Balance = _startingBalance;
            _processed.Clear();
            _processedOrder.Clear();
            _forgottenUpTo = 0;
        }

        private bool TryParse(string json, int version, out WalletSaveData data, out string error)
        {
            data = null;
            if (version != SaveDataVersion)
            {
                error = "Unsupported wallet data version " + version + " (this game reads " + SaveDataVersion + ").";
                return false;
            }
            if (string.IsNullOrWhiteSpace(json))
            {
                error = "Wallet data is empty.";
                return false;
            }
            try
            {
                data = JsonUtility.FromJson<WalletSaveData>(json);
            }
            catch (ArgumentException e)
            {
                error = "Wallet data is not valid JSON: " + e.Message;
                return false;
            }
            if (data == null)
            {
                error = "Wallet data is missing.";
                return false;
            }
            if (!Money.IsValidAmount(data.balance) || data.balance > MaxBalance)
            {
                error = "Balance " + data.balance + " is outside $0 to " + Money.Format(MaxBalance) + ".";
                return false;
            }
            if (data.forgottenUpTo < 0)
            {
                error = "Forgotten transaction number cannot be negative.";
                return false;
            }
            data.recentTransactions = data.recentTransactions ?? new List<long>();
            if (data.recentTransactions.Count > RememberedTransactions)
            {
                error = "Too many remembered transactions (" + data.recentTransactions.Count + ").";
                return false;
            }
            var seen = new HashSet<long>();
            foreach (long n in data.recentTransactions)
            {
                if (n <= 0 || !seen.Add(n))
                {
                    error = "Transaction number " + n + " is invalid or repeated.";
                    return false;
                }
            }
            error = null;
            return true;
        }
    }
}
