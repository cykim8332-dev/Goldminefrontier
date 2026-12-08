using System;

namespace GoldMineFrontier.Core
{
    /// <summary>
    /// The game's calendar (STEP 037). Pure calculation, no Unity frame code, so it is fully testable.
    /// Game time moves in whole game minutes: real seconds are converted with <see cref="MinutesPerRealSecond"/>
    /// and every completed minute publishes one <see cref="GameMinutePassedEvent"/> (and a <see cref="GameDayStartedEvent"/> at midnight).
    /// Economy and production must count those minutes, so the same game time always gives the same result
    /// regardless of frame rate or game speed. Pause and fast forward (STEP 038) only change how many minutes pass per real second.
    /// Saves as section "core.time" (time, minute fraction, speed, paused; added in the STEP 037 follow-up).
    /// (게임 달력: 현실 시간을 게임 분으로 바꾸고, 1분마다·하루마다 알림. 생산 계산은 이 분 단위로 한다)
    /// </summary>
    public sealed class GameClock : ISaveable
    {
        public const int MinutesPerHour = 60;
        public const int HoursPerDay = 24;
        public const int MinutesPerDay = MinutesPerHour * HoursPerDay;

        /// <summary>Hours covered by one minute event (production per hour × this = production per event).</summary>
        public const double HoursPerMinuteEvent = 1.0 / MinutesPerHour;

        /// <summary>
        /// Longest real time one frame may add. Prevents a burst of game time after the app was in the background
        /// or the device stalled (no offline production in the MVP, GAME_DESIGN 5).
        /// </summary>
        public const float MaxRealSecondsPerStep = 0.25f;

        /// <summary>Fastest allowed base clock (game minutes per real second).</summary>
        public const float MaxMinutesPerRealSecond = 600f;

        /// <summary>Fastest allowed fast-forward multiplier (STEP 038).</summary>
        public const float MaxSpeedMultiplier = 10f;

        // A sum of frame fractions can land a hair under a whole minute (e.g. 0.99999999); treat that as whole.
        private const double WholeMinuteTolerance = 1e-6;

        private readonly EventBus _events;
        private readonly long _startTotalMinutes;
        private double _minuteFraction;

        /// <param name="events">Bus to publish time events on (null = no events, e.g. in calculations).</param>
        /// <param name="startTotalMinutes">Minutes since day 1 00:00 (e.g. 360 = day 1 06:00).</param>
        /// <param name="minutesPerRealSecond">Game minutes per real second (2 = one day in 12 real minutes).</param>
        public GameClock(EventBus events, long startTotalMinutes, float minutesPerRealSecond)
        {
            if (startTotalMinutes < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(startTotalMinutes), "Game time cannot be negative.");
            }
            if (!IsValidRate(minutesPerRealSecond))
            {
                throw new ArgumentOutOfRangeException(nameof(minutesPerRealSecond), "Use 0 to " + MaxMinutesPerRealSecond + " game minutes per real second.");
            }
            _events = events;
            _startTotalMinutes = startTotalMinutes;
            TotalMinutes = startTotalMinutes;
            BaseMinutesPerRealSecond = minutesPerRealSecond;
            SpeedMultiplier = 1f;
        }

        /// <summary>Whole game minutes since day 1 00:00. Only grows by <see cref="Advance"/> one minute at a time (or jumps by <see cref="SetTime"/>).</summary>
        public long TotalMinutes { get; private set; }

        /// <summary>Game minutes per real second at normal speed (2 = one day in 12 real minutes).</summary>
        public float BaseMinutesPerRealSecond { get; private set; }

        /// <summary>Fast-forward multiplier (1 = normal, 2, 3 ...). Kept while paused, so resuming returns to it (STEP 038).</summary>
        public float SpeedMultiplier { get; private set; }

        /// <summary>True while the game is paused: no game time passes, so nothing is produced (STEP 038).</summary>
        public bool IsPaused { get; private set; }

        /// <summary>Game minutes per real second right now: 0 while paused, otherwise base × speed.</summary>
        public float MinutesPerRealSecond => IsPaused ? 0f : BaseMinutesPerRealSecond * SpeedMultiplier;

