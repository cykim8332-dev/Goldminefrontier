using GoldMineFrontier.Stats;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GoldMineFrontier.UI
{
    /// <summary>
    /// Statistics window (STEP 088, developer decisions: a "Stats" button next to Shop opens it; today and yesterday side by side; the four
    /// production stages with the bottleneck in red). Game time keeps running; it only reads <see cref="StatsSystem"/>.
    /// (통계 창: Stats 버튼으로 열기, 오늘·어제 표, 생산 단계와 병목)
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class StatsPanel : MonoBehaviour
    {
        /// <summary>Real seconds between refreshes while open.</summary>
        public const float RefreshSeconds = 0.25f;

        [SerializeField] private Button _openButton;
        [SerializeField] private GameObject _panel;
        [SerializeField] private Button _closeButton;

        [Tooltip("Hidden while the window is open, besides the Stats button (the Hire, Crew and Shop buttons).")]
        [SerializeField] private GameObject[] _hideWhileOpen = new GameObject[0];
        private readonly System.Collections.Generic.List<GameObject> _hiddenByMe = new System.Collections.Generic.List<GameObject>();

        [SerializeField] private TMP_Text _tableText;
        [SerializeField] private TMP_Text _stagesText;
        [SerializeField] private TMP_Text _summaryText;

        [Header("STEP 124-A: effect quality (High → Low → Off)")]
        [SerializeField] private Button _effectsButton;
        [SerializeField] private TMP_Text _effectsText;

        [Header("STEP 125-A: Sound and Music volume (100% → 50% → 0%)")]
        [SerializeField] private Button _soundButton;
        [SerializeField] private TMP_Text _soundText;
        [SerializeField] private Button _musicButton;
        [SerializeField] private TMP_Text _musicText;

        [Header("STEP 126-A: tutorial on / off")]
        [SerializeField] private Button _tutorialButton;
        [SerializeField] private TMP_Text _tutorialText;

        [Header("STEP 126-B: screen language (English ↔ 한국어)")]
        [SerializeField] private Button _languageButton;
        [SerializeField] private TMP_Text _languageText;

        private float _nextRefresh;

        public bool IsOpen => _panel != null && _panel.activeSelf;
        public Button OpenButton => _openButton;
        public Button CloseButton => _closeButton;
        public TMP_Text TableText => _tableText;
        public TMP_Text StagesText => _stagesText;
        public TMP_Text SummaryText => _summaryText;
        public Button EffectsButton => _effectsButton;
        public TMP_Text EffectsText => _effectsText;
        public Button SoundButton => _soundButton;
        public TMP_Text SoundText => _soundText;
        public Button MusicButton => _musicButton;
        public TMP_Text MusicText => _musicText;
        public Button TutorialButton => _tutorialButton;
        public TMP_Text TutorialText => _tutorialText;
        public Button LanguageButton => _languageButton;
        public TMP_Text LanguageText => _languageText;

        private void Awake()
        {
            if (_openButton != null)
            {
                _openButton.onClick.AddListener(Open);
            }
            if (_closeButton != null)
            {
                _closeButton.onClick.AddListener(Close);
            }
            if (_effectsButton != null)
            {
                _effectsButton.onClick.AddListener(OnEffectsClicked);
            }
            if (_soundButton != null)
            {
                _soundButton.onClick.AddListener(OnSoundClicked);
            }
            if (_musicButton != null)
            {
                _musicButton.onClick.AddListener(OnMusicClicked);
            }
            if (_tutorialButton != null)
            {
                _tutorialButton.onClick.AddListener(OnTutorialClicked);
            }
            if (_languageButton != null)
            {
                _languageButton.onClick.AddListener(OnLanguageClicked);
            }
            SetOpen(false);
        }

        private void OnDestroy()
        {
            if (_openButton != null)
            {
                _openButton.onClick.RemoveListener(Open);
            }
            if (_closeButton != null)
            {
                _closeButton.onClick.RemoveListener(Close);
            }
            if (_effectsButton != null)
            {
                _effectsButton.onClick.RemoveListener(OnEffectsClicked);
            }
            if (_soundButton != null)
            {
                _soundButton.onClick.RemoveListener(OnSoundClicked);
            }
            if (_musicButton != null)
            {
                _musicButton.onClick.RemoveListener(OnMusicClicked);
            }
            if (_tutorialButton != null)
            {
                _tutorialButton.onClick.RemoveListener(OnTutorialClicked);
            }
            if (_languageButton != null)
            {
                _languageButton.onClick.RemoveListener(OnLanguageClicked);
            }
        }

        private void LateUpdate()
        {
            if (IsOpen && Time.unscaledTime >= _nextRefresh)
            {
                Refresh();
            }
        }

        public void Open()
        {
            SetOpen(true);
            Refresh();
        }

        public void Close()
        {
            SetOpen(false);
        }

        /// <summary>The Effects button: High → Low → Off → High, remembered on the phone (STEP 124-A).</summary>
        public void OnEffectsClicked()
        {
            EffectSettings.Set(EffectRules.Next(EffectSettings.Quality));
            SetText(_effectsText, EffectRules.Label(EffectSettings.Quality));
        }

        /// <summary>The Sound button: 100% → 50% → 0% → 100%, remembered on the phone (STEP 125-A).</summary>
        public void OnSoundClicked()
        {
            SoundSettings.SetSound(AudioRules.Next(SoundSettings.SoundLevel));
            SetText(_soundText, AudioRules.SoundLabel(SoundSettings.SoundLevel));
        }

        /// <summary>The Music button: 100% → 50% → 0% → 100%, remembered on the phone (STEP 125-A).</summary>
        public void OnMusicClicked()
        {
            SoundSettings.SetMusic(AudioRules.Next(SoundSettings.MusicLevel));
            SetText(_musicText, AudioRules.MusicLabel(SoundSettings.MusicLevel));
        }

        /// <summary>The Tutorial button: turns the tutorial guide on or off (STEP 126-A).</summary>
        public void OnTutorialClicked()
        {
            TutorialGuide.Current?.Toggle();
            RefreshTutorialLabel();
        }

        /// <summary>The Language button: English ↔ 한국어, remembered on the phone; every text follows at once (STEP 126-B).</summary>
        public void OnLanguageClicked()
        {
            LanguageSettings.Set(LanguageSettings.Next(LanguageSettings.Language));
            Refresh();
        }

        private void RefreshTutorialLabel()
        {
            TutorialGuide guide = TutorialGuide.Current;
            SetText(_tutorialText, guide != null ? TutorialRules.ButtonLabel(guide.Progress.Done, guide.Progress.Closed) : TutorialRules.ButtonLabel(0, true));
        }

        /// <summary>Writes the numbers from the statistics system (public for tests).</summary>
        public void Refresh()
        {
            _nextRefresh = Time.unscaledTime + RefreshSeconds;
            SetText(_effectsText, EffectRules.Label(EffectSettings.Quality));
            SetText(_soundText, AudioRules.SoundLabel(SoundSettings.SoundLevel));
            SetText(_musicText, AudioRules.MusicLabel(SoundSettings.MusicLevel));
            RefreshTutorialLabel();
            SetText(_languageText, LanguageSettings.Label(LanguageSettings.Language));
            StatsSystem stats = StatsSystem.Current;
            if (stats == null || stats.Book == null)
            {
                SetText(_tableText, Loc.T("Statistics are not available."));
                SetText(_stagesText, "");
                SetText(_summaryText, "");
                return;
            }
            Bottleneck current = stats.Bottlenecks.Current(out int minutes);
            SetText(_tableText, StatsFormat.Table(stats.Book.Today, stats.Book.Yesterday));
            SetText(_stagesText, StatsFormat.Stages(current));
            SetText(_summaryText, StatsFormat.Summary(current, minutes));
        }

        private void SetOpen(bool open)
        {
            if (_panel != null && _panel.activeSelf != open)
            {
                _panel.SetActive(open);
            }
            if (_openButton != null && _openButton.gameObject.activeSelf == open)
            {
                _openButton.gameObject.SetActive(!open);
            }
            // STEP 122: only what this window hid comes back (developer buttons stay off in a release build)
            if (open)
            {
                foreach (GameObject target in _hideWhileOpen)
                {
                    if (target != null && target.activeSelf)
                    {
                        target.SetActive(false);
                        _hiddenByMe.Add(target);
                    }
                }
            }
            else
            {
                foreach (GameObject target in _hiddenByMe)
                {
                    if (target != null && !target.activeSelf)
                    {
                        target.SetActive(true);
                    }
                }
                _hiddenByMe.Clear();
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
