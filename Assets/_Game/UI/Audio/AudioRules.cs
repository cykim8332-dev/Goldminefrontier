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
        public static string SoundLabel(int level) => Loc.F("Sound: {0}%", FromStored(level));

        /// <summary>The Music button text, e.g. "Music: 50%".</summary>
        public static string MusicLabel(int level) => Loc.F("Music: {0}%", FromStored(level));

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

        // ------------------------------------------------------------------ STEP 125-B machine and mining loops

        /// <summary>Most work loops playing at once (the nearest ones), to keep the phone light.</summary>
        public const int MaxLoops = 6;

        /// <summary>Ground distance from the middle of the screen within which a work sound is at full volume.</summary>
        public const float NearMeters = 15f;

        /// <summary>Ground distance from the middle of the screen at and beyond which a work sound is silent.</summary>
        public const float FarMeters = 60f;

        /// <summary>Most left or right a work sound is placed (-1 all left, 1 all right).</summary>
        public const float MaxPan = 0.6f;

        /// <summary>0..1 volume for a work sound <paramref name="meters"/> from the middle of the screen: full up to
        /// <see cref="NearMeters"/>, then falling straight to nothing at <see cref="FarMeters"/>.</summary>
        public static float DistanceVolume(float meters)
        {
            if (meters <= NearMeters)
            {
                return 1f;
            }
            if (meters >= FarMeters)
            {
                return 0f;
            }
            return 1f - (meters - NearMeters) / (FarMeters - NearMeters);
        }

        /// <summary>Left-right place for a thing at <paramref name="viewportX"/> across the screen (0 left edge, 1 right edge).</summary>
        public static float Pan(float viewportX)
        {
            float pan = (viewportX - 0.5f) * 2f * MaxPan;
            return pan < -MaxPan ? -MaxPan : pan > MaxPan ? MaxPan : pan;
        }

        /// <summary>Which of the things <paramref name="meters"/> away get a sound: the nearest ones that can be heard, at most
        /// <paramref name="max"/>, nearest first (indexes into <paramref name="meters"/>).</summary>
        public static int[] Nearest(float[] meters, int max)
        {
            var heard = new System.Collections.Generic.List<int>();
            Nearest(meters, meters.Length, max, heard);
            return heard.ToArray();
        }

        /// <summary>The same as <see cref="Nearest(float[], int)"/> for the first <paramref name="count"/> distances, written into
        /// <paramref name="heard"/> (cleared first) — STEP 130: no garbage, for every frame.</summary>
        public static void Nearest(float[] meters, int count, int max, System.Collections.Generic.List<int> heard)
        {
            heard.Clear();
            for (int i = 0; i < count; i++)
            {
                if (DistanceVolume(meters[i]) <= 0f)
                {
                    continue;
                }
                // insert in order: nearer first, the lower index first when the distance is the same
                int at = heard.Count;
                while (at > 0 && meters[heard[at - 1]] > meters[i])
                {
                    at--;
                }
                heard.Insert(at, i);
            }
            if (heard.Count > max)
            {
                heard.RemoveRange(max, heard.Count - max);
            }
        }
    }
}
