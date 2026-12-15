using GoldMineFrontier.Core;

namespace GoldMineFrontier.Workers
{
    /// <summary>A guard was hired (STEP 100): published once by <see cref="GuardHiring"/> after paying. (경비원 고용 알림)</summary>
    public readonly struct GuardHiredEvent : IGameEvent
    {
        public GuardHiredEvent(GameId guardId, string name, long cost, GameId transactionId)
        {
            GuardId = guardId;
            Name = name;
            Cost = cost;
            TransactionId = transactionId;
        }

        public GameId GuardId { get; }
        public string Name { get; }

        /// <summary>Hiring fee paid, $.</summary>
        public long Cost { get; }

        public GameId TransactionId { get; }

        public override string ToString() => "Hired guard " + Name + " " + GuardId + " for $" + Cost;
    }
}
