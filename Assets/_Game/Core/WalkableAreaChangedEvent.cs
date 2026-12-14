namespace GoldMineFrontier.Core
{
    /// <summary>
    /// Something that blocks walking and driving appeared, moved or went away (STEP 095: a building was built). The walkable map
    /// (AI NavMap) rebuilds itself and moving characters look for a new way. In Core so lower and higher modules can both use it.
    /// (걸을 수 있는 땅이 바뀜: 지도 다시 만들기·이동 중 길 다시 찾기)
    /// </summary>
    public readonly struct WalkableAreaChangedEvent : IGameEvent
    {
        public WalkableAreaChangedEvent(string reason)
        {
            Reason = reason;
        }

        /// <summary>What changed, for the log (e.g. "built Basic Gold Plant Building#7").</summary>
        public string Reason { get; }

        public override string ToString() => "Walkable area changed: " + Reason;
    }
}
