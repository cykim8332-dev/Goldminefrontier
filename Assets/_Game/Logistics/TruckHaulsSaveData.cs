using System;
using System.Collections.Generic;

namespace GoldMineFrontier.Logistics
{
    /// <summary>The Auto haul switches in a save (STEP 080, key "logistics.hauls"): the trucks switched on. (자동 운송 켜짐 저장 형식)</summary>
    [Serializable]
    public sealed class TruckHaulsSaveData
    {
        public List<long> autoTrucks = new List<long>();
    }
}
