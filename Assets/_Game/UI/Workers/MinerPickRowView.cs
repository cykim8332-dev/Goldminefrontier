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
    /// (광부 고르기 한 줄: 초상화·이름·채굴 효율·상태 또는 고를 수 없는 이유)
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

        private Action<GameId> _onPick;

        public GameId WorkerId { get; private set; }

        /// <summary>True when the miner can be assigned (line can be tapped).</summary>
        public bool IsAvailable { get; private set; }

        public Button Button => _button;
        public TMP_Text NameText => _nameText;
        public TMP_Text NoteText => _noteText;
        public TMP_Text MiningText => _miningText;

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
                _noteText.color = IsAvailable ? CrewFormat.ActivityColor(activity) : NoteColor;
            }
            if (_nameText != null)
            {
                _nameText.color = IsAvailable ? Color.white : new Color(0.62f, 0.62f, 0.64f, 1f);
            }
            if (_background != null)
            {
                _background.color = IsAvailable ? Normal : Disabled;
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
            if (text != null && text.text != value)
            {
                text.text = value;
            }
        }
    }
}
