using System;

namespace GoldMineFrontier.Processing
{
    /// <summary>The gold plant in a save (STEP 084, key "processing.gold_plant"). (금 가공 시설 저장 형식: 켜짐·자투리·누적)</summary>
    [Serializable]
    public sealed class GoldPlantWorkSaveData
    {
        public bool on = true;

        /// <summary>Gold remainder carried to the next batch, 1/1000 mg (0–999).</summary>
        public long carry;

        /// <summary>Gold made so far, mg.</summary>
        public long goldMade;

        /// <summary>Crushed ore processed so far, kg.</summary>
        public long oreProcessed;
    }
}
