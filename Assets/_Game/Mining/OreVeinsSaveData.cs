using System;
using System.Collections.Generic;

namespace GoldMineFrontier.Mining
{
    /// <summary>
    /// Save data for <see cref="OreVeins"/> (section "mining.veins", version 2 — STEP 071 adds each vein's excavator).
    /// (광맥 저장 데이터: 광맥 목록)
    /// </summary>
    [Serializable]
    public sealed class OreVeinsSaveData
    {
        public List<VeinSaveData> veins = new List<VeinSaveData>();
    }
}
