using System;

namespace GoldMineFrontier.Vehicles
{
    /// <summary>One piece of equipment in a save (STEP 069; ids saved as their number). (장비 한 대 저장 형식)</summary>
    [Serializable]
    public sealed class EquipmentSaveData
    {
        public long id;
        public string modelId;
        public long tankStorageId;
        public long durabilityFine;
        public long operatorId;
        public int state;
        public float x;
        public float z;
        public float heading;
        public int upgradeLevel;
    }
}
