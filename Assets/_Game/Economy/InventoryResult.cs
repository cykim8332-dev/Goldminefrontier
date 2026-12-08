namespace GoldMineFrontier.Economy
{
    /// <summary>
    /// Outcome of an inventory change (STEP 042). Anything but Success means nothing changed.
    /// (재고 변경 결과: Success 외에는 아무것도 바뀌지 않았다는 뜻)
    /// </summary>
    public enum InventoryResult
    {
        /// <summary>Done: stock changed and InventoryChangedEvent was published.</summary>
        Success = 0,

        /// <summary>Not enough of the resource in that storage. Normal in play; the same transaction id may be retried.</summary>
        NotEnoughStock = 1,

        /// <summary>Not enough free space (nothing was added — developer decision "all or nothing").
        /// Ask FreeSpace first and add only what fits. Normal in play; may be retried.</summary>
        NotEnoughSpace = 2,

        /// <summary>Amount was 0, negative or above ResourceUnits.MaxAmount (a bug in the caller).</summary>
        InvalidAmount = 3,

        /// <summary>This transaction id was already processed. Nothing happened again.</summary>
        DuplicateTransaction = 4,

        /// <summary>The id is missing or not a Transaction id.</summary>
        InvalidTransactionId = 5,

        /// <summary>No reason text was given.</summary>
        MissingReason = 6,

        /// <summary>No storage with that id.</summary>
        UnknownStorage = 7,

        /// <summary>That storage does not hold this resource (e.g. gold in an ore storage).</summary>
        ResourceNotStored = 8,

        /// <summary>A transfer named the same storage as source and destination (STEP 043).</summary>
        SameStorage = 9,

        /// <summary>STEP 050: an ore-only request (gold content) for a resource that is not ore.</summary>
        NotOre = 10,

        /// <summary>STEP 050: the ore batch or batch id is invalid.</summary>
        InvalidBatch = 11,
    }
}
