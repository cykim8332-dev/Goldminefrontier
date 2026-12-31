using GoldMineFrontier.Construction;
using GoldMineFrontier.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GoldMineFrontier.UI
{
    /// <summary>
    /// The building window (STEP 096, developer decision: tap a building for a small window). Opens while a building is selected —
    /// except the buildings that have their own window (the starting gold plant, vault, crusher and fuel tank) — and shows its name, what may be
    /// done with it, and two buttons: Move (starts the building preview in move mode, "Move here") and "Demolish +$2,000", which asks
    /// once more ("Demolish …? +$2,000 back" with Demolish / Keep). Starting buildings show the window with both buttons locked.
    /// The buttons only call <see cref="ConstructionSystem"/> (UI never changes game state directly).
    /// (건물 창: 건물을 누르면 이름·가능 여부·Move·Demolish, 철거는 한 번 더 확인, 시작 건물은 잠김)
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BuildingInfoPanel : MonoBehaviour
    {
        [Tooltip("Selection to follow. Empty = the SelectionController in the scene.")]
        [SerializeField] private SelectionController _selection;

        [Tooltip("The building preview used for moving.")]
        [SerializeField] private BuildPreviewController _preview;

        [Tooltip("Buildings that open their own window instead (gold plant, vault, crusher, fuel tank).")]
        [SerializeField] private SelectableObject[] _ownWindows = new SelectableObject[0];

        [SerializeField] private GameObject _panel;
        [SerializeField] private TMP_Text _titleText;
        [SerializeField] private TMP_Text _statusText;
        [SerializeField] private TMP_Text _upkeepText;
        [SerializeField] private Button _closeButton;

        [Header("Move / demolish")]
        [SerializeField] private GameObject _buttonRow;
        [SerializeField] private Button _moveButton;
        [SerializeField] private Button _demolishButton;
        [SerializeField] private TMP_Text _demolishText;

        [Header("Asking before demolishing")]
        [SerializeField] private GameObject _confirmRow;
        [SerializeField] private TMP_Text _confirmText;
        [SerializeField] private Button _confirmButton;
        [SerializeField] private Button _keepButton;

        [SerializeField] private Color _canColor = new Color(0.45f, 0.9f, 0.45f);
        [SerializeField] private Color _lockedColor = new Color(0.8f, 0.8f, 0.8f);

        private GameId _shownId;
        private bool _asking;

        public bool IsOpen => _panel != null && _panel.activeSelf;

        /// <summary>The building shown now, or None.</summary>
        public GameId ShownId => _shownId;

        /// <summary>True while "Demolish …?" is asked.</summary>
        public bool IsAsking => _asking && IsOpen;

        /// <summary>The answer of the last demolish (STEP 096).</summary>
        public BuildingChangeResult LastDemolishResult { get; private set; } = BuildingChangeResult.NotReady;

        public TMP_Text TitleText => _titleText;
        public TMP_Text StatusText => _statusText;
        public Button MoveButton => _moveButton;
        public Button DemolishButton => _demolishButton;
        public TMP_Text DemolishText => _demolishText;
        public TMP_Text ConfirmText => _confirmText;
        public Button ConfirmButton => _confirmButton;
        public Button KeepButton => _keepButton;

        private void Awake()
        {
            AddListener(_closeButton, OnCloseClicked);
            AddListener(_moveButton, OnMoveClicked);
            AddListener(_demolishButton, OnDemolishClicked);
            AddListener(_confirmButton, OnConfirmClicked);
            AddListener(_keepButton, OnKeepClicked);
            SetOpen(false);
        }

        private void OnDestroy()
        {
            RemoveListener(_closeButton, OnCloseClicked);
            RemoveListener(_moveButton, OnMoveClicked);
            RemoveListener(_demolishButton, OnDemolishClicked);
            RemoveListener(_confirmButton, OnConfirmClicked);
            RemoveListener(_keepButton, OnKeepClicked);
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
            ConstructionSystem construction = ConstructionSystem.Current;
            BuildingState building = null;
            if (selected != null && selected.Kind == EntityKind.Building && !HasOwnWindow(selected) && construction != null
                && construction.Buildings != null)
            {
                construction.Buildings.TryGet(selected.Id, out building);
            }
            if (building == null)
            {
                _shownId = GameId.None;
                _asking = false;
                SetOpen(false);
                return;
            }
            if (building.Id != _shownId)
            {
                _shownId = building.Id;
                _asking = false;
            }
            SetOpen(true);
            BuildingChangeResult canMove = construction.CanMove(building.Id);
            BuildingChangeResult canDemolish = construction.CanDemolish(building.Id);
            long refund = BuildingChanges.RefundOf(building);
            SetText(_titleText, Loc.T(building.Card.DisplayName));
            SetText(_statusText, BuildFormat.ChangeText(canMove, canDemolish));
            if (_statusText != null)
            {
                _statusText.color = canMove == BuildingChangeResult.Success ? _canColor : _lockedColor;
            }
            SetText(_upkeepText, Loc.F("{0} / day", Money.Format(building.Card.OperatingCostPerDay)));
            SetText(_demolishText, BuildFormat.DemolishButtonText(refund));
            SetText(_confirmText, BuildFormat.ConfirmDemolishText(building.Card.DisplayName, refund));
            if (_moveButton != null)
            {
                _moveButton.interactable = canMove == BuildingChangeResult.Success;
            }
            if (_demolishButton != null)
            {
                _demolishButton.interactable = canDemolish == BuildingChangeResult.Success;
            }
            if (_asking && canDemolish != BuildingChangeResult.Success)
            {
                _asking = false;
            }
            SetActive(_buttonRow, !_asking);
            SetActive(_confirmRow, _asking);
            SetActive(_confirmText != null ? _confirmText.gameObject : null, _asking);
        }

        /// <summary>Move: closes the window and starts moving the building (public for tests).</summary>
        public void OnMoveClicked()
        {
            GameId id = _shownId;
            if (!id.IsValid || _preview == null)
            {
                return;
            }
            _asking = false;
            _preview.BeginMove(id); // clears the selection, so this window closes
            Refresh();
        }

        /// <summary>Demolish: asks once more (public for tests).</summary>
        public void OnDemolishClicked()
        {
            if (_shownId.IsValid && ConstructionSystem.Current != null && ConstructionSystem.Current.CanDemolish(_shownId) == BuildingChangeResult.Success)
            {
                _asking = true;
            }
            Refresh();
        }

        /// <summary>The second Demolish: demolishes and closes the window (public for tests).</summary>
        public void OnConfirmClicked()
        {
            if (!_asking || !_shownId.IsValid || ConstructionSystem.Current == null)
            {
                return;
            }
            _asking = false;
            LastDemolishResult = ConstructionSystem.Current.TryDemolish(_shownId, out _);
            if (LastDemolishResult == BuildingChangeResult.Success && _selection != null)
            {
                _selection.SetSelection(null);
            }
            Refresh();
        }

        /// <summary>Keep: back to the two buttons (public for tests).</summary>
        public void OnKeepClicked()
        {
            _asking = false;
            Refresh();
        }

        private void OnCloseClicked()
        {
            _asking = false;
            if (_selection != null)
            {
                _selection.SetSelection(null);
            }
            Refresh();
        }

        private bool HasOwnWindow(SelectableObject selected)
        {
            foreach (SelectableObject own in _ownWindows)
            {
                if (own != null && own == selected)
                {
                    return true;
                }
            }
            return false;
        }

        private void SetOpen(bool open)
        {
            if (_panel != null && _panel.activeSelf != open)
            {
                _panel.SetActive(open);
            }
        }

        private static void SetActive(GameObject target, bool active)
        {
            if (target != null && target.activeSelf != active)
            {
                target.SetActive(active);
            }
        }

        private static void SetText(TMP_Text text, string value)
        {
            if (text != null && text.text != value)
            {
                text.text = value;
            }
        }

        private static void AddListener(Button button, UnityEngine.Events.UnityAction action)
        {
            if (button != null)
            {
                button.onClick.AddListener(action);
            }
        }

        private static void RemoveListener(Button button, UnityEngine.Events.UnityAction action)
        {
            if (button != null)
            {
                button.onClick.RemoveListener(action);
            }
        }
    }
}
