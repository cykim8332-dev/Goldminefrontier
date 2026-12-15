using GoldMineFrontier.Core;

namespace GoldMineFrontier.Raid
{
    /// <summary>
    /// The written record of one theft (STEP 105): who, how much was taken, how much came back, how much still waits for room in the
    /// vault, how much was lost, and the outcome. Stolen = Recovered + Returning + Lost (+ the gold still carried while Carried).
    /// (도난 기록 한 줄: 누가·훔친 양·회수·회수 대기·손실·결과)
    /// </summary>
    public readonly struct TheftRecord
    {
        public TheftRecord(GameId thiefId, long stolen, long recovered, long returning, long lost, StolenGoldOutcome outcome,
            GameId stealTransactionId, GameId storageId)
        {
            ThiefId = thiefId;
            Stolen = stolen;
            Recovered = recovered;
            Returning = returning;
            Lost = lost;
            Outcome = outcome;
            StealTransactionId = stealTransactionId;
            StorageId = storageId;
        }

        public GameId ThiefId { get; }

        /// <summary>Gold taken out of the vault, milligrams.</summary>
        public long Stolen { get; }

        /// <summary>Gold put back into the vault so far, milligrams.</summary>
        public long Recovered { get; }

        /// <summary>Recovered gold still waiting for room in the vault, milligrams.</summary>
        public long Returning { get; }

        /// <summary>Gold lost for good (the thief got away), milligrams.</summary>
        public long Lost { get; }

        public StolenGoldOutcome Outcome { get; }

        /// <summary>The inventory transaction that took the gold out.</summary>
        public GameId StealTransactionId { get; }

        /// <summary>The gold storage it was taken from (and goes back to).</summary>
        public GameId StorageId { get; }

        /// <summary>Gold the thief still carries (only while Carried), milligrams.</summary>
        public long Carried => Outcome == StolenGoldOutcome.Carried ? Stolen : 0;

        public override string ToString() => ThiefId + " " + Outcome + ": stole " + ResourceUnits.Format(ResourceType.Gold, Stolen)
            + ", back " + ResourceUnits.Format(ResourceType.Gold, Recovered) + ", waiting " + ResourceUnits.Format(ResourceType.Gold, Returning)
            + ", lost " + ResourceUnits.Format(ResourceType.Gold, Lost);
    }
}
