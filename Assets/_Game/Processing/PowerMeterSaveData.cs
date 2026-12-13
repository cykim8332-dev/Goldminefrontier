using System;

namespace GoldMineFrontier.Processing
{
    /// <summary>Saved power meter (STEP 087, section "processing.power", version 1). (전력 계량기 저장 데이터)</summary>
    [Serializable]
    public sealed class PowerMeterSaveData
    {
        public long milliDollars;
    }
}
