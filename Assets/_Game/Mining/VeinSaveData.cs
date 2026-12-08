using System;
using System.Collections.Generic;

namespace GoldMineFrontier.Mining
{
    /// <summary>
    /// Saved state of one ore vein (inside <see cref="OreVeinsSaveData"/>). Amounts in kg.
    /// Grade, hardness and worker limit are read again from the vein card (definitionId).
    /// (광맥 하나의 저장 데이터: ID, 카드 키, 처음·남은·캔 양, 멈춤, 작업자 ID)
    /// </summary>
    [Serializable]
    public sealed class VeinSaveData
    {
        /// <summary>OreVein id number.</summary>
        public long id;
        public string definitionId;
        public long initialReserve;
        public long remaining;
        public long produced;
        public bool stopped;
        /// <summary>Worker id numbers on this vein, in the order they joined.</summary>
        public List<long> workers = new List<long>();
    }
}
