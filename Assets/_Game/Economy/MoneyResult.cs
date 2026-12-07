namespace GoldMineFrontier.Economy
{
    /// <summary>
    /// Outcome of a wallet transaction (STEP 040). Anything but Success means the balance did not change.
    /// (자금 거래 결과: Success 외에는 잔액이 바뀌지 않았다는 뜻)
    /// </summary>
    public enum MoneyResult
    {
        /// <summary>Done: balance changed and MoneyChangedEvent was published.</summary>
        Success = 0,

        /// <summary>Not enough money. Normal in play (show "not enough money"); the same transaction id may be retried later.</summary>
        InsufficientFunds = 1,

        /// <summary>Amount was 0, negative or above Money.MaxAmount (a bug in the caller).</summary>
        InvalidAmount = 2,

        /// <summary>The balance would pass the wallet's maximum.</summary>
        ExceedsMaximum = 3,

        /// <summary>This transaction id was already processed (double tap, repeated event...). Nothing happened again.</summary>
        DuplicateTransaction = 4,

        /// <summary>The id is missing or not a Transaction id.</summary>
        InvalidTransactionId = 5,

        /// <summary>No reason text was given (every change must say why, for logs and statistics).</summary>
        MissingReason = 6,
    }
}
