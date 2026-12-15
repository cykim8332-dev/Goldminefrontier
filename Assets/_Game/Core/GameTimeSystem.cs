using System;
using UnityEngine;

namespace GoldMineFrontier.Core
{
    /// <summary>
    /// Runs the game clock every frame (STEP 037) and controls pause / fast forward (STEP 038).
    /// Put it on a child of GameBootstrap; it starts first (InitOrder Time).
    /// Other systems read <see cref="Current"/>: the calendar in <see cref="Clock"/> (minute / day events on the EventBus)
    /// and <see cref="SimulationDeltaTime"/> for movement (walking, driving) — real seconds × speed, 0 while paused.
    /// Unity's Time.timeScale follows the game speed so NavMesh agents, animations and particles pause and speed up too.
    /// Camera, input and UI must use real (unscaled) time so they keep working while paused.
    /// (게임 시계를 돌리고 일시 정지·배속을 관리한다. 카메라·입력·UI는 실제 시간이라 정지 중에도 동작)
    /// </summary>
    [DefaultExecutionOrder(-900)] // after GameInput (-1000), before gameplay scripts
    [DisallowMultipleComponent]
    public sealed class GameTimeSystem : MonoBehaviour, IGameSystem
    {
        private const string LogCategory = "Time";

        [Tooltip("Game minutes per real second at normal speed. 2 = one game day takes 12 real minutes (developer decision, STEP 037).")]
        [Range(0.1f, 60f)] [SerializeField] private float _minutesPerRealSecond = 2f;

        [Tooltip("Day the game starts on (1 = first day).")]
        [Min(1)] [SerializeField] private int _startDay = 1;

        [Tooltip("Hour the game starts at (6 = morning shift).")]
        [Range(0, 23)] [SerializeField] private int _startHour = 6;

        [Tooltip("Speeds the player can choose, slowest first. The first one is normal speed (developer decision STEP 038: 1, 2, 3).")]
        [SerializeField] private float[] _speedOptions = { 1f, 2f, 3f };

        [Header("Development")]
        [Tooltip("Log a line when a new game day starts or the speed changes (editor and development builds only).")]
        [SerializeField] private bool _logDays = true;

        private EventBus _events;

        /// <summary>The running time system, or null before start / after shutdown.</summary>
        public static GameTimeSystem Current { get; private set; }

        /// <summary>The game calendar (null before start).</summary>
        public GameClock Clock { get; private set; }

        /// <summary>
        /// Seconds of movement for this frame: real frame time (capped like the clock) × speed, 0 while paused.
        /// Use for walking and driving so they pause and speed up with the game. 0 before start.
        /// </summary>
        public float SimulationDeltaTime { get; private set; }

        /// <summary>True while paused (no game time, no production, no movement).</summary>
        public bool IsPaused => Clock != null && Clock.IsPaused;

        /// <summary>Selected speed (1 = normal). Kept while paused.</summary>
        public float SpeedMultiplier => Clock != null ? Clock.SpeedMultiplier : 1f;

        /// <summary>Speed actually applied now: 0 while paused, otherwise <see cref="SpeedMultiplier"/>.</summary>
        public float EffectiveSpeed => IsPaused ? 0f : SpeedMultiplier;

        /// <summary>Speeds the player can choose (copy).</summary>
        public float[] SpeedOptions => (float[])_speedOptions.Clone();

        public string SystemName => "GameTime";

        public int InitOrder => SystemInitOrder.Time;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Current = null;
        }

