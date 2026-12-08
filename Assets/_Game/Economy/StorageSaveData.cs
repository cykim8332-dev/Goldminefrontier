using System;
using System.Collections.Generic;

namespace GoldMineFrontier.Economy
{
    /// <summary>
    /// One storage, as saved (STEP 042): Storage id number, name and its resources.
    /// (저장소 하나: Storage ID 번호·이름·자원 목록)
    /// </summary>
    [Serializable]
    public sealed class StorageSaveData
    {
        /// <summary>Number of the Storage GameId.</summary>
        public long id;

        public string name;

        public List<StockSaveData> stocks = new List<StockSaveData>();
    }
}
