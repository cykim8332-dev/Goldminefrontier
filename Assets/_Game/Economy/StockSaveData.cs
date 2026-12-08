using System;

namespace GoldMineFrontier.Economy
{
    /// <summary>
    /// One resource in one storage, as saved (STEP 042): type number, capacity and amount in base units (kg, mg, mL).
    /// (저장소 한 곳의 자원 하나: 종류 번호·용량·수량, 기본 단위)
    /// </summary>
    [Serializable]
    public sealed class StockSaveData
    {
        /// <summary>ResourceType number.</summary>
        public int resource;

        public long capacity;

        public long amount;
    }
}
