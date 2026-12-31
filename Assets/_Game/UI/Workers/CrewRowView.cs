using GoldMineFrontier.Workers;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GoldMineFrontier.UI
{
    /// <summary>
    /// One line of the crew list (STEP 059): placeholder portrait (type color + initials), name, type and mining efficiency.
    /// STEP 122: four small stat bars and a fatigue bar (green / yellow / red by the fatigue rules), colours from the theme.
    /// Tapping it selects the worker; the selected line is highlighted. Only displays; the panel handles taps.
    /// (광부 목록 한 줄: 초상화·이름·유형·채굴 효율·능력치 막대 4개·피로도 막대, 누르면 선택)
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CrewRowView : MonoBehaviour
    {
        private static readonly Color Normal = new Color(0.16f, 0.17f, 0.19f, 1f);
        private static readonly Color Selected = new Color(0.30f, 0.27f, 0.16f, 1f);
        private static readonly Color MiningTextColor = new Color(0.70f, 0.72f, 0.75f, 1f);
        private static readonly Color UnpaidTextColor = new Color(0.94f, 0.42f, 0.35f, 1f);

        [SerializeField] private Button _button;
        [SerializeField] private Image _background;
        [SerializeField] private Image _portrait;
        [SerializeField] private TMP_Text _initialsText;
        [SerializeField] private TMP_Text _nameText;
        [SerializeField] private TMP_Text _typeText;
        [SerializeField] private TMP_Text _miningText;

        [Tooltip("What the miner is doing (STEP 063), top right.")]
        [SerializeField] private TMP_Text _activityText;

        [Header("STEP 122")]
        [SerializeField] private UiTheme _theme;
        [Tooltip("Strength, endurance, skill, technique.")]
        [SerializeField] private UiBar[] _statBars = new UiBar[4];
        [SerializeField] private UiBar _fatigueBar;

        private int _shownFatigue = -1;
        private bool _shownKorean;

        /// <summary>The worker on this line, or None when the line is hidden.</summary>
        public Core.GameId WorkerId { get; private set; }

        public bool IsSelected { get; private set; }

        /// <summary>The worker is owed wages: the line shows a red "Unpaid" instead of mining (STEP 060).</summary>
        public bool IsUnpaid { get; private set; }
        public Button Button => _button;
        public TMP_Text NameText => _nameText;
        public TMP_Text TypeText => _typeText;
        public TMP_Text MiningText => _miningText;
        public TMP_Text ActivityText => _activityText;

        /// <summary>What the shown miner is doing (STEP 063).</summary>
        public MinerActivity Activity { get; private set; }

        /// <summary>Shows what the miner is doing; called every frame, only changes the text when the activity does.</summary>
        public void SetActivity(MinerActivity activity)
        {
            if (_activityText == null || (Activity == activity && _activityText.text.Length > 0 && _shownKorean == Loc.Translating))
            {
                Activity = activity;
                return;
            }
            Activity = activity;
            _shownKorean = Loc.Translating; // STEP 126-B: written again after the language changed
            _activityText.text = CrewFormat.ActivityText(activity);
            _activityText.color = CrewFormat.ActivityColor(activity);
        }
        public TMP_Text InitialsText => _initialsText;
        public Image Portrait => _portrait;

        /// <summary>Small stat bar, 0 strength, 1 endurance, 2 skill, 3 technique (STEP 122).</summary>
        public UiBar StatBar(int index) => _statBars[index];
        public UiBar FatigueBar => _fatigueBar;

        /// <summary>Shows the fatigue bar; called every frame, only redraws when the fatigue changes.</summary>
        public void SetFatigue(int fatigue, FatigueRules rules)
        {
            if (_fatigueBar == null || fatigue == _shownFatigue)
            {
                return;
            }
            _shownFatigue = fatigue;
            _fatigueBar.Show(CrewFormat.FatigueFill(fatigue), CrewFormat.FatigueColor(fatigue, rules), CrewFormat.FatigueText(fatigue));
        }

        public void Show(WorkerState worker, int miningPermille, bool selected, bool unpaid = false)
        {
            WorkerId = worker.Id;
            if (!gameObject.activeSelf)
            {
                gameObject.SetActive(true);
            }
            Color color = HireFormat.TypeColor(worker.DefinitionId);
            if (_portrait != null)
            {
                _portrait.color = color;
            }
            SetText(_initialsText, HireFormat.Initials(worker.Name));
            SetText(_nameText, worker.Name);
            SetText(_typeText, worker.Type != null ? Loc.T(worker.Type.DisplayName) : worker.DefinitionId);
            if (_typeText != null)
            {
                _typeText.color = HireFormat.TypeTextColor(worker.DefinitionId);
            }
            int[] stats = { worker.Stats.Strength, worker.Stats.Endurance, worker.Stats.Skill, worker.Stats.Technique };
            for (int i = 0; i < stats.Length && i < _statBars.Length; i++)
            {
                if (_statBars[i] != null)
                {
                    _statBars[i].Show(HireFormat.StatFill(stats[i]), UiColorRole.Accent, CrewFormat.StatBarText(i, stats[i]));
                }
            }
            _shownFatigue = -1; // another worker may now be on this line
            IsUnpaid = unpaid;
            SetText(_miningText, unpaid ? Loc.T(CrewFormat.UnpaidMark) : HireFormat.MiningText(miningPermille));
            if (_miningText != null)
            {
                _miningText.color = unpaid ? (_theme != null ? _theme.ColorOf(UiColorRole.Danger) : UnpaidTextColor)
                    : (_theme != null ? _theme.ColorOf(UiColorRole.TextMuted) : MiningTextColor);
            }
            SetSelected(selected);
        }

        public void SetSelected(bool selected)
        {
            IsSelected = selected;
            if (_background != null)
            {
                _background.color = _theme == null ? (selected ? Selected : Normal) : RowColor(_theme, selected);
            }
        }

        /// <summary>A list line on the theme: the header grey, warmed with the accent yellow when selected.</summary>
        public static Color RowColor(UiTheme theme, bool selected)
        {
            Color normal = theme.ColorOf(UiColorRole.PanelHeader);
            return selected ? Color.Lerp(normal, theme.ColorOf(UiColorRole.Accent), 0.35f) : normal;
        }

        public void Hide()
        {
            _shownFatigue = -1;
            WorkerId = Core.GameId.None;
            IsSelected = false;
            IsUnpaid = false;
            if (gameObject.activeSelf)
            {
                gameObject.SetActive(false);
            }
        }

        private static void SetText(TMP_Text text, string value)
        {
            if (text != null)
            {
                text.text = value;
            }
        }
    }
}
