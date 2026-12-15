using GoldMineFrontier.Core;

namespace GoldMineFrontier.Raid
{
    /// <summary>
    /// Gold one thief carries (STEP 104): how much (milligrams), the transaction that took it out of the vault and which storage it
    /// came from (STEP 105 puts it back there or writes it off). (도둑 한 명이 들고 있는 금: 양·거래 번호·가져온 창고)
    /// </summary>
    public readonly struct StolenGold
    {
        public StolenGold(GameId thiefId, long milligrams, GameId transactionId, GameId storageId)
        {
            ThiefId = thiefId;
            Milligrams = milligrams;
            TransactionId = transactionId;
            StorageId = storageId;
        }

        public GameId ThiefId { get; }

        public long Milligrams { get; }

        /// <summary>The inventory transaction that took the gold out of the vault.</summary>
        public GameId TransactionId { get; }

        /// <summary>The gold storage it was taken from.</summary>
        public GameId StorageId { get; }

        public override string ToString() => ThiefId + " carries " + ResourceUnits.Format(ResourceType.Gold, Milligrams) + " (" + TransactionId + ")";
    }
}
