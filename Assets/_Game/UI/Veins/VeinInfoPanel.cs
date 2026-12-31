using GoldMineFrontier.Core;
using GoldMineFrontier.Mining;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GoldMineFrontier.UI
{
    /// <summary>
    /// Ore vein info panel (STEP 048, developer decision: tall panel on the right under the top bar).
    /// Opens when an ore vein is selected and shows its real state: remaining ore, grade, hardness, difficulty,
    /// workers, ore taken so far and status (mining / stopped / depleted). Follows selection changes, closes when the
    /// selection is cleared. Texts are rebuilt only when a value changed. The stop/resume button only calls
    /// <see cref="OreVeins.TrySetStopped"/> (UI never changes game state directly).
    /// (광맥 정보 창: 광맥을 고르면 열리고, 실제 상태를 보여 주며, 선택이 바뀌면 갱신, 해제되면 닫힘)
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class VeinInfoPanel : MonoBehaviour
    {
        private const string Missing = "-";

        [Tooltip("Selection to follow. Empty = the SelectionController in the scene.")]
        [SerializeField] private SelectionController _selection;

        [Tooltip("The panel object shown while a vein is selected.")]
        [SerializeField] private GameObject _panel;

        [Header("Texts")]
        [SerializeField] private TMP_Text _titleText;
        [SerializeField] private TMP_Text _statusText;
        [SerializeField] private TMP_Text _remainingText;
        [SerializeField] private TMP_Text _gradeText;
        [SerializeField] private TMP_Text _hardnessText;
        [SerializeField] private TMP_Text _difficultyText;
        [SerializeField] private TMP_Text _workersText;
        [SerializeField] private TMP_Text _producedText;

        [Header("Buttons")]
        [SerializeField] private Button _stopButton;
        [SerializeField] private TMP_Text _stopButtonText;
        [SerializeField] private Button _closeButton;

        [Tooltip("STEP 122-B: how much ore is left of the starting reserve.")]
        [SerializeField] private UiBar _remainingBar;

        [Header("Colors")]
        [SerializeField] private Color _miningColor = new Color(0.45f, 0.90f, 0.45f, 1f);
        [SerializeField] private Color _stoppedColor = new Color(0.95f, 0.70f, 0.15f, 1f);
        [SerializeField] private Color _depletedColor = new Color(0.95f, 0.35f, 0.30f, 1f);

        private GameId _shownId;
        private bool _hasValues;
        private long _remaining;
        private long _produced;
        private int _workers;
        private bool _stopped;

        /// <summary>Vein shown now, or None when the panel is closed.</summary>
        public GameId ShownVeinId => _shownId;

        public bool IsOpen => _panel != null && _panel.activeSelf;

        public TMP_Text TitleText => _titleText;
        public TMP_Text StatusText => _statusText;
        public TMP_Text RemainingText => _remainingText;
        public UiBar RemainingBar => _remainingBar;
        public TMP_Text GradeText => _gradeText;
        public TMP_Text HardnessText => _hardnessText;
        public TMP_Text DifficultyText => _difficultyText;
        public TMP_Text WorkersText => _workersText;
        public TMP_Text ProducedText => _producedText;
        public Button StopButton => _stopButton;
        public TMP_Text StopButtonText => _stopButtonText;
        public Button CloseButton => _closeButton;

        private void Awake()
        {
            if (_stopButton != null)
            {
                _stopButton.onClick.AddListener(OnStopClicked);
            }
            if (_closeButton != null)
            {
                _closeButton.onClick.AddListener(OnCloseClicked);
            }
            SetOpen(false);
        }

        private void OnDestroy()
        {
            if (_stopButton != null)
            {
                _stopButton.onClick.RemoveListener(OnStopClicked);
            }
            if (_closeButton != null)
            {
                _closeButton.onClick.RemoveListener(OnCloseClicked);
            }
        }

        private void LateUpdate()
        {
            Refresh();
        }

        /// <summary>Opens, updates or closes the panel for the current selection (every frame; public for tests).</summary>
        public void Refresh()
        {
            if (_selection == null)
            {
                _selection = FindAnyObjectByType<SelectionController>();
            }
            SelectableObject selected = _selection != null ? _selection.Current : null;
            OreVeinState vein = null;
            if (selected != null && selected.Kind == EntityKind.OreVein && MiningSystem.Current != null && MiningSystem.Current.Veins != null)
            {
                MiningSystem.Current.Veins.TryGet(selected.Id, out vein);
            }

            if (vein == null)
            {
                if (_shownId.IsValid || IsOpen)
                {
                    _shownId = GameId.None;
                    _hasValues = false;
                    SetOpen(false);
                }
                return;
            }

            if (vein.Id != _shownId)
            {
                _shownId = vein.Id;
                _hasValues = false;
                ShowFixedValues(vein);
                SetOpen(true);
            }
            if (!_hasValues || vein.RemainingKilograms != _remaining || vein.ProducedKilograms != _produced
                || vein.WorkerCount != _workers || vein.IsStopped != _stopped)
            {
                ShowChangingValues(vein);
            }
        }

        private void ShowFixedValues(OreVeinState vein)
        {
            SetText(_titleText, Loc.T(vein.DisplayName));
            SetText(_gradeText, VeinInfoFormat.GradeText(vein.Grade));
            SetText(_hardnessText, VeinInfoFormat.LevelsText(vein.RockHardness, Data.OreVeinDefinition.MaxHardness,
                vein.MiningDifficulty, Data.OreVeinDefinition.MaxDifficulty)); // STEP 072: one line "Hard · Diff"
            SetText(_difficultyText, VeinInfoFormat.LevelText(vein.MiningDifficulty, Data.OreVeinDefinition.MaxDifficulty));
        }

        private void ShowChangingValues(OreVeinState vein)
        {
            _hasValues = true;
            _remaining = vein.RemainingKilograms;
            _produced = vein.ProducedKilograms;
            _workers = vein.WorkerCount;
            _stopped = vein.IsStopped;

            SetText(_remainingText, VeinInfoFormat.RemainingText(_remaining, vein.InitialReserveKilograms));
            if (_remainingBar != null)
            {
                _remainingBar.Show(EquipmentInfoFormat.Fill(_remaining, vein.InitialReserveKilograms), UiColorRole.Accent);
            }
            SetText(_producedText, VeinInfoFormat.ProducedText(_produced));
            SetText(_workersText, VeinInfoFormat.WorkersText(_workers, vein.MaxWorkers));
            SetText(_statusText, VeinInfoFormat.StatusText(_stopped, vein.IsDepleted));
            if (_statusText != null)
            {
                _statusText.color = vein.IsDepleted ? _depletedColor : _stopped ? _stoppedColor : _miningColor;
            }
            SetText(_stopButtonText, VeinInfoFormat.StopButtonText(_stopped));
            if (_stopButton != null)
            {
                _stopButton.interactable = !vein.IsDepleted; // nothing left to stop or resume
            }
        }

        private void SetOpen(bool open)
        {
            if (_panel != null && _panel.activeSelf != open)
            {
                _panel.SetActive(open);
            }
            if (!open)
            {
                SetText(_titleText, Missing);
            }
        }

        private static void SetText(TMP_Text text, string value)
        {
            value = Loc.T(value); // STEP 126-B: fixed English words in this window; translated sentences and numbers pass through
            if (text != null)
            {
                text.text = value;
            }
        }

        private void OnStopClicked()
        {
            if (_shownId.IsValid && MiningSystem.Current != null && MiningSystem.Current.Veins.TryGet(_shownId, out OreVeinState vein))
            {
                MiningSystem.Current.Veins.TrySetStopped(_shownId, !vein.IsStopped);
                Refresh();
            }
        }

        private void OnCloseClicked()
        {
            if (_selection != null)
            {
                _selection.SetSelection(null);
            }
            Refresh();
        }
    }
}
