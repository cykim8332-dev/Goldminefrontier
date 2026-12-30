namespace GoldMineFrontier.UI
{
    /// <summary>How the crew list is ordered (STEP 122). (Crew 목록 정렬 기준: 고용 순서·채굴력·급여·피로도)</summary>
    public enum CrewSortKey
    {
        /// <summary>The order they were hired (the start, and after tapping the chosen sort again).</summary>
        Hired = 0,

        /// <summary>Best miner first.</summary>
        Mining = 1,

        /// <summary>Highest daily wage first.</summary>
        Wage = 2,

        /// <summary>Most tired first.</summary>
        Fatigue = 3
    }
}
