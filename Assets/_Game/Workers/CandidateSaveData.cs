using System;

namespace GoldMineFrontier.Workers
{
    /// <summary>
    /// Saved data of one hiring candidate (inside <see cref="RecruitmentSaveData"/>). The type card is saved by its key.
    /// (채용 후보 한 명의 저장 데이터: ID·이름·유형 카드 키·능력치·하루 급여·채용비)
    /// </summary>
    [Serializable]
    public sealed class CandidateSaveData
    {
        /// <summary>Candidate id number.</summary>
        public long id;
        public string name;
        public string typeId;
        public int strength;
        public int endurance;
        public int skill;
        public int technique;
        public long dailySalary;
        public long hireCost;
    }
}
