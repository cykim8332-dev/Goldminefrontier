using GoldMineFrontier.Core;

namespace GoldMineFrontier.Raid
{
    /// <summary>A thief got away with gold (STEP 105): the loss is final — who and how much (milligrams). (도주 성공, 손실 확정)</summary>
    public readonly struct GoldLostEvent : IGameEvent
    {
        public GoldLostEvent(GameId thiefId, long milligrams)
        {
            ThiefId = thiefId;
            Milligrams = milligrams;
        }

        public GameId ThiefId { get; }

        public long Milligrams { get; }
    }
}
