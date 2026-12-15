using GoldMineFrontier.Core;

namespace GoldMineFrontier.Raid
{
    /// <summary>Every thief of the raid was caught or got away (STEP 106): the result. (습격 종료와 결과)</summary>
    public readonly struct RaidEndedEvent : IGameEvent
    {
        public RaidEndedEvent(RaidSummary summary)
        {
            Summary = summary;
        }

        public RaidSummary Summary { get; }
    }
}
