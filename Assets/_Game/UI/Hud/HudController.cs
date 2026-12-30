using System;
using GoldMineFrontier.Core;
using GoldMineFrontier.Economy;
using GoldMineFrontier.Logistics;
using GoldMineFrontier.Stats;
using GoldMineFrontier.Vehicles;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GoldMineFrontier.UI
{
    /// <summary>
    /// Top HUD bar (STEP 044, developer decision: one row across the top): money, game date/time, gold, raw ore
    /// amount / capacity, pause and speed buttons. Reads the systems every frame and rebuilds a text only when its value
    /// changed (no garbage per frame; always right after loading or a new game). Buttons only call the time system's
    /// commands (UI never changes game state directly).
    /// (상단 HUD: 자금·날짜·금·광석·배속 버튼. 값이 바뀔 때만 글자를 다시 만든다)
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class HudController : MonoBehaviour
    {
        private const string Missing = "-";

        [Header("Texts")]
        [SerializeField] private TMP_Text _moneyText;
        [SerializeField] private TMP_Text _timeText;
        [SerializeField] private TMP_Text _goldText;
        [SerializeField] private TMP_Text _oreText;
        [Tooltip("Gold made today (STEP 121): gold the plant put in the vault since midnight.")]
        [SerializeField] private TMP_Text _todayText;

        [Header("Buttons")]
        [SerializeField] private Button _pauseButton;
        [Tooltip("One button per speed option of GameTimeSystem (1x, 2x, 3x). Extra buttons are hidden.")]
        [SerializeField] private Button[] _speedButtons = new Button[0];

        [Header("Colors")]
        [SerializeField] private Color _buttonColor = new Color(0.22f, 0.24f, 0.27f, 1f);
        [SerializeField] private Color _activeButtonColor = new Color(0.95f, 0.70f, 0.15f, 1f);

        [Tooltip("Shared look (STEP 120). When set, the speed buttons use its grey and yellow instead of the colours above.")]
        [SerializeField] private UiTheme _theme;

        private float[] _speeds = new float[0];
        private GameTimeSystem _boundTime;

        private long? _money;
        private long? _minutes;
        private long? _gold;
        private long? _today;
        private long? _ore;
        private long? _oreCapacity;
        private GameLanguage? _shownLanguage;
        private Func<GameId, bool> _skipMachines;
        private bool? _paused;
        private float _speed = -1f;

        public TMP_Text MoneyText => _moneyText;
        public TMP_Text TimeText => _timeText;
        public TMP_Text GoldText => _goldText;
        public TMP_Text OreText => _oreText;
        public TMP_Text TodayText => _todayText;
        public Button PauseButton => _pauseButton;
        public Button[] SpeedButtons => (Button[])_speedButtons.Clone();

        private void Awake()
        {
            if (_pauseButton != null)
            {
                _pauseButton.onClick.AddListener(OnPauseClicked);
            }
        }

        private void OnDestroy()
        {
            if (_pauseButton != null)
            {
                _pauseButton.onClick.RemoveListener(OnPauseClicked);
            }
            UnbindSpeedButtons();
        }

        private void LateUpdate()
        {
            Refresh();
        }

        /// <summary>Updates every text and button whose value changed (called every frame; public for tests).</summary>
        public void Refresh()
        {
            if (LanguageSettings.Language != _shownLanguage)
            {
                // STEP 126-B: the language changed — write every text again
                _shownLanguage = LanguageSettings.Language;
                _money = null;
                _minutes = null;
                _gold = null;
                _today = null;
                _ore = null;
                _oreCapacity = null;
            }
            GameTimeSystem time = GameTimeSystem.Current;
            if (time != _boundTime)
            {
                BindSpeedButtons(time);
            }

            Wallet wallet = EconomySystem.Current != null ? EconomySystem.Current.Wallet : null;
            SetIfChanged(ref _money, wallet != null ? wallet.Balance : (long?)null, _moneyText, v => HudFormat.MoneyText(v));

            GameClock clock = time != null ? time.Clock : null;
            SetIfChanged(ref _minutes, clock != null ? clock.TotalMinutes : (long?)null, _timeText, v => HudFormat.TimeText(v));

            Inventory inventory = InventorySystem.Current != null ? InventorySystem.Current.Inventory : null;
            SetIfChanged(ref _gold, inventory != null ? inventory.TotalAmount(ResourceType.Gold) : (long?)null, _goldText,
                v => HudFormat.GoldText(v));
            StatsBook book = StatsSystem.Current != null ? StatsSystem.Current.Book : null;
            SetIfChanged(ref _today, book != null && book.Today != null ? book.Today.goldMg : (long?)null, _todayText,
                v => HudFormat.TodayGoldText(v));
            // STEP 073 (developer decision, KI-022): ore storages only — truck beds and machine tanks are left out.
            // STEP 076: the crusher hopper is left out too (the top bar stays at the ore storage size).
            Func<GameId, bool> skip = _skipMachines ?? (_skipMachines = id => (VehicleSystem.Current != null && VehicleSystem.Current.Fleet != null && VehicleSystem.Current.Fleet.IsMachineStorage(id))
                || (LogisticsSystem.Current != null && LogisticsSystem.Current.IsHopper(id)));
            long? ore = inventory != null ? inventory.TotalAmount(ResourceType.RawOre, skip) : (long?)null;
            long? oreCapacity = inventory != null ? inventory.TotalCapacity(ResourceType.RawOre, skip) : (long?)null;
            if (ore != _ore || oreCapacity != _oreCapacity)
            {
                _ore = ore;
                _oreCapacity = oreCapacity;
                if (_oreText != null)
                {
                    _oreText.text = ore.HasValue ? HudFormat.OreText(ore.Value, oreCapacity.Value) : Loc.T("Ore") + " " + Missing;
                }
            }

            bool? paused = time != null ? time.IsPaused : (bool?)null;
            float speed = time != null ? time.SpeedMultiplier : -1f;
            if (paused != _paused || !Mathf.Approximately(speed, _speed))
            {
                _paused = paused;
                _speed = speed;
                PaintButtons();
            }
        }

        private static void SetIfChanged(ref long? cached, long? value, TMP_Text text, Func<long, string> format)
        {
            if (cached == value)
            {
                return;
            }
            cached = value;
            if (text != null)
            {
                text.text = value.HasValue ? format(value.Value) : Missing;
            }
        }

        private void BindSpeedButtons(GameTimeSystem time)
        {
            UnbindSpeedButtons();
            _boundTime = time;
            _speeds = time != null ? time.SpeedOptions : new float[0];
            for (int i = 0; i < _speedButtons.Length; i++)
            {
                Button button = _speedButtons[i];
                if (button == null)
                {
                    continue;
                }
                bool used = i < _speeds.Length;
                button.gameObject.SetActive(used);
                if (!used)
                {
                    continue;
                }
                float speed = _speeds[i];
                button.onClick.AddListener(() => OnSpeedClicked(speed));
                TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
                if (label != null)
                {
                    label.text = HudFormat.SpeedText(speed);
                }
            }
            _speed = -1f; // repaint
        }

        private void UnbindSpeedButtons()
        {
            foreach (Button button in _speedButtons)
            {
                if (button != null)
                {
                    button.onClick.RemoveAllListeners();
                }
            }
        }

        private void PaintButtons()
        {
            bool running = _paused == false;
            Paint(_pauseButton, _paused == true);
            for (int i = 0; i < _speedButtons.Length && i < _speeds.Length; i++)
            {
                Paint(_speedButtons[i], running && Mathf.Approximately(_speeds[i], _speed));
            }
        }

        private void Paint(Button button, bool active)
        {
            if (button != null && button.targetGraphic != null)
            {
                button.targetGraphic.color = _theme != null
                    ? _theme.ButtonColorOf(active ? ButtonRole.Primary : ButtonRole.Secondary)
                    : active ? _activeButtonColor : _buttonColor;
                TMP_Text label = _theme != null ? button.GetComponentInChildren<TMP_Text>(true) : null;
                if (label != null)
                {
                    label.color = _theme.ButtonTextOf(active ? ButtonRole.Primary : ButtonRole.Secondary);
                }
            }
        }

        private void OnPauseClicked()
        {
            GameTimeSystem time = GameTimeSystem.Current;
            if (time != null)
            {
                time.TogglePause();
            }
        }

        /// <summary>Choosing a speed also resumes the game (one tap to "play at 2x").</summary>
        private void OnSpeedClicked(float speed)
        {
            GameTimeSystem time = GameTimeSystem.Current;
            if (time == null)
            {
                return;
            }
            time.SetSpeed(speed);
            time.Resume();
        }
    }
}
