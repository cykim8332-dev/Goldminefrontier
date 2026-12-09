using GoldMineFrontier.Core;

namespace GoldMineFrontier.Workers
{
    /// <summary>
    /// The hiring market changed (STEP 056): new list, a candidate removed, or loaded. The hiring screen refreshes on it.
    /// (채용 시장이 바뀜: 새 목록·후보 제거·불러오기)
    /// </summary>
    public readonly struct RecruitmentChangedEvent : IGameEvent
    {
        public RecruitmentChangedEvent(RecruitmentChange change, GameId candidateId, int candidateCount, int nextRefreshDay)
        {
            Change = change;
            CandidateId = candidateId;
            CandidateCount = candidateCount;
            NextRefreshDay = nextRefreshDay;
        }

        public RecruitmentChange Change { get; }

        /// <summary>The removed candidate (<see cref="GameId.None"/> for a whole-list change).</summary>
        public GameId CandidateId { get; }

        /// <summary>Candidates on the list after the change.</summary>
        public int CandidateCount { get; }

        /// <summary>The game day of the next new list.</summary>
        public int NextRefreshDay { get; }

        public override string ToString() => "Recruitment " + Change + (CandidateId.IsValid ? " " + CandidateId : "") + ": "
            + CandidateCount + " candidates, next list on day " + NextRefreshDay;
    }
}
