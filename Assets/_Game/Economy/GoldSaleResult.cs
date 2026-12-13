namespace GoldMineFrontier.Economy
{
    /// <summary>Result of a gold sale (STEP 086). Anything but Success means nothing changed. (금 판매 결과)</summary>
    public enum GoldSaleResult
    {
        Success = 0,

        /// <summary>Zero, negative or not a whole number of dollars' worth (see <see cref="GoldSale.StepMilligrams"/>).</summary>
        InvalidAmount = 1,

        /// <summary>The vault holds less gold than asked for.</summary>
        NotEnoughGold = 2,

        /// <summary>The money would pass the wallet maximum.</summary>
        WalletFull = 3,

        /// <summary>This sale was already done (the same transaction id).</summary>
        DuplicateTransaction = 4,

        /// <summary>No gold vault, or a bad transaction id.</summary>
        NoVault = 5,

        /// <summary>The inventory or wallet refused; nothing changed (a bug — see the log).</summary>
        Failed = 6,
    }
}
