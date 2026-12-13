using System;
using System.Collections.Generic;

namespace GoldMineFrontier.Stats
{
    /// <summary>
    /// One game day of statistics (STEP 088). Amounts in base units: ore kg, gold mg, money whole dollars. Also its own save form
    /// (inside <see cref="StatsSaveData"/>), so the fields are public and lower case like other save data.
    /// (하루 통계: 채굴·운송·가공·금·매출·비용·투자·광부·장비 가동)
    /// </summary>
    [Serializable]
    public sealed class DailyStats
    {
        /// <summary>Game day (1 = first day).</summary>
        public int day = 1;

        /// <summary>Raw ore dug from veins, kg.</summary>
        public long minedKg;

        /// <summary>Raw ore trucks unloaded into the crusher hopper, kg.</summary>
        public long hauledKg;

        /// <summary>Ore the crusher crushed, kg.</summary>
        public long crushedKg;

        /// <summary>Crushed ore the gold plant processed, kg.</summary>
        public long processedKg;

        /// <summary>Gold the plant put in the vault, mg.</summary>
        public long goldMg;

        /// <summary>Money from sales (gold), $.</summary>
        public long revenue;

        /// <summary>Running costs: wages, operating costs, fuel, repairs, less their refunds, $.</summary>
        public long costs;

        /// <summary>Equipment purchases and hiring fees, less refunds, $ (not in the profit).</summary>
        public long investment;

        /// <summary>Game minutes summed over every owned machine (one machine for an hour = 60).</summary>
        public long equipmentMinutes;

        /// <summary>Of <see cref="equipmentMinutes"/>, the minutes a machine was running (excavator digging, truck driving or working).</summary>
        public long runningMinutes;

        /// <summary>Workers (id numbers) who dug ore this day.</summary>
        public List<long> miners = new List<long>();

        /// <summary>Revenue − running costs, $ (investment left out).</summary>
        public long NetProfit => revenue - costs;

        /// <summary>Workers who dug ore this day.</summary>
        public int MinerCount => miners != null ? miners.Count : 0;

        /// <summary>Ore dug per miner who dug this day, kg (0 without miners).</summary>
        public long KilogramsPerMiner => MinerCount > 0 ? minedKg / MinerCount : 0;

        /// <summary>True once a machine was owned during the day (otherwise there is no running rate).</summary>
        public bool HasEquipment => equipmentMinutes > 0;

        /// <summary>Share of machine time spent running, whole percent rounded down (0 without machines).</summary>
        public int RunningPercent => equipmentMinutes > 0 ? (int)(runningMinutes * 100 / equipmentMinutes) : 0;
    }
}
