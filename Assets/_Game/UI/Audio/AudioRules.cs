namespace GoldMineFrontier.UI
{
    /// <summary>
    /// Rules for sound (STEP 125-A, developer decisions): the Sound and Music buttons in the Stats window go 100% → 50% → 0% → 100%,
    /// and a sound starts only while fewer copies of it than its limit are playing (at most 4 shots, so a big fight is not a wall of noise).
    /// (소리 규칙: 음량 100·50·0%, 같은 소리 동시 개수 제한)
    /// </summary>
    public static class AudioRules
    {
        /// <summary>The volume steps in percent, in button order.</summary>
        public static readonly int[] Levels = { 100, 50, 0 };

        /// <summary>The level kept on the phone, or 100 when it is not one of <see cref="Levels"/>.</summary>
        public static int FromStored(int level) => level == 100 || level == 50 || level == 0 ? level : 100;

        /// <summary>The next step after <paramref name="level"/>: 100 → 50 → 0 → 100.</summary>
        public static int Next(int level)
        {
            switch (FromStored(level))
            {
                case 100: return 50;
                case 50: return 0;
                default: return 100;
            }
        }

        /// <summary>The level as a 0..1 volume.</summary>
        public static float Volume(int level) => FromStored(level) / 100f;

        /// <summary>The Sound button text, e.g. "Sound: 100%".</summary>
        public static string SoundLabel(int level) => "Sound: " + FromStored(level) + "%";

        /// <summary>The Music button text, e.g. "Music: 50%".</summary>
        public static string MusicLabel(int level) => "Music: " + FromStored(level) + "%";

        /// <summary>Most copies of <paramref name="cue"/> playing at once.</summary>
        public static int MaxAtOnce(SoundCue cue)
        {
            switch (cue)
            {
                case SoundCue.RifleShot:
                case SoundCue.PistolShot:
                    return 4;
                case SoundCue.Click:
                    return 3;
                default:
                    return 1;
            }
        }

        /// <summary>Whether another copy may start while <paramref name="playing"/> copies of <paramref name="cue"/> are playing.</summary>
        public static bool CanStart(SoundCue cue, int playing) => playing < MaxAtOnce(cue);

        /// <summary>Whether <paramref name="cue"/> belongs to the game world (stops while paused; a button press does not).</summary>
        public static bool StopsWhilePaused(SoundCue cue) => cue != SoundCue.Click;
    }
}
