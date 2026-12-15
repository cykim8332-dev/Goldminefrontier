using System;

namespace GoldMineFrontier.Raid
{
    /// <summary>
    /// The raid section of the save file (STEP 107, "raid.state" — developer decision: the raid planned for today and its warning,
    /// the last raid day, the vault doors and the theft records with gold waiting to go back; thieves are not saved).
    /// (습격 저장 구역: 예정·경고·마지막 습격일·창고 문·도난 기록)
    /// </summary>
    [Serializable]
    public sealed class RaidSaveData
    {
        public int lastRaidDay;

        /// <summary>0 = none, 1 = planned, 2 = warning (a raid going on is not kept).</summary>
        public int state;
        public int planDay;
        public long planArriveMinute;
        public long planWarnMinute;
        public int planSide;
        public int planThieves;

        /// <summary>Broken door of each gold vault, in vault order.</summary>
        public bool[] doorsBroken = new bool[0];
        public TheftSaveData[] thefts = new TheftSaveData[0];
    }
}
