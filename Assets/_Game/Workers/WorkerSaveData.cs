using System;

namespace GoldMineFrontier.Workers
{
    /// <summary>
    /// Saved data of one worker (inside <see cref="WorkerRosterSaveData"/>). The type card is saved by its key.
    /// (광부 한 명의 저장 데이터: ID·이름·유형 카드 키·능력치·급여·경험치·피로도)
    /// </summary>
    [Serializable]
    public sealed class WorkerSaveData
    {
        /// <summary>Worker id number.</summary>
        public long id;
        public string name;
        public string typeId;
        public int strength;
        public int endurance;
        public int skill;
        public int technique;
        public long dailySalary;
        public long experience;
        public int fatigue;

        /// <summary>Skill when hired (version 2, STEP 067).</summary>
        public int startSkill;

        /// <summary>Ore mined since hired, kg (version 2, STEP 067).</summary>
        public long minedKilograms;

        /// <summary>Who the worker looks like (version 3, STEP 114); 0 = not chosen yet.</summary>
        public int person;
    }
}
