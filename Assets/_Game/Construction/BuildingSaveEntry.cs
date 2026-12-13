using System;

namespace GoldMineFrontier.Construction
{
    /// <summary>One building in the save (STEP 090, section "construction.buildings"). (저장된 건물 한 동)</summary>
    [Serializable]
    public sealed class BuildingSaveEntry
    {
        public long id;
        public string card;
        public int cellX;
        public int cellZ;
        public int rotation;
        public int upgradeLevel;
        public long storageId; // 0 = none
    }
}
