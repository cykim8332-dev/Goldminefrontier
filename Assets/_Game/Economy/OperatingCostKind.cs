namespace GoldMineFrontier.Economy
{
    /// <summary>What a daily operating cost is for (STEP 087). Wages are paid by the payroll, not here. (운영비 종류)</summary>
    public enum OperatingCostKind
    {
        /// <summary>Equipment upkeep, a fixed amount per machine per day (working or not).</summary>
        Equipment = 0,

        /// <summary>Building operating cost, a fixed amount per building per day.</summary>
        Building = 1,

        /// <summary>Power used by the crusher and the gold plant, by the tonnes they processed.</summary>
        Power = 2,
    }
}