        /// <summary>Part of the current minute already passed (0 to below 1), for smooth clocks in the UI.</summary>
        public double MinuteFraction => _minuteFraction;

        /// <summary>Day number, starting at 1.</summary>
        public int Day => DayOf(TotalMinutes);

        /// <summary>Hour of the day, 0–23.</summary>
        public int Hour => HourOf(TotalMinutes);

        /// <summary>Minute of the hour, 0–59.</summary>
        public int Minute => MinuteOf(TotalMinutes);

        /// <summary>
        /// Adds real time. Returns how many whole game minutes passed (one event each).
        /// Negative, NaN and infinite values are ignored; one call adds at most <see cref="MaxRealSecondsPerStep"/>.
        /// </summary>
        public int Advance(float realSeconds)
        {
            if (!(realSeconds > 0f) || float.IsInfinity(realSeconds) || MinutesPerRealSecond <= 0f)
            {
                return 0;
            }
            if (realSeconds > MaxRealSecondsPerStep)
            {
                realSeconds = MaxRealSecondsPerStep;
            }

            _minuteFraction += (double)realSeconds * MinutesPerRealSecond;
            int passed = 0;
            while (_minuteFraction >= 1.0 - WholeMinuteTolerance)
            {
                _minuteFraction = Math.Max(0.0, _minuteFraction - 1.0);
                TotalMinutes++;
                passed++;
                _events?.Publish(new GameMinutePassedEvent(TotalMinutes));
                if (TotalMinutes % MinutesPerDay == 0)
                {
                    _events?.Publish(new GameDayStartedEvent(Day, TotalMinutes));
                }
            }
            return passed;
        }

        /// <summary>
        /// Jumps to a time (loading a save, debug tools). No minute or day events are sent for the skipped time;
        /// a <see cref="GameTimeChangedEvent"/> is sent instead. Returns false for negative times.
        /// </summary>
        public bool SetTime(long totalMinutes)
        {
            if (totalMinutes < 0)
            {
                return false;
            }
            long old = TotalMinutes;
            TotalMinutes = totalMinutes;
            _minuteFraction = 0.0;
            PublishChanged(old);
            return true;
        }

        /// <summary>Changes the normal-speed clock (0 = stopped). Returns false for invalid values.</summary>
        public bool SetMinutesPerRealSecond(float minutesPerRealSecond)
        {
            if (!IsValidRate(minutesPerRealSecond))
            {
                return false;
            }
            if (minutesPerRealSecond != BaseMinutesPerRealSecond)
            {
                BaseMinutesPerRealSecond = minutesPerRealSecond;
                PublishChanged(TotalMinutes);
            }
            return true;
        }

        /// <summary>Pauses or resumes game time (STEP 038). The speed multiplier is kept. Sends an event only when it changes.</summary>
        public void SetPaused(bool paused)
        {
            if (paused != IsPaused)
            {
                IsPaused = paused;
                PublishChanged(TotalMinutes);
            }
        }

        /// <summary>
        /// Sets fast forward (1 = normal, above 0 up to <see cref="MaxSpeedMultiplier"/>). Does not resume a paused game.
        /// Returns false for invalid values (0 is not a speed: use <see cref="SetPaused"/>).
        /// </summary>
        public bool SetSpeedMultiplier(float speed)
        {
            if (!(speed > 0f) || speed > MaxSpeedMultiplier)
            {
                return false;
            }
            if (speed != SpeedMultiplier)
            {
                SpeedMultiplier = speed;
                PublishChanged(TotalMinutes);
            }
            return true;
        }

        private void PublishChanged(long oldTotalMinutes)
        {
            _events?.Publish(new GameTimeChangedEvent(oldTotalMinutes, TotalMinutes, MinutesPerRealSecond, IsPaused, SpeedMultiplier));
        }

        public static int DayOf(long totalMinutes) => (int)(totalMinutes / MinutesPerDay) + 1;

        public static int HourOf(long totalMinutes) => (int)(totalMinutes % MinutesPerDay / MinutesPerHour);

