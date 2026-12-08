namespace GoldMineFrontier.Data
{
    /// <summary>
    /// Kind of building. Stored in assets: only append new values.
    /// (건물 종류. 새 종류는 끝에 추가)
    /// </summary>
    public enum BuildingCategory
    {
        GoldVault = 0,
        OreStorage = 1,
        Crusher = 2,
        GoldProcessing = 3,
        GuardPost = 4,

        /// <summary>Holds diesel for equipment (STEP 042).</summary>
        FuelTank = 5,
    }
}
