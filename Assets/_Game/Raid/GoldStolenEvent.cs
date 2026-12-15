using GoldMineFrontier.Core;

namespace GoldMineFrontier.Raid
{
    /// <summary>A thief took gold out of the vault (STEP 104): who and how much (milligrams). (도둑이 금을 훔침)</summary>
    public readonly struct GoldStolenEvent : IGameEvent
    {
        public GoldStolenEvent(GameId thiefId, long milligrams)
        {
            ThiefId = thiefId;
            Milligrams = milligrams;
        }

        public GameId ThiefId { get; }

        public long Milligrams { get; }
    }
}
