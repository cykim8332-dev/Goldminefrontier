namespace GoldMineFrontier.Stats
{
    /// <summary>
    /// How a money change counts in the statistics (STEP 088, developer plan): sales are revenue, equipment purchases and hiring are
    /// investment (not in the profit), everything else is a running cost (wages, operating costs, fuel, repairs; refunds lower it).
    /// (돈 변화 분류: 매출·비용·투자·무시)
    /// </summary>
    public enum StatsMoneyKind
    {
        Ignore = 0,
        Revenue = 1,
        Cost = 2,
        Investment = 3,
    }
}
