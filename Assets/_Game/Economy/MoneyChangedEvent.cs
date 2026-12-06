using GoldMineFrontier.Core;

namespace GoldMineFrontier.Economy
{
    /// <summary>
    /// The player's money changed. Published only by the Wallet (STEP 040) after the change is final.
    /// The HUD listens to this instead of reading the wallet every frame.
    /// (자금 변경 알림: 이전·이후 금액, 거래 ID, 사유)
    /// </summary>
    public readonly struct MoneyChangedEvent : IGameEvent
    {
        public MoneyChangedEvent(long oldBalance, long newBalance, GameId transactionId, string reason)
        {
            OldBalance = oldBalance;
            NewBalance = newBalance;
            TransactionId = transactionId;
            Reason = reason;
        }

        public long OldBalance { get; }

        public long NewBalance { get; }

        /// <summary>NewBalance - OldBalance (positive = income, negative = spending).</summary>
        public long Delta => NewBalance - OldBalance;

        /// <summary>The transaction that caused the change (EntityKind.Transaction).</summary>
        public GameId TransactionId { get; }

        /// <summary>Short machine-readable cause, e.g. "sale.gold", "wage", "purchase.equipment".</summary>
        public string Reason { get; }

        public override string ToString() => "Money " + OldBalance + " -> " + NewBalance + " (" + Reason + ", " + TransactionId + ")";
    }
}
