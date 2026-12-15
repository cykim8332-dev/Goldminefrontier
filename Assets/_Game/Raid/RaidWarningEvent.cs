using GoldMineFrontier.Core;

namespace GoldMineFrontier.Raid
{
    /// <summary>A raid is coming (STEP 106): the warning an hour before. (습격 경고)</summary>
    public readonly struct RaidWarningEvent : IGameEvent
    {
        public RaidWarningEvent(RaidPlan plan)
        {
            Plan = plan;
        }

        public RaidPlan Plan { get; }
    }
}
