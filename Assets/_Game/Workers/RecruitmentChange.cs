namespace GoldMineFrontier.Workers
{
    /// <summary>What happened to the hiring market (STEP 056). (채용 시장 변경 종류)</summary>
    public enum RecruitmentChange
    {
        /// <summary>A whole new candidate list (new game or a refresh day).</summary>
        Refreshed = 0,

        /// <summary>One candidate left the list (hired, STEP 057). The place stays empty until the next refresh.</summary>
        CandidateRemoved = 1,

        /// <summary>The list was loaded from a save.</summary>
        Restored = 2,
    }
}
