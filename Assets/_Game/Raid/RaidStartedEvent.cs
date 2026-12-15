using GoldMineFrontier.Core;

namespace GoldMineFrontier.Raid
{
    /// <summary>The raid's thieves start coming in (STEP 106). (습격 시작)</summary>
    public readonly struct RaidStartedEvent : IGameEvent
    {
        public RaidStartedEvent(RaidPlan plan)
        {
            Plan = plan;
        }

        public RaidPlan Plan { get; }
    }
}
