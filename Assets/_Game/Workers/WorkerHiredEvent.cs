using GoldMineFrontier.Core;

namespace GoldMineFrontier.Workers
{
    /// <summary>
    /// A candidate was hired (STEP 057): sent once per hire, after the money was paid, the worker added and the candidate removed.
    /// (광부 채용 완료: 비용 지급·광부 등록·후보 제거 후 한 번)
    /// </summary>
    public readonly struct WorkerHiredEvent : IGameEvent
    {
        public WorkerHiredEvent(GameId candidateId, GameId workerId, long hireCost, GameId transactionId)
        {
            CandidateId = candidateId;
            WorkerId = workerId;
            HireCost = hireCost;
            TransactionId = transactionId;
        }

        public GameId CandidateId { get; }

        /// <summary>The new worker's id.</summary>
        public GameId WorkerId { get; }

        /// <summary>Dollars paid.</summary>
        public long HireCost { get; }

        /// <summary>The payment's transaction id (<see cref="GameId.None"/> when the hire was free).</summary>
        public GameId TransactionId { get; }

        public override string ToString() => "Hired " + CandidateId + " as " + WorkerId + " for $" + HireCost;
    }
}
