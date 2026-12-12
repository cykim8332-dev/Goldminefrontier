namespace GoldMineFrontier.Processing
{
    /// <summary>What the gold processing plant is doing (STEP 084). (금 가공 시설 상태: 꺼짐 · 광석 없음 · 창고 가득 · 작동)</summary>
    public enum GoldPlantState
    {
        /// <summary>Switched off in the plant window.</summary>
        Off = 0,

        /// <summary>On, but the crusher output holds no crushed ore.</summary>
        NoOre = 1,

        /// <summary>On, but the gold vault has no room for the next batch's gold (waiting is finished in STEP 085).</summary>
        VaultFull = 2,

        /// <summary>On and extracting gold.</summary>
        Processing = 3,
    }
}
