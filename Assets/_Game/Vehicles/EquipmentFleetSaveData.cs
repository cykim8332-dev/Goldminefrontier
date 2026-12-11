using System;
using System.Collections.Generic;

namespace GoldMineFrontier.Vehicles
{
    /// <summary>All owned equipment in a save (STEP 069, key "vehicles.fleet"). (보유 장비 저장 형식)</summary>
    [Serializable]
    public sealed class EquipmentFleetSaveData
    {
        public List<EquipmentSaveData> equipment = new List<EquipmentSaveData>();
    }
}
