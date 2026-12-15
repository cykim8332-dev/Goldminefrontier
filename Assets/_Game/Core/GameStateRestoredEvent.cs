namespace GoldMineFrontier.Core
{
    /// <summary>
    /// A whole saved game was put back (STEP 107): the systems' data changed without their usual events, so everything that shows
    /// it (miners, machines, guards) matches it again. (저장된 게임 전체를 되돌림 — 화면 쪽은 다시 맞출 것)
    /// </summary>
    public readonly struct GameStateRestoredEvent : IGameEvent
    {
    }
}
