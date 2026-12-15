using System;

namespace GoldMineFrontier.Workers
{
    /// <summary>One hired guard in the save file (STEP 107): who, wage, place at the post, health (or down since), wages owed. (경비원 한 명 저장 내용)</summary>
    [Serializable]
    public sealed class GuardSaveData
    {
        public long id;
        public string name;
        public long dailyWage;
        public int place;
        public int health;

        /// <summary>Game minute it went down, or -1 when standing.</summary>
        public long downSinceMinute = -1;

        /// <summary>Wages owed, dollars.</summary>
        public long owed;
    }
}
