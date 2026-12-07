namespace GoldMineFrontier.Core
{
    /// <summary>
    /// Exactly one game minute passed (STEP 037). Production, fatigue and costs are counted per minute event
    /// (per-hour values × <see cref="GameClock.HoursPerMinuteEvent"/>), so results do not depend on frame rate or speed.
    /// (게임 1분 경과. 생산·피로·비용은 이 알림 횟수로 계산한다)
    /// </summary>
    public readonly struct GameMinutePassedEvent : IGameEvent
    {
        public GameMinutePassedEvent(long totalMinutes)
        {
            TotalMinutes = totalMinutes;
        }

        /// <summary>Game time after this minute, in minutes since day 1 00:00.</summary>
        public long TotalMinutes { get; }

        public override string ToString() => "Minute passed: " + GameClock.Format(TotalMinutes);
    }
}
