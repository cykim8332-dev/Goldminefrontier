using System;
using GoldMineFrontier.Core;
using GoldMineFrontier.Workers;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GoldMineFrontier.UI
{
    /// <summary>
    /// One miner in the "Assign" picker (STEP 064): portrait in the type color, name, mining efficiency and a note — its status
    /// when it can be picked, or why not (On another vein, Unpaid, Busy); those lines are dimmed and cannot be tapped.
    /// STEP 122: a bar under the value (mining efficiency, or technique for a machine seat) and a fatigue bar (green / yellow / red),
    /// so a tired miner is seen before it is picked; colours from the theme.
    /// (광부 고르기 한 줄: 초상화·이름·채굴 효율·상태 또는 고를 수 없는 이유·채굴력 막대·피로도 막대)
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MinerPickRowView : MonoBehaviour
    {
        private static readonly Color Normal = new Color(0.16f, 0.17f, 0.19f, 1f);
        private static readonly Color Disabled = new Color(0.11f, 0.11f, 0.12f, 1f);
        private static readonly Color NoteColor = new Color(0.94f, 0.55f, 0.40f, 1f);

        [SerializeField] private Button _button;
        [SerializeField] private Image _background;
        [SerializeField] private Image _portrait;
        [SerializeField] private TMP_Text _initialsText;
        [SerializeField] private TMP_Text _nameText;
        [SerializeField] private TMP_Text _noteText;
        [SerializeField] private TMP_Text _miningText;

        [Header("STEP 122")]
        [SerializeField] private UiTheme _theme;
        [Tooltip("Under the value text: mining efficiency (or technique for a machine seat).")]
        [SerializeField] private UiBar _valueBar;
        [SerializeField] private UiBar _fatigueBar;

        private Action<GameId> _onPick;

        public GameId WorkerId { get; private set; }

        /// <summary>True when the miner can be assigned (line can be tapped).</summary>
        public bool IsAvailable { get; private set; }

        public Button Button => _button;
        public TMP_Text NameText => _nameText;
        public TMP_Text NoteText => _noteText;
        public TMP_Text MiningText => _miningText;
        public UiBar ValueBar => _valueBar;
        public UiBar FatigueBar => _fatigueBar;

        /// <summary>Shows the two bars (STEP 122): the value as a fraction (0..1) and the fatigue in its rule colour.</summary>
        public void SetBars(float valueFraction, int fatigue, FatigueRules rules)
        {
            if (_valueBar != null)
            {
                _valueBar.Show(valueFraction, IsAvailable ? UiColorRole.Accent : UiColorRole.TextMuted);
            }
            if (_fatigueBar != null)
            {
                _fatigueBar.Show(CrewFormat.FatigueFill(fatigue), CrewFormat.FatigueColor(fatigue, rules), CrewFormat.FatigueText(fatigue));
            }
        }

        private void Awake()
        {
            if (_button != null)
            {
                _button.onClick.AddListener(OnClicked);
            }
        }

        private void OnDestroy()
        {
            if (_button != null)
            {
                _button.onClick.RemoveListener(OnClicked);
            }
        }

        public void Show(WorkerState worker, int miningPermille, MinerActivity activity, AssignResult check, string currentVeinName, Action<GameId> onPick)
        {
            Show(worker, HireFormat.MiningText(miningPermille), activity, check == AssignResult.Success, JobFormat.PickNote(check, activity, currentVeinName), onPick);
        }

        /// <summary>
        /// Shows a miner with any value text (mining efficiency for a vein; STEP 072: "TEC 45 · 104%" for a machine seat) and its
        /// note (status when available, otherwise the reason).
        /// </summary>
        public void Show(WorkerState worker, string valueText, MinerActivity activity, bool available, string note, Action<GameId> onPick)
        {
            if (!gameObject.activeSelf)
            {
                gameObject.SetActive(true);
            }
            WorkerId = worker.Id;
            _onPick = onPick;
            IsAvailable = available;
            Color type = HireFormat.TypeColor(worker.DefinitionId);
            if (_portrait != null)
            {
                _portrait.color = IsAvailable ? type : type * 0.55f;
            }
            SetText(_initialsText, HireFormat.Initials(worker.Name));
            SetText(_nameText, worker.Name);
            SetText(_miningText, valueText);
            SetText(_noteText, note);
            if (_noteText != null)
            {
                _noteText.color = IsAvailable ? CrewFormat.ActivityColor(activity) : (_theme != null ? _theme.ColorOf(UiColorRole.Danger) : NoteColor);
            }
            if (_nameText != null)
            {
                _nameText.color = _theme != null ? _theme.ColorOf(IsAvailable ? UiColorRole.Text : UiColorRole.TextMuted)
                    : IsAvailable ? Color.white : new Color(0.62f, 0.62f, 0.64f, 1f);
            }
            if (_background != null)
            {
                _background.color = _theme != null ? (IsAvailable ? _theme.ColorOf(UiColorRole.PanelHeader) : _theme.ColorOf(UiColorRole.Panel))
                    : IsAvailable ? Normal : Disabled;
            }
            if (_button != null)
            {
                _button.interactable = IsAvailable;
            }
        }

        public void Hide()
        {
            WorkerId = GameId.None;
            IsAvailable = false;
            _onPick = null;
            if (gameObject.activeSelf)
            {
                gameObject.SetActive(false);
            }
        }

        private void OnClicked()
        {
            if (IsAvailable && WorkerId.IsValid)
            {
                _onPick?.Invoke(WorkerId);
            }
        }

        private static void SetText(TMP_Text text, string value)
        {
            value = Loc.T(value); // STEP 126-B: fixed English words in this window; translated sentences and numbers pass through
            if (text != null && text.text != value)
            {
                text.text = value;
            }
        }
    }
}
