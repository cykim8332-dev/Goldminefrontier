namespace GoldMineFrontier.Processing
{
    /// <summary>What the crusher is doing (STEP 083). (쇄석기 상태: 꺼짐 · 광석 없음 · 출구 가득 · 작동)</summary>
    public enum CrusherState
    {
        /// <summary>Switched off in the crusher window.</summary>
        Off = 0,

        /// <summary>On, but the hopper holds no raw ore.</summary>
        NoOre = 1,

        /// <summary>On, but the crushed-ore output is full.</summary>
        OutputFull = 2,

        /// <summary>On and crushing raw ore into crushed ore.</summary>
        Crushing = 3,
    }
}
