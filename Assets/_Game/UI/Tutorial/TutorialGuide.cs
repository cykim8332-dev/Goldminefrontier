using GoldMineFrontier.Construction;
using GoldMineFrontier.Core;
using GoldMineFrontier.Economy;
using GoldMineFrontier.Mining;
using GoldMineFrontier.Raid;
using GoldMineFrontier.Stats;
using GoldMineFrontier.Workers;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GoldMineFrontier.UI
{
    /// <summary>
    /// The tutorial guide (STEP 126-A, developer decisions): a small box under the top bar with "1 / 8", what to do next and a close button,
    /// and a glowing frame on the menu button to press. A step is done when the game shows it (a miner hired, a miner on a vein, ore mined,
    /// ore hauled, gold made, gold sold, a building built, a raid over); "Done!" shows for a moment and the next step follows. Steps an old save
    /// already did are skipped. Closed, it stays closed until the Stats window's Tutorial button turns it on again. Progress is part of the
    /// save file (<see cref="TutorialProgress"/>). It only reads the game and never blocks a touch except on its close button.
    /// (튜토리얼 안내: 위쪽 상자·버튼 반짝임·게임 상태로 다음 단계, 게임을 읽기만 함)
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TutorialGuide : MonoBehaviour
    {
        /// <summary>Real seconds between looks at the game.</summary>
        public const float CheckSeconds = 0.5f;

        [SerializeField] private GameObject _box;
        [SerializeField] private TMP_Text _counterText;
        [SerializeField] private TMP_Text _stepText;
        [SerializeField] private Button _closeButton;

        [Header("Glowing frame and the menu buttons it can sit on")]
        [SerializeField] private RectTransform _highlight;
        [SerializeField] private CanvasGroup _highlightGroup;
        [SerializeField] private RectTransform _hireButton;
        [SerializeField] private RectTransform _shopButton;
        [SerializeField] private RectTransform _buildButton;

        [Tooltip("Big windows: the guide hides while one is open (they are see-through)")]
        [SerializeField] private GameObject[] _windows = new GameObject[0];

        private readonly TutorialProgress _progress = new TutorialProgress();
        private EventBus _events;
        private float _nextCheck;
        private float _doneUntil;

        public static TutorialGuide Current { get; private set; }

        public TutorialProgress Progress => _progress;

        /// <summary>Whether the box shows now.</summary>
        public bool IsShowing => _box != null && _box.activeSelf;

        /// <summary>Whether the box shows "Done!" now.</summary>
        public bool ShowsDone => IsShowing && Time.unscaledTime < _doneUntil;

        /// <summary>The menu button glowing now (None when the frame is hidden).</summary>
        public TutorialTarget Glowing { get; private set; }

        public TMP_Text StepText => _stepText;
        public TMP_Text CounterText => _counterText;
        public Button CloseButton => _closeButton;
        public RectTransform Highlight => _highlight;
        public RectTransform Box => _box != null ? (RectTransform)_box.transform : null;

        private void Awake()
        {
            Current = this;
            if (_closeButton != null)
            {
                _closeButton.onClick.AddListener(Close);
            }
            Show(false);
        }

        private void Start()
        {
            // Start runs before the save goes back in on the first frame (SaveSystem.Update), so the progress is loaded with the rest
            GameBootstrap bootstrap = GameBootstrap.Instance;
            if (bootstrap != null)
            {
                bootstrap.Saves.Register(_progress);
                _events = bootstrap.Events;
                _events.Subscribe<MoneyChangedEvent>(OnMoneyChanged);
                _events.Subscribe<BuildingBuiltEvent>(OnBuildingBuilt);
                _events.Subscribe<RaidEndedEvent>(OnRaidEnded);
                _events.Subscribe<GameStateRestoredEvent>(OnRestored);
            }
        }

        private void OnDestroy()
        {
            if (_closeButton != null)
            {
                _closeButton.onClick.RemoveListener(Close);
            }
            if (_events != null)
            {
                _events.Unsubscribe<MoneyChangedEvent>(OnMoneyChanged);
                _events.Unsubscribe<BuildingBuiltEvent>(OnBuildingBuilt);
                _events.Unsubscribe<RaidEndedEvent>(OnRaidEnded);
                _events.Unsubscribe<GameStateRestoredEvent>(OnRestored);
                _events = null;
            }
            GameBootstrap.Instance?.Saves.Unregister(_progress);
            if (Current == this)
            {
                Current = null;
            }
        }

        private void Update()
        {
            if (Time.unscaledTime >= _nextCheck)
            {
                CheckNow();
            }
            Refresh();
        }

        /// <summary>The close button: hides the guide until the Stats window turns it on again.</summary>
        public void Close()
        {
            _progress.SetClosed(true);
            Refresh();
        }

        /// <summary>The Stats window's Tutorial button: on ↔ off (nothing once every step is done).</summary>
        public void Toggle()
        {
            if (!_progress.Finished)
            {
                _progress.SetClosed(!_progress.Closed);
                CheckNow();
                Refresh();
            }
        }

        /// <summary>Looks at the game now and marks the steps it shows (public for tests; also twice a second).</summary>
        public void CheckNow()
        {
            _nextCheck = Time.unscaledTime + CheckSeconds;
            WorkerSystem workers = WorkerSystem.Current;
            if (workers != null && workers.Roster != null && workers.Roster.Count > 0)
            {
                Mark(TutorialStep.HireMiner);
            }
            MiningSystem mining = MiningSystem.Current;
            if (mining != null && mining.Veins != null)
            {
                foreach (GameId id in mining.Veins.VeinIds)
                {
                    if (mining.Veins.TryGet(id, out OreVeinState vein))
                    {
                        if (vein.WorkerCount > 0)
                        {
                            Mark(TutorialStep.AssignMiner);
                        }
                        if (vein.ProducedKilograms > 0)
                        {
                            Mark(TutorialStep.FirstOre);
                        }
                    }
                }
            }
            // ore already crushed or gold already in store count too (a save from before the tutorial, or before yesterday)
            InventorySystem inventory = InventorySystem.Current;
            if (inventory != null && inventory.Inventory != null)
            {
                if (inventory.Inventory.TotalAmount(ResourceType.CrushedOre) > 0)
                {
                    Mark(TutorialStep.FirstHaul);
                }
                if (inventory.Inventory.TotalAmount(ResourceType.Gold) > 0)
                {
                    Mark(TutorialStep.FirstGold);
                }
            }
            StatsSystem stats = StatsSystem.Current;
            if (stats != null && stats.Book != null)
            {
                if (stats.Book.Today.hauledKg > 0 || (stats.Book.Yesterday != null && stats.Book.Yesterday.hauledKg > 0))
                {
                    Mark(TutorialStep.FirstHaul);
                }
                if (stats.Book.Today.goldMg > 0 || (stats.Book.Yesterday != null && stats.Book.Yesterday.goldMg > 0))
                {
                    Mark(TutorialStep.FirstGold);
                }
            }
        }

        private void Mark(TutorialStep step)
        {
            bool wasCurrent = TutorialRules.TryCurrent(_progress.Done, out TutorialStep current) && current == step;
            if (_progress.Mark(step) && wasCurrent && IsShowing)
            {
                _doneUntil = Time.unscaledTime + TutorialRules.DoneSeconds;
            }
        }

        private void OnMoneyChanged(MoneyChangedEvent e)
        {
            if (e.Reason == GoldSale.Reason && e.Delta > 0)
            {
                Mark(TutorialStep.FirstSale);
            }
        }

        private void OnBuildingBuilt(BuildingBuiltEvent e) => Mark(TutorialStep.FirstBuilding);

        private void OnRaidEnded(RaidEndedEvent e) => Mark(TutorialStep.FirstRaid);

        private void OnRestored(GameStateRestoredEvent e)
        {
            _doneUntil = 0f;
            CheckNow();
        }

        /// <summary>Shows the box and frame for the current step now (public for tests; also every frame).</summary>
        public void Refresh()
        {
            bool show = !_progress.Closed && (Time.unscaledTime < _doneUntil || !_progress.Finished) && !AnyWindowOpen();
            Show(show);
            Glowing = TutorialTarget.None;
            if (!show)
            {
                return;
            }
            if (Time.unscaledTime < _doneUntil)
            {
                SetText(_stepText, Loc.T(TutorialRules.DoneText));
            }
            else if (TutorialRules.TryCurrent(_progress.Done, out TutorialStep step))
            {
                SetText(_counterText, TutorialRules.Counter(step));
                SetText(_stepText, TutorialRules.Text(step));
                Glowing = TutorialRules.Target(step);
            }
            RectTransform target = TargetOf(Glowing);
            if (_highlight != null)
            {
                bool glow = target != null && target.gameObject.activeInHierarchy;
                if (_highlight.gameObject.activeSelf != glow)
                {
                    _highlight.gameObject.SetActive(glow);
                }
                if (!glow)
                {
                    Glowing = TutorialTarget.None;
                    return;
                }
                // the frame and the menu buttons share a parent: same place, a little bigger
                _highlight.anchorMin = target.anchorMin;
                _highlight.anchorMax = target.anchorMax;
                _highlight.pivot = target.pivot;
                _highlight.anchoredPosition = target.anchoredPosition - new Vector2(8f, 8f) + Vector2.Scale(target.pivot, new Vector2(16f, 16f));
                _highlight.sizeDelta = target.sizeDelta + new Vector2(16f, 16f);
                if (_highlightGroup != null)
                {
                    _highlightGroup.alpha = 0.35f + 0.65f * Mathf.PingPong(Time.unscaledTime * 1.5f, 1f);
                }
            }
        }

        /// <summary>Whether a big window (Hire, Crew, Shop, Build, Stats) is open now.</summary>
        public bool AnyWindowOpen()
        {
            foreach (GameObject window in _windows)
            {
                if (window != null && window.activeInHierarchy)
                {
                    return true;
                }
            }
            return false;
        }

        private RectTransform TargetOf(TutorialTarget target)
        {
            switch (target)
            {
                case TutorialTarget.Hire: return _hireButton;
                case TutorialTarget.Shop: return _shopButton;
                case TutorialTarget.Build: return _buildButton;
                default: return null;
            }
        }

        private void Show(bool show)
        {
            if (_box != null && _box.activeSelf != show)
            {
                _box.SetActive(show);
            }
            if (!show && _highlight != null && _highlight.gameObject.activeSelf)
            {
                _highlight.gameObject.SetActive(false);
            }
        }

        private static void SetText(TMP_Text text, string value)
        {
            if (text != null && text.text != value)
            {
                text.text = value;
            }
        }
    }
}
