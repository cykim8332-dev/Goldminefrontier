namespace GoldMineFrontier.Core
{
    /// <summary>
    /// Game time jumped (save loaded, debug), or its speed changed: paused, resumed, fast forward (STEP 037–038).
    /// Skipped time does not send minute events, so listeners that show time should refresh from the clock.
    /// (게임 시간이 건너뛰었거나 속도가 바뀜: 일시 정지·재개·배속 — 시간 표시는 다시 읽는다)
    /// </summary>
    public readonly struct GameTimeChangedEvent : IGameEvent
    {
        public GameTimeChangedEvent(long oldTotalMinutes, long newTotalMinutes, float minutesPerRealSecond, bool isPaused, float speedMultiplier)
        {
            OldTotalMinutes = oldTotalMinutes;
            NewTotalMinutes = newTotalMinutes;
            MinutesPerRealSecond = minutesPerRealSecond;
            IsPaused = isPaused;
            SpeedMultiplier = speedMultiplier;
        }

        public long OldTotalMinutes { get; }

        public long NewTotalMinutes { get; }

        /// <summary>Game minutes per real second after the change (0 = stopped or paused).</summary>
        public float MinutesPerRealSecond { get; }

        /// <summary>True while paused.</summary>
        public bool IsPaused { get; }

        /// <summary>Selected fast-forward multiplier (kept while paused).</summary>
        public float SpeedMultiplier { get; }

        public override string ToString() => "Time changed: " + GameClock.Format(OldTotalMinutes) + " -> " + GameClock.Format(NewTotalMinutes)
            + ", " + MinutesPerRealSecond + " min/s" + (IsPaused ? ", paused" : "") + ", x" + SpeedMultiplier;
    }
}
