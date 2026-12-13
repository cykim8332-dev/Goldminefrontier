namespace GoldMineFrontier.Economy
{
    /// <summary>
    /// Something that costs money to run (STEP 087). Domain systems register one with <see cref="OperatingCosts.AddSource"/>; at game
    /// midnight the ledger asks each for what is due and pays it (or records it as owed) — sources never touch the wallet.
    /// (운영비를 알려 주는 쪽: 자정에 낼 금액만 알려 주고 돈은 장부가 냄)
    /// </summary>
    public interface IOperatingCostSource
    {
        OperatingCostKind Kind { get; }

        /// <summary>Dollars due for <paramref name="days"/> finished day(s) (at least 1). A source that counts usage clears what it
        /// returns, so it is never billed twice; whatever is returned is either paid or kept as owed by the ledger.</summary>
        long TakeDueCost(int days);
    }
}
