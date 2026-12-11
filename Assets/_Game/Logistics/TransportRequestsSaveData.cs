using System;
using System.Collections.Generic;

namespace GoldMineFrontier.Logistics
{
    /// <summary>The transport request list in a save (STEP 076, key "logistics.requests"). (운송 요청 목록 저장 형식)</summary>
    [Serializable]
    public sealed class TransportRequestsSaveData
    {
        public bool autoEnabled = true;
        public long nextOrder;
        public List<TransportRequestSaveData> requests = new List<TransportRequestSaveData>();
    }
}
