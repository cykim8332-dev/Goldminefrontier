using UnityEngine;

namespace GoldMineFrontier.Core
{
    /// <summary>
    /// Runs the game clock every frame (STEP 037). Put it on a child of GameBootstrap; it starts first (InitOrder Time).
    /// Other systems read <see cref="Current"/>: the calendar in <see cref="Clock"/> (minute / day events on the EventBus)
    /// and <see cref="SimulationDeltaTime"/> for movement (walking, driving) — real seconds × game speed, never game minutes.
    /// Uses real (unscaled) time, so Unity's Time.timeScale does not affect it; pause and fast forward come in STEP 038.
    /// (게임 시계를 매 프레임 돌린다. 달력·분/하루 알림은 Clock, 걷기·운전 같은 움직임은 SimulationDeltaTime)
    /// </summary>
    [DefaultExecutionOrder(-900)] // after GameInput (-1000), before gameplay scripts
    [DisallowMultipleComponent]
    public sealed class GameTimeSystem : MonoBehaviour, IGameSystem
    {
        private const string LogCategory = "Time";

        [Tooltip("Game minutes per real second. 2 = one game day takes 12 real minutes (developer decision, STEP 037).")]
        [Range(0.1f, 60f)] [SerializeField] private float _minutesPerRealSecond = 2f;

        [Tooltip("Day the game starts on (1 = first day).")]
        [Min(1)] [SerializeField] private int _startDay = 1;

        [Tooltip("Hour the game starts at (6 = morning shift).")]
        [Range(0, 23)] [SerializeField] private int _startHour = 6;

        [Header("Development")]
        [Tooltip("Log a line when a new game day starts (editor and development builds only).")]
        [SerializeField] private bool _logDays = true;

        private EventBus _events;

        /// <summary>The running time system, or null before start / after shutdown.</summary>
        public static GameTimeSystem Current { get; private set; }

        /// <summary>The game calendar (null before start).</summary>
        public GameClock Clock { get; private set; }

        /// <summary>
        /// Seconds of movement for this frame: real frame time (capped like the clock) × speed multiplier.
        /// Use for walking and driving so they speed up with fast forward. 0 before start.
        /// </summary>
        public float SimulationDeltaTime { get; private set; }

        /// <summary>Movement speed multiplier (1 = normal). Pause (0) and fast forward are added in STEP 038.</summary>
        public float SpeedMultiplier => 1f;

        public string SystemName => "GameTime";

        public int InitOrder => SystemInitOrder.Time;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Current = null;
        }

        public void Initialize()
        {
            _events = GameBootstrap.Instance != null ? GameBootstrap.Instance.Events : null;
            Clock = new GameClock(_events, GameClock.ToTotalMinutes(_startDay, _startHour, 0), _minutesPerRealSecond);
            _events?.Subscribe<GameDayStartedEvent>(OnDayStarted);
            Current = this;
            GameLog.Info(LogCategory, "Clock started at " + Clock + ", " + _minutesPerRealSecond + " game min per real second (one day = "
                + (GameClock.MinutesPerDay / _minutesPerRealSecond / 60f).ToString("0.#") + " real min).", this);
        }

        public void Shutdown()
        {
            _events?.Unsubscribe<GameDayStartedEvent>(OnDayStarted);
            _events = null;
            if (Current == this)
            {
                Current = null;
            }
            SimulationDeltaTime = 0f;
        }

        private void Update()
        {
            if (Clock == null)
            {
                return;
            }
            float real = Mathf.Min(Time.unscaledDeltaTime, GameClock.MaxRealSecondsPerStep);
            SimulationDeltaTime = real * SpeedMultiplier;
            Clock.Advance(real);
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
