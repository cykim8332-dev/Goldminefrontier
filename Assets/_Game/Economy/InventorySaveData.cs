using System;
using System.Collections.Generic;

namespace GoldMineFrontier.Economy
{
    /// <summary>
    /// Save data for the <see cref="Inventory"/> (section "economy.inventory", version 1).
    /// Ore batches with grade and source vein are added in STEP 050 (new version).
    /// (재고 저장 데이터: 저장소 목록, 최근 처리한 거래 번호, 잊은 번호 상한)
    /// </summary>
    [Serializable]
    public sealed class InventorySaveData
    {
        public List<StorageSaveData> storages = new List<StorageSaveData>();

        /// <summary>Recently processed Transaction id numbers, oldest first.</summary>
        public List<long> recentTransactions = new List<long>();

        /// <summary>Numbers up to this are treated as already processed.</summary>
        public long forgottenUpTo;
    }
}
