using System;

namespace GoldMineFrontier.Logistics
{
    /// <summary>One waiting transport request in a save (STEP 076). (운송 요청 저장 형식)</summary>
    [Serializable]
    public sealed class TransportRequestSaveData
    {
        public long id;
        public long fromStorageId;
        public long toStorageId;
        public int resource;
        public long amount;
        public int priority;
        public long createdMinute;
        public long order;
    }
}
