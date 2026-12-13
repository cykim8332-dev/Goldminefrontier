using System;

namespace GoldMineFrontier.Economy
{
    /// <summary>Saved operating cost ledger (STEP 087, section "economy.operating_costs", version 1). (운영비 장부 저장 데이터)</summary>
    [Serializable]
    public sealed class OperatingCostsSaveData
    {
        public int paidThroughDay;
        public long owed;
    }
}
