using System;
using System.Collections.Generic;

namespace GoldMineFrontier.Construction
{
    /// <summary>The saved building list (STEP 090, section "construction.buildings", version 1). (저장된 건물 목록)</summary>
    [Serializable]
    public sealed class BuildingSaveData
    {
        public List<BuildingSaveEntry> buildings = new List<BuildingSaveEntry>();
    }
}
