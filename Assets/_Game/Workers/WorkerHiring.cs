using System;
using GoldMineFrontier.Core;
using GoldMineFrontier.Economy;

namespace GoldMineFrontier.Workers
{
    /// <summary>
    /// Hiring a candidate from the market (STEP 057). The only place hiring happens.
    /// Order: check everything (candidate on the list, valid values, a free place under <see cref="MaxWorkers"/> (8), enough money)
    /// → pay the hire cost with one new transaction id (reason "hire.worker") → add the worker → remove the candidate → one
    /// <see cref="WorkerHiredEvent"/>. A refused hire changes nothing.
    /// The hire cost is taken only once per worker: a second tap finds the candidate already gone, and a hire started from inside
    /// another hire's events is refused (<see cref="HireResult.Busy"/>). If adding the worker failed after paying (should never
    /// happen — it is checked first), the money is paid back.
    /// (광부 채용 거래: 검사 → 비용 한 번 지급 → 광부 등록 → 후보 제거 → 알림. 실패하면 그대로, 연속 클릭에도 한 번만)
    /// </summary>
    public sealed class WorkerHiring
    {
        public const string PaymentReason = "hire.worker";
        public const string RefundReason = "hire.refund";

        private const string LogCategory = "Workers";

        private readonly RecruitmentMarket _market;
        private readonly WorkerRoster _roster;
        private readonly Wallet _wallet;
        private readonly Func<GameId> _newTransactionId;
        private readonly EventBus _events;
        private bool _busy;

        /// <param name="maxWorkers">Most hired workers at once, 1..<see cref="GoldMineFrontier.Data.WorkerRulesDefinition.MaxWorkersLimit"/>.</param>
        /// <param name="newTransactionId">Issues new Transaction ids for the payment.</param>
        /// <param name="events">Bus for <see cref="WorkerHiredEvent"/> (may be null in tests).</param>
        public WorkerHiring(RecruitmentMarket market, WorkerRoster roster, Wallet wallet, Func<GameId> newTransactionId, int maxWorkers, EventBus events)
        {
            if (maxWorkers < 1 || maxWorkers > Data.WorkerRulesDefinition.MaxWorkersLimit)
            {
                throw new ArgumentOutOfRangeException(nameof(maxWorkers), "Use 1 to " + Data.WorkerRulesDefinition.MaxWorkersLimit + " workers.");
            }
            _market = market ?? throw new ArgumentNullException(nameof(market));
            _roster = roster ?? throw new ArgumentNullException(nameof(roster));
            _wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));
            _newTransactionId = newTransactionId ?? throw new ArgumentNullException(nameof(newTransactionId));
            _events = events;
            MaxWorkers = maxWorkers;
        }

        /// <summary>The most workers the player can have hired at once.</summary>
        public int MaxWorkers { get; private set; }

        /// <summary>
        /// STEP 130 measuring only: raises the limit in memory for the crowd test (development builds and the editor; a normal build
        /// refuses). Never saved; the next start uses the rules card again. False when refused.
        /// </summary>
        public bool DevSetMaxWorkers(int maxWorkers)
        {
            if (!UnityEngine.Debug.isDebugBuild || maxWorkers < _roster.Count || maxWorkers < 1
                || maxWorkers > Data.WorkerRulesDefinition.MaxWorkersLimit)
            {
                return false;
            }
            MaxWorkers = maxWorkers;
            return true;
        }

        /// <summary>True while there is room for one more worker.</summary>
        public bool HasFreePlace => _roster.Count < MaxWorkers;

        /// <summary>What <see cref="TryHire"/> would answer now, without changing anything (for greying out the hire button).</summary>
        public HireResult CheckHire(GameId candidateId)
        {
            return Check(candidateId, out _);
        }

        /// <summary>
        /// Hires the candidate: pays its hire cost once, adds it as a worker with a new Worker id and removes it from the list.
        /// Anything but <see cref="HireResult.Success"/> changes nothing.
        /// </summary>
        public HireResult TryHire(GameId candidateId, out GameId workerId)
        {
            workerId = GameId.None;
            if (_busy)
            {
                GameLog.Warning(LogCategory, "Refused to hire " + candidateId + ": another hire is still being processed.");
                return HireResult.Busy;
            }
            _busy = true;
            try
            {
                return Hire(candidateId, out workerId);
            }
            finally
            {
                _busy = false;
            }
        }

        private HireResult Hire(GameId candidateId, out GameId workerId)
        {
            workerId = GameId.None;
            HireResult check = Check(candidateId, out WorkerCandidate candidate);
            if (check != HireResult.Success)
            {
                return check;
            }

            GameId transactionId = GameId.None;
            if (candidate.HireCost > 0)
            {
                transactionId = _newTransactionId();
                MoneyResult paid = _wallet.TrySpend(transactionId, candidate.HireCost, PaymentReason);
                if (paid != MoneyResult.Success)
                {
                    return paid == MoneyResult.InsufficientFunds ? HireResult.InsufficientFunds : HireResult.PaymentFailed;
                }
            }

            WorkerResult added = _roster.TryAddWorker(candidate.Type, candidate.Name, candidate.Stats, candidate.DailySalary, out GameId newWorker);
            if (added != WorkerResult.Success)
            {
                // Checked before paying, so this means a bug: give the money back so nothing is lost.
                GameLog.Error(LogCategory, "Paid for " + candidate + " but could not add the worker (" + added + "); paying it back.");
                if (candidate.HireCost > 0)
                {
                    _wallet.TryAdd(_newTransactionId(), candidate.HireCost, RefundReason);
                }
                return HireResult.InvalidCandidate;
            }

            _market.TryRemoveCandidate(candidateId);
            workerId = newWorker;
            GameLog.Info(LogCategory, "Hired " + candidate.Name + " (" + candidate.Type.DisplayName + ") as " + newWorker + " for $" + candidate.HireCost + ".");
            _events?.Publish(new WorkerHiredEvent(candidateId, newWorker, candidate.HireCost, transactionId));
            return HireResult.Success;
        }

        private HireResult Check(GameId candidateId, out WorkerCandidate candidate)
        {
            if (!_market.TryGet(candidateId, out candidate))
            {
                return HireResult.CandidateNotAvailable;
            }
            if (!candidate.IsValid || _roster.CanAddWorker(candidate.Type, candidate.Name, candidate.Stats, candidate.DailySalary) != WorkerResult.Success)
            {
                return HireResult.InvalidCandidate;
            }
            if (!HasFreePlace)
            {
                return HireResult.RosterFull;
            }
            if (candidate.HireCost > 0 && !_wallet.CanAfford(candidate.HireCost))
            {
                return HireResult.InsufficientFunds;
            }
            return HireResult.Success;
        }
    }
}
