using UnityEngine;

namespace GoldMineFrontier.Core
{
    /// <summary>
    /// The single game start point. Place one in the first scene; put system components on its children.
    /// Sets 30 FPS, starts systems in order, survives scene changes, and destroys any duplicate.
    /// (게임 시작 담당. 장면이 바뀌어도 유지되고, 두 번째로 생긴 것은 스스로 제거된다)
    /// </summary>
    [DefaultExecutionOrder(-10000)]
    [DisallowMultipleComponent]
    public sealed class GameBootstrap : MonoBehaviour
    {
        public const int TargetFrameRate = 30;
        private const string LogCategory = "Boot";

        private readonly SystemInitializer _initializer = new SystemInitializer();

        /// <summary>The running bootstrap, or null before start / after shutdown.</summary>
        public static GameBootstrap Instance { get; private set; }

        public SystemInitializer.InitState State => _initializer.State;

        public SystemInitializer Initializer => _initializer;

        /// <summary>
        /// The one id issuer for the whole game. Exists before any system starts.
        /// Save/Load restores its counters (STEP 027/107).
        /// </summary>
        public IdGenerator Ids { get; } = new IdGenerator();

        /// <summary>
        /// The one event bus for the whole game (STEP 028). Exists before any system starts.
        /// Systems subscribe in Initialize/OnEnable and must unsubscribe in Shutdown/OnDisable.
        /// </summary>
        public EventBus Events { get; } = new EventBus();

        /// <summary>Every part of the game that goes into the save file (STEP 107). Systems register when they start.</summary>
        public SaveRegistry Saves { get; } = new SaveRegistry();

        // Static values survive between Play sessions when domain reload is disabled (KI-016),
        // so clear them before each run.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                GameLog.Warning(LogCategory, "Duplicate GameBootstrap on '" + gameObject.name + "' removed. Only one may exist.");
                Destroy(gameObject);
                return;
            }

            Instance = this;

            // DontDestroyOnLoad only works on root objects.
            if (transform.parent != null)
            {
                transform.SetParent(null);
            }
            DontDestroyOnLoad(gameObject);

            Application.targetFrameRate = TargetFrameRate;
            QualitySettings.vSyncCount = 0; // otherwise targetFrameRate is ignored on desktop

            Saves.Register(Ids);
            IGameSystem[] systems = GetComponentsInChildren<IGameSystem>(true);
            if (_initializer.InitializeAll(systems))
            {
                GameLog.Info(LogCategory, "Ready. Systems started: " + systems.Length + ", target FPS " + TargetFrameRate + ".", this);
            }
            else
            {
                GameLog.Exception(LogCategory, "Initialization failed: " + _initializer.FailureMessage, _initializer.FailureException, this);
            }
        }

        private void OnDestroy()
        {
            if (Instance != this)
            {
                return;
            }

            _initializer.ShutdownAll();
            Events.ReportLeaks("GameBootstrap");
            Events.Clear();
            Instance = null;
        }
    }
}
