using GoldMineFrontier.Core;

namespace GoldMineFrontier.Raid
{
    /// <summary>A thief reached the map edge and left (STEP 102; what it carried is settled in STEP 105). (도둑이 맵 밖으로 도주함)</summary>
    public readonly struct ThiefEscapedEvent : IGameEvent
    {
        public ThiefEscapedEvent(GameId thiefId)
        {
            ThiefId = thiefId;
        }

        public GameId ThiefId { get; }
    }
}
