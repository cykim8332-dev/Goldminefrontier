namespace GoldMineFrontier.Stats
{
    /// <summary>
    /// What held production up in one game minute (STEP 088, see <see cref="BottleneckRules"/>). Numbers fixed; new ones go at the end.
    /// (병목 종류: 1분 동안 생산을 막은 것)
    /// </summary>
    public enum Bottleneck
    {
        /// <summary>Nothing is waiting on another stage.</summary>
        None = 0,
        /// <summary>The crusher waits for ore and the ore storage is (almost) empty: dig more ore.</summary>
        Mining = 1,
        /// <summary>The crusher waits for ore while the ore storage has some: more trucks or drivers.</summary>
        Hauling = 2,
        /// <summary>The crusher hopper is full, so trucks wait to unload.</summary>
        CrusherFull = 3,
        /// <summary>The crusher output is full: the gold plant cannot keep up.</summary>
        PlantSlow = 4,
        /// <summary>The gold vault is full: sell gold.</summary>
        VaultFull = 5,
        /// <summary>The crusher is switched off.</summary>
        CrusherOff = 6,
        /// <summary>The gold plant is switched off.</summary>
        PlantOff = 7,
    }
}
