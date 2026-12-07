namespace GoldMineFrontier.Core
{
    /// <summary>
    /// A new game day started at 00:00 (STEP 037). Daily wages, daily statistics and raid rolls listen to this.
    /// (새 게임 날 시작: 일급·일일 통계·습격 판정)
    /// </summary>
    public readonly struct GameDayStartedEvent : IGameEvent
    {
        public GameDayStartedEvent(int day, long totalMinutes)
        {
            Day = day;
            TotalMinutes = totalMinutes;
        }

        /// <summary>The day that just started (2 = the first midnight).</summary>
        public int Day { get; }

        public long TotalMinutes { get; }

        public override string ToString() => "Day " + Day + " started";
    }
}
