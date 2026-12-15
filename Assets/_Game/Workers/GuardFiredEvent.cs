using GoldMineFrontier.Core;

namespace GoldMineFrontier.Workers
{
    /// <summary>A guard was fired (STEP 100): published once by <see cref="GuardHiring"/>. (경비원 해고 알림)</summary>
    public readonly struct GuardFiredEvent : IGameEvent
    {
        public GuardFiredEvent(GameId guardId, string name)
        {
            GuardId = guardId;
            Name = name;
        }

        public GameId GuardId { get; }
        public string Name { get; }

        public override string ToString() => "Fired guard " + Name + " " + GuardId;
    }
}
