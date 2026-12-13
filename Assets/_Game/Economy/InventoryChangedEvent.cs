using GoldMineFrontier.Core;

namespace GoldMineFrontier.Economy
{
    /// <summary>
    /// The amount of one resource in one storage changed. Published only by the Inventory (STEP 042)
    /// after the change is final. A transfer between two storages publishes two of these with the same transaction id.
    /// (재고 변경 알림: 어느 저장소의 어떤 자원이 얼마에서 얼마로)
    /// </summary>
    public readonly struct InventoryChangedEvent : IGameEvent
    {
        public InventoryChangedEvent(GameId storageId, string resourceKey, long oldAmount, long newAmount, GameId transactionId, string reason = "")
        {
            StorageId = storageId;
            ResourceKey = resourceKey;
            OldAmount = oldAmount;
            NewAmount = newAmount;
            TransactionId = transactionId;
            Reason = reason ?? "";
        }

        /// <summary>The storage that changed (EntityKind.Storage).</summary>
        public GameId StorageId { get; }

        /// <summary>Which resource: ResourceUnits.Key (e.g. "ore", "crushed_ore", "gold", "fuel"). Amounts are base units (kg, mg, mL; STEP 041).</summary>
        public string ResourceKey { get; }

        public long OldAmount { get; }

        public long NewAmount { get; }

        /// <summary>NewAmount - OldAmount.</summary>
        public long Delta => NewAmount - OldAmount;

        /// <summary>The transaction that caused the change (EntityKind.Transaction).</summary>
        public GameId TransactionId { get; }

        /// <summary>Why it changed: the reason given to the Inventory (e.g. "mining", "Truck unloading", "crusher", "processing.gold"; STEP 088). Empty if none.</summary>
        public string Reason { get; }

        public override string ToString() => StorageId + " " + ResourceKey + " " + OldAmount + " -> " + NewAmount + " (" + TransactionId + ")";
    }
}