        public void Initialize()
        {
            if (_speedOptions == null || _speedOptions.Length == 0)
            {
                throw new InvalidOperationException("GameTime needs at least one speed option.");
            }
            foreach (float s in _speedOptions)
            {
                if (!(s > 0f) || s > GameClock.MaxSpeedMultiplier)
                {
                    throw new InvalidOperationException("Speed option " + s + " is outside 0 to " + GameClock.MaxSpeedMultiplier + ".");
                }
            }

            _events = GameBootstrap.Instance != null ? GameBootstrap.Instance.Events : null;
            Clock = new GameClock(_events, GameClock.ToTotalMinutes(_startDay, _startHour, 0), _minutesPerRealSecond);
            GameBootstrap.Instance?.Saves.Register(Clock); // STEP 107: part of the save file
            Clock.SetSpeedMultiplier(_speedOptions[0]);
            _events?.Subscribe<GameDayStartedEvent>(OnDayStarted);
            _events?.Subscribe<GameTimeChangedEvent>(OnTimeChanged); // e.g. a save restored pause / speed
            Current = this;
            ApplyUnityTimeScale();
            GameLog.Info(LogCategory, "Clock started at " + Clock + ", " + _minutesPerRealSecond + " game min per real second (one day = "
                + (GameClock.MinutesPerDay / _minutesPerRealSecond / 60f).ToString("0.#") + " real min).", this);
        }

        public void Shutdown()
        {
            _events?.Unsubscribe<GameDayStartedEvent>(OnDayStarted);
            _events?.Unsubscribe<GameTimeChangedEvent>(OnTimeChanged);
            _events = null;
            if (Current == this)
            {
                Current = null;
            }
            SimulationDeltaTime = 0f;
            Time.timeScale = 1f; // never leave Unity paused or fast after the game ends (editor, tests)
        }

        /// <summary>Stops game time (production, wages, movement). Camera and UI keep working.</summary>
        [ContextMenu("Pause")]
        public void Pause() => SetPaused(true);

        /// <summary>Continues at the selected speed.</summary>
        [ContextMenu("Resume")]
        public void Resume() => SetPaused(false);

        /// <summary>Pause ↔ resume (for a pause button).</summary>
        public void TogglePause() => SetPaused(!IsPaused);

        /// <summary>
        /// Chooses a speed from <see cref="SpeedOptions"/>. Returns false for speeds not in the list.
        /// Choosing a speed while paused keeps the game paused (the speed applies on resume).
        /// </summary>
        public bool SetSpeed(float speed)
        {
            if (Clock == null || Array.IndexOf(_speedOptions, speed) < 0)
            {
                return false;
            }
            float old = Clock.SpeedMultiplier;
            Clock.SetSpeedMultiplier(speed);
            ApplyUnityTimeScale();
            if (old != speed)
            {
                LogSpeed();
            }
            return true;
        }

        /// <summary>Next speed in the list, wrapping to normal after the fastest (for a single speed button).</summary>
        [ContextMenu("Next Speed")]
        public void CycleSpeed()
        {
            if (Clock == null)
            {
                return;
            }
            int index = Array.IndexOf(_speedOptions, Clock.SpeedMultiplier);
            SetSpeed(_speedOptions[(index + 1) % _speedOptions.Length]);
        }

        private void SetPaused(bool paused)
        {
            if (Clock == null || paused == Clock.IsPaused)
            {
                return;
            }
            Clock.SetPaused(paused);
            ApplyUnityTimeScale();
            LogSpeed();
        }

        private void Update()
        {
            if (Clock == null)
            {
                return;
            }
            float real = Mathf.Min(Time.unscaledDeltaTime, GameClock.MaxRealSecondsPerStep);
            SimulationDeltaTime = real * EffectiveSpeed;
            Clock.Advance(real);
        }

        private void ApplyUnityTimeScale()
        {
            Time.timeScale = EffectiveSpeed;
        }

        private void LogSpeed()
        {
            if (_logDays)
            {
                GameLog.Info(LogCategory, (IsPaused ? "Paused" : "Speed x" + SpeedMultiplier) + " at " + Clock + ".", this);
            }
        }

        private void OnTimeChanged(GameTimeChangedEvent e)
        {
            ApplyUnityTimeScale();
        }

        private void OnDayStarted(GameDayStartedEvent e)
        {
            if (_logDays)
            {
                GameLog.Info(LogCategory, "Day " + e.Day + " started.", this);
            }
        }
    }
}
