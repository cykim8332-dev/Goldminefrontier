namespace GoldMineFrontier.UI
{
    /// <summary>
    /// The sounds the game plays (STEP 125-A). Each one has a clip on <see cref="GameAudio"/> and a limit on copies at once
    /// (<see cref="AudioRules.MaxAtOnce"/>). (게임 소리 종류: 버튼·습격 예고·습격 시작·소총·권총)
    /// </summary>
    public enum SoundCue
    {
        /// <summary>A button press. Plays while paused too.</summary>
        Click = 0,

        /// <summary>A raid is coming (the warning before the thieves arrive).</summary>
        RaidWarning = 1,

        /// <summary>The thieves arrive.</summary>
        RaidAlarm = 2,

        /// <summary>A guard fires (rifle).</summary>
        RifleShot = 3,

        /// <summary>A thief fires (pistol).</summary>
        PistolShot = 4,
    }
}
