using System;

namespace GoldMineFrontier.Stats
{
    /// <summary>Saved statistics (STEP 088, section "stats.daily", version 1): today and, if there is one, yesterday. (통계 저장 데이터)</summary>
    [Serializable]
    public sealed class StatsSaveData
    {
        public DailyStats today;
        public bool hasYesterday;
        public DailyStats yesterday;
    }
}
