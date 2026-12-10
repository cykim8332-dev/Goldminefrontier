using GoldMineFrontier.Core;

namespace GoldMineFrontier.Workers
{
    /// <summary>A miner changed what it is doing (STEP 063). Forced = an emergency stop (unpaid, stop) rather than a normal change.</summary>
    public readonly struct MinerActivityChangedEvent : IGameEvent
    {
        public MinerActivityChangedEvent(GameId workerId, MinerActivity from, MinerActivity to, bool forced)
        {
            WorkerId = workerId;
            From = from;
            To = to;
            Forced = forced;
        }

        public GameId WorkerId { get; }

        public MinerActivity From { get; }

        public MinerActivity To { get; }

        public bool Forced { get; }

        public override string ToString() => "Miner " + WorkerId + " " + From + " -> " + To + (Forced ? " (forced)" : "");
    }
}
