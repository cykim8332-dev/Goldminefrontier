using System;

namespace GoldMineFrontier.Processing
{
    /// <summary>The crusher switch in a save (STEP 083, key "processing.crusher"). (쇄석기 켜짐 저장 형식)</summary>
    [Serializable]
    public sealed class CrusherWorkSaveData
    {
        public bool on = true;
    }
}
