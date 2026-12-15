using GoldMineFrontier.Core;

namespace GoldMineFrontier.Raid
{
    /// <summary>Stolen gold went back into the vault (STEP 105): whose and how much this time (milligrams). (훔친 금 회수)</summary>
    public readonly struct GoldRecoveredEvent : IGameEvent
    {
        public GoldRecoveredEvent(GameId thiefId, long milligrams)
        {
            ThiefId = thiefId;
            Milligrams = milligrams;
        }

        public GameId ThiefId { get; }

        public long Milligrams { get; }
    }
}
