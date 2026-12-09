using System;
using System.Collections.Generic;

namespace GoldMineFrontier.Workers
{
    /// <summary>
    /// Saved hiring market (section "workers.recruitment"): the candidates in list order, the day of the next new list and the
    /// random state, so the next lists come out exactly as they would have without saving. (채용 시장 저장 데이터)
    /// </summary>
    [Serializable]
    public sealed class RecruitmentSaveData
    {
        /// <summary><see cref="GoldMineFrontier.Core.GameRandom.State"/> stored bit for bit as a signed number.</summary>
        public long randomState;
        public int nextRefreshDay;
        public List<CandidateSaveData> candidates = new List<CandidateSaveData>();
    }
}
