using System;
using System.Collections.Generic;

namespace GoldMineFrontier.Workers
{
    /// <summary>Saved payroll (STEP 060): the last game day already paid and unpaid wages. (급여 저장 데이터)</summary>
    [Serializable]
    public sealed class PayrollSaveData
    {
        public int paidThroughDay;
        public List<OwedWageSaveData> owed = new List<OwedWageSaveData>();
    }
}