        public static int MinuteOf(long totalMinutes) => (int)(totalMinutes % MinutesPerHour);

        /// <summary>Minutes since day 1 00:00 for a day (1+), hour and minute.</summary>
        public static long ToTotalMinutes(int day, int hour, int minute)
        {
            if (day < 1 || hour < 0 || hour >= HoursPerDay || minute < 0 || minute >= MinutesPerHour)
            {
                throw new ArgumentOutOfRangeException(nameof(day), "Day starts at 1, hour 0-23, minute 0-59.");
            }
            return (long)(day - 1) * MinutesPerDay + hour * MinutesPerHour + minute;
        }

        /// <summary>Log / debug text such as "Day 3 07:05" (player-facing text is localized by the UI later).</summary>
        public static string Format(long totalMinutes)
        {
            return "Day " + DayOf(totalMinutes) + " " + HourOf(totalMinutes).ToString("00") + ":" + MinuteOf(totalMinutes).ToString("00");
        }

        public override string ToString() => Format(TotalMinutes);

        private static bool IsValidRate(float rate) => rate >= 0f && rate <= MaxMinutesPerRealSecond && !float.IsNaN(rate);

        // ---------- Saving (ISaveable, section "core.time") ----------

        public string SaveKey => "core.time";

        public int SaveDataVersion => 1;

        public GameClockSaveData CaptureState()
        {
            return new GameClockSaveData
            {
                totalMinutes = TotalMinutes,
                minuteFraction = _minuteFraction,
                speedMultiplier = SpeedMultiplier,
                paused = IsPaused,
            };
        }

        public string CaptureJson() => UnityEngine.JsonUtility.ToJson(CaptureState());

        public bool TryValidateJson(string json, int version, out string error)
        {
            return TryParse(json, version, out _, out error);
        }

        /// <summary>Restores time, speed and pause. Skipped time sends no minute events; one GameTimeChangedEvent is sent.</summary>
        public void RestoreJson(string json, int version)
        {
            if (!TryParse(json, version, out GameClockSaveData data, out string error))
            {
                throw new InvalidOperationException("RestoreJson called with invalid data: " + error);
            }
            long old = TotalMinutes;
            TotalMinutes = data.totalMinutes;
            _minuteFraction = data.minuteFraction;
            SpeedMultiplier = data.speedMultiplier;
            IsPaused = data.paused;
            PublishChanged(old);
        }

        /// <summary>Back to the start time at normal speed, not paused.</summary>
        public void ResetToNewGame()
        {
            long old = TotalMinutes;
            TotalMinutes = _startTotalMinutes;
            _minuteFraction = 0.0;
            SpeedMultiplier = 1f;
            IsPaused = false;
            PublishChanged(old);
        }

        private bool TryParse(string json, int version, out GameClockSaveData data, out string error)
        {
            data = null;
            if (version != SaveDataVersion)
            {
                error = "Unsupported time data version " + version + " (this game reads " + SaveDataVersion + ").";
                return false;
            }
            if (string.IsNullOrWhiteSpace(json))
            {
                error = "Time data is empty.";
                return false;
            }
            try
            {
                data = UnityEngine.JsonUtility.FromJson<GameClockSaveData>(json);
            }
            catch (ArgumentException e)
            {
                error = "Time data is not valid JSON: " + e.Message;
                return false;
            }
            if (data == null)
            {
                error = "Time data is missing.";
                return false;
            }
            if (data.totalMinutes < 0)
            {
                error = "Game time cannot be negative.";
                return false;
            }
            if (!(data.minuteFraction >= 0.0 && data.minuteFraction < 1.0))
            {
                error = "Minute fraction must be 0 to below 1 (is " + data.minuteFraction + ").";
                return false;
            }
            if (!(data.speedMultiplier > 0f) || data.speedMultiplier > MaxSpeedMultiplier)
            {
                error = "Speed " + data.speedMultiplier + " is outside 0 to " + MaxSpeedMultiplier + ".";
                return false;
            }
            error = null;
            return true;
        }
    }
}
