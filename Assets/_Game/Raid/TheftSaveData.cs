using System;

namespace GoldMineFrontier.Raid
{
    /// <summary>One settled theft in the save file (STEP 107). Gold a thief still carried is saved as lost. (도난 기록 한 건 저장 내용)</summary>
    [Serializable]
    public sealed class TheftSaveData
    {
        public long thiefId;
        public long stolen;
        public long recovered;
        public long returning;
        public long lost;
        public int outcome;
        public long stealTransactionId;
        public long storageId;
    }
}
