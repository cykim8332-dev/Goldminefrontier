using GoldMineFrontier.Core;

namespace GoldMineFrontier.Save
{
    /// <summary>
    /// The save could not be loaded when the app started (STEP 109): the save file and its backup were both broken, so a new game
    /// started and the broken files were kept aside. (시작 때 저장을 못 불러옴 — 새 게임, 망가진 파일은 따로 보관)
    /// </summary>
    public readonly struct SaveLoadFailedEvent : IGameEvent
    {
        public SaveLoadFailedEvent(string error)
        {
            Error = error;
        }

        public string Error { get; }
    }
}
