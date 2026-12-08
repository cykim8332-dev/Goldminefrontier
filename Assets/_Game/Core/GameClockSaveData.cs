using System;

namespace GoldMineFrontier.Core
{
    /// <summary>
    /// Save data for the <see cref="GameClock"/> (section "core.time", version 1).
    /// The normal-speed rate is a setting, not saved state. Fields are public lowercase for Unity's JsonUtility.
    /// (게임 시계 저장 데이터: 현재 시각(분), 분의 남은 조각, 고른 배속, 일시 정지 여부)
    /// </summary>
    [Serializable]
    public sealed class GameClockSaveData
    {
        /// <summary>Minutes since day 1 00:00.</summary>
        public long totalMinutes;

        /// <summary>Part of the current minute already passed (0 to below 1).</summary>
        public double minuteFraction;

        /// <summary>Selected fast-forward multiplier.</summary>
        public float speedMultiplier = 1f;

        /// <summary>True if the game was paused when saved.</summary>
        public bool paused;
    }
}
