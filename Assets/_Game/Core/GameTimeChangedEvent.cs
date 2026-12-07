namespace GoldMineFrontier.Core
{
    /// <summary>
    /// Game time jumped (save loaded, debug) or its speed changed (STEP 037; pause and fast forward in STEP 038).
    /// Skipped time does not send minute events, so listeners that show time should refresh from the clock.
    /// (게임 시간이 건너뛰었거나 속도가 바뀜 — 시간 표시는 다시 읽는다)
    /// </summary>
    public readonly struct GameTimeChangedEvent : IGameEvent
    {
        public GameTimeChangedEvent(long oldTotalMinutes, long newTotalMinutes, float minutesPerRealSecond)
        {
            OldTotalMinutes = oldTotalMinutes;
            NewTotalMinutes = newTotalMinutes;
            MinutesPerRealSecond = minutesPerRealSecond;
        }

        public long OldTotalMinutes { get; }

        public long NewTotalMinutes { get; }

        /// <summary>Game minutes per real second after the change (0 = stopped).</summary>
        public float MinutesPerRealSecond { get; }

        public override string ToString() => "Time changed: " + GameClock.Format(OldTotalMinutes) + " -> " + GameClock.Format(NewTotalMinutes) + ", " + MinutesPerRealSecond + " min/s";
    }
}
