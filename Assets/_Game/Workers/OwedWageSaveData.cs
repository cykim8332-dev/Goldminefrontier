using System;

namespace GoldMineFrontier.Workers
{
    /// <summary>Saved unpaid wages of one worker (STEP 060). (밀린 급여 저장 데이터 한 줄)</summary>
    [Serializable]
    public sealed class OwedWageSaveData
    {
        public long workerId;
        public long amount;
    }
}
