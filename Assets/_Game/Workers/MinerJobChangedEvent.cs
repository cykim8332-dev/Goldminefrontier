using GoldMineFrontier.Core;

namespace GoldMineFrontier.Workers
{
    /// <summary>A miner was given a work spot on a vein, or lost it (STEP 064).</summary>
    public readonly struct MinerJobChangedEvent : IGameEvent
    {
        public MinerJobChangedEvent(GameId workerId, GameId veinId, int spot, bool assigned)
        {
            WorkerId = workerId;
            VeinId = veinId;
            Spot = spot;
            Assigned = assigned;
        }

        public GameId WorkerId { get; }

        public GameId VeinId { get; }

        /// <summary>Work spot number on the vein (0 = first spot).</summary>
        public int Spot { get; }

        /// <summary>True = given the spot, false = the spot was freed (cancelled, fired, unpaid, vein changed).</summary>
        public bool Assigned { get; }

        public override string ToString() => "Miner " + WorkerId + (Assigned ? " assigned to " : " left ") + VeinId + " spot " + Spot;
    }
}
