using GoldMineFrontier.Core;
using GoldMineFrontier.Processing;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GoldMineFrontier.UI
{
    /// <summary>
    /// Gold plant window (STEP 084, developer decision: a small window). Opens while the scene's gold plant is selected and shows the
    /// plant's status line (green / yellow / red / grey), the crushed ore waiting in the crusher output, the recovery, the gold made so far
    /// and the Plant On/Off switch. Commands go to <see cref="GoldPlantWork"/> only.
    /// (금 가공 시설 창: 상태·가져올 가공 광석·회수율·만든 금·켜기/끄기)
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class GoldPlantPanel : MonoBehaviour
    {
        [Tooltip("Selection to follow. Empty = the SelectionController in the scene.")]
        [SerializeField] private SelectionController _selection;

        [Tooltip("The gold plant building in the scene (its selectable).")]
        [SerializeField] private SelectableObject _plant;

        [Tooltip("The panel object shown while the gold plant is selected.")]
        [SerializeField] private GameObject _panel;

        [SerializeField] private TMP_Text _titleText;
        [SerializeField] private TMP_Text _statusText;
        [SerializeField] private TMP_Text _feedText;
        [SerializeField] private TMP_Text _recoveryText;
        [SerializeField] private TMP_Text _madeText;
        [SerializeField] private Button _switchButton;
        [SerializeField] private TMP_Text _switchText;
        [SerializeField] private Button _closeButton;

        [SerializeField] private Color _runColor = new Color(0.45f, 0.9f, 0.45f);
        [SerializeField] private Color _waitColor = new Color(1f, 0.85f, 0.3f);
        [SerializeField] private Color _stopColor = new Color(1f, 0.45f, 0.4f);
        [SerializeField] private Color _offColor = new Color(0.8f, 0.8f, 0.8f);

        public bool IsOpen => _panel != null && _panel.activeSelf;
        public SelectableObject Plant => _plant;
        public TMP_Text StatusText => _statusText;
        public TMP_Text FeedText => _feedText;
        public TMP_Text RecoveryText => _recoveryText;
        public TMP_Text MadeText => _madeText;
        public Button SwitchButton => _switchButton;
        public TMP_Text SwitchText => _switchText;

        private void Awake()
        {
            if (_switchButton != null)
            {
                _switchButton.onClick.AddListener(OnSwitchClicked);
            }
            if (_closeButton != null)
            {
                _closeButton.onClick.AddListener(OnCloseClicked);
            }
            SetOpen(false);
        }

        private void OnDestroy()
        {
            if (_switchButton != null)
            {
                _switchButton.onClick.RemoveListener(OnSwitchClicked);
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

        /// <summary>Opens, updates or closes the window for the current selection (every frame; public for tests).</summary>
        public void Refresh()
        {
            if (_selection == null)
            {
                _selection = FindAnyObjectByType<SelectionController>();
            }
            SelectableObject selected = _selection != null ? _selection.Current : null;
            GoldPlantWork plant = ProcessingSystem.Current != null ? ProcessingSystem.Current.GoldPlant : null;
            bool open = selected != null && _plant != null && selected == _plant && plant != null;
            SetOpen(open);
            if (!open)
            {
                return;
            }
            GoldPlantState state = plant.State;
            SetText(_titleText, GoldPlantFormat.Title);
            SetText(_statusText, GoldPlantFormat.StateText(state, plant.KilogramsPerMinute));
            if (_statusText != null)
            {
                _statusText.color = StateColor(state);
            }
            SetText(_feedText, GoldPlantFormat.FeedText(plant.FeedKilograms));
            SetText(_recoveryText, GoldPlantFormat.RecoveryText(plant.RecoveryPermille));
            SetText(_madeText, GoldPlantFormat.MadeText(plant.GoldMade));
            SetText(_switchText, GoldPlantFormat.SwitchText(plant.IsOn));
        }

        /// <summary>Switches the plant on or off (the Plant button calls this).</summary>
        public void OnSwitchClicked()
        {
            GoldPlantWork plant = ProcessingSystem.Current != null ? ProcessingSystem.Current.GoldPlant : null;
            if (plant != null && IsOpen)
            {
                plant.SetOn(!plant.IsOn);
            }
            Refresh();
        }

        private Color StateColor(GoldPlantState state)
        {
            switch (state)
            {
                case GoldPlantState.Processing: return _runColor;
                case GoldPlantState.NoOre: return _waitColor;
                case GoldPlantState.VaultFull: return _stopColor;
                default: return _offColor;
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

        private void SetOpen(bool open)
        {
            if (_panel != null && _panel.activeSelf != open)
            {
                _panel.SetActive(open);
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
