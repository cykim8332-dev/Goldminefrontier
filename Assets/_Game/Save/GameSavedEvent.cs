using GoldMineFrontier.Core;

namespace GoldMineFrontier.Save
{
    /// <summary>The game was saved to the save file (STEP 108): why ("auto", "pause", "quit", "dev") and how many characters. (저장됨 알림)</summary>
    public readonly struct GameSavedEvent : IGameEvent
    {
        public GameSavedEvent(string reason, int characters)
        {
            Reason = reason;
            Characters = characters;
        }

        public string Reason { get; }

        public int Characters { get; }
    }
}
