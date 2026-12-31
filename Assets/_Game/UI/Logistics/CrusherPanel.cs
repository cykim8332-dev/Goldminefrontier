using GoldMineFrontier.Core;
using GoldMineFrontier.Economy;
using GoldMineFrontier.Logistics;
using GoldMineFrontier.Processing;
using GoldMineFrontier.Vehicles;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GoldMineFrontier.UI
{
    /// <summary>
    /// Crusher window (STEP 076, developer decisions: requests are made automatically, three priorities and a small list). Opens while the
    /// scene's crusher is selected and shows the hopper, the Auto requests switch and up to <see cref="Rows"/> waiting transport requests,
    /// each with a priority button (Normal → High → Low) and Cancel. Commands go to <see cref="TransportRequests"/> only.
    /// STEP 083: the crusher status line, the crushed-ore output and the crusher On/Off switch (commands go to CrusherWork only).
    /// (쇄석기 창: 투입구 양, 자동 요청 켜기/끄기, 운송 요청 목록 — 우선순위 바꾸기·취소, 쇄석기 상태·출구·켜기/끄기)
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CrusherPanel : MonoBehaviour
    {
        /// <summary>Request lines in the window.</summary>
        public const int Rows = 3;

        [Tooltip("Selection to follow. Empty = the SelectionController in the scene.")]
        [SerializeField] private SelectionController _selection;

        [Tooltip("The crusher building in the scene (its selectable).")]
        [SerializeField] private SelectableObject _crusher;

        [Tooltip("The panel object shown while the crusher is selected.")]
        [SerializeField] private GameObject _panel;

        [SerializeField] private TMP_Text _titleText;
        [SerializeField] private TMP_Text _statusText;
        [SerializeField] private TMP_Text _hopperText;
        [Tooltip("STEP 123-B: bars under the hopper and output lines (green / yellow from 80% / red when full).")]
        [SerializeField] private UiBar _hopperBar;
        [SerializeField] private UiBar _outputBar;

        [Tooltip("STEP 083: crushed ore in the output.")]
        [SerializeField] private TMP_Text _outputText;

        [Tooltip("STEP 083: the crusher On/Off switch.")]
        [SerializeField] private Button _crusherButton;
        [SerializeField] private TMP_Text _crusherText;

        [SerializeField] private Color _runColor = new Color(0.45f, 0.9f, 0.45f);
        [SerializeField] private Color _waitColor = new Color(1f, 0.85f, 0.3f);
        [SerializeField] private Color _stopColor = new Color(1f, 0.45f, 0.4f);
        [SerializeField] private Color _offColor = new Color(0.8f, 0.8f, 0.8f);
        [SerializeField] private Button _autoButton;
        [SerializeField] private TMP_Text _autoText;
        [SerializeField] private TMP_Text _requestsTitleText;

        [Tooltip("One object per request line (hidden when there is no request for it).")]
        [SerializeField] private GameObject[] _requestRows = new GameObject[Rows];
        [SerializeField] private TMP_Text[] _requestTexts = new TMP_Text[Rows];
        [SerializeField] private Button[] _priorityButtons = new Button[Rows];
        [SerializeField] private TMP_Text[] _priorityTexts = new TMP_Text[Rows];
        [SerializeField] private Button[] _cancelButtons = new Button[Rows];
        [SerializeField] private Button _closeButton;

        private readonly GameId[] _shown = new GameId[Rows];

        public bool IsOpen => _panel != null && _panel.activeSelf;
        public SelectableObject Crusher => _crusher;
        public TMP_Text HopperText => _hopperText;
        public UiBar HopperBar => _hopperBar;
        public UiBar OutputBar => _outputBar;
        public TMP_Text StatusText => _statusText;
        public TMP_Text OutputText => _outputText;
        public TMP_Text CrusherText => _crusherText;
        public Button CrusherButton => _crusherButton;
        public TMP_Text AutoText => _autoText;
        public Button AutoButton => _autoButton;
        public TMP_Text RequestsTitleText => _requestsTitleText;

        public GameObject RequestRow(int i) => _requestRows[i];
        public TMP_Text RequestText(int i) => _requestTexts[i];
        public TMP_Text PriorityText(int i) => _priorityTexts[i];
        public Button PriorityButton(int i) => _priorityButtons[i];
        public Button CancelButton(int i) => _cancelButtons[i];

        /// <summary>The request shown on line <paramref name="i"/>, or None.</summary>
        public GameId ShownRequest(int i) => _shown[i];

        private void Awake()
        {
            if (_autoButton != null)
            {
                _autoButton.onClick.AddListener(OnAutoClicked);
            }
            if (_crusherButton != null)
            {
                _crusherButton.onClick.AddListener(OnCrusherClicked);
            }
            for (int i = 0; i < Rows; i++)
            {
                int row = i;
                if (_priorityButtons[i] != null)
                {
                    _priorityButtons[i].onClick.AddListener(() => OnPriorityClicked(row));
                }
                if (_cancelButtons[i] != null)
                {
                    _cancelButtons[i].onClick.AddListener(() => OnCancelClicked(row));
                }
            }
            if (_closeButton != null)
            {
                _closeButton.onClick.AddListener(OnCloseClicked);
            }
            SetOpen(false);
        }

        private void OnDestroy()
        {
            if (_autoButton != null)
            {
                _autoButton.onClick.RemoveListener(OnAutoClicked);
            }
            if (_crusherButton != null)
            {
                _crusherButton.onClick.RemoveListener(OnCrusherClicked);
            }
            for (int i = 0; i < Rows; i++)
            {
                _priorityButtons[i]?.onClick.RemoveAllListeners();
                _cancelButtons[i]?.onClick.RemoveAllListeners();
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
            LogisticsSystem logistics = LogisticsSystem.Current;
            Inventory inventory = InventorySystem.Current != null ? InventorySystem.Current.Inventory : null;
            bool open = selected != null && _crusher != null && selected == _crusher && logistics != null && logistics.Requests != null
                && inventory != null;
            SetOpen(open);
            if (!open)
            {
                return;
            }
            TransportRequests requests = logistics.Requests;
            GameId hopper = logistics.HopperStorageId;
            GameId source = logistics.SourceStorageId;
            SetText(_titleText, CrusherFormat.Title);
            CrusherWork crusher = ProcessingSystem.Current != null ? ProcessingSystem.Current.Crusher : null;
            CrusherState state = crusher != null ? crusher.State : CrusherState.Off;
            SetText(_statusText, crusher != null ? CrusherFormat.StateText(state, crusher.KilogramsPerMinute) : CrusherFormat.Status);
            if (_statusText != null)
            {
                _statusText.color = StateColor(state);
            }
            SetText(_outputText, CrusherFormat.OutputText(inventory.GetAmount(hopper, ResourceType.CrushedOre), inventory.GetCapacity(hopper, ResourceType.CrushedOre)));
            SetText(_crusherText, CrusherFormat.CrusherSwitchText(crusher != null && crusher.IsOn));
            SetText(_hopperText, CrusherFormat.HopperText(inventory.GetAmount(hopper, ResourceType.RawOre), inventory.GetCapacity(hopper, ResourceType.RawOre)));
            SetText(_autoText, CrusherFormat.AutoText(requests.IsAutoEnabled));
            ShowBar(_hopperBar, inventory.GetAmount(hopper, ResourceType.RawOre), inventory.GetCapacity(hopper, ResourceType.RawOre));
            ShowBar(_outputBar, inventory.GetAmount(hopper, ResourceType.CrushedOre), inventory.GetCapacity(hopper, ResourceType.CrushedOre));
            SetText(_requestsTitleText, CrusherFormat.RequestsTitle(requests.Count));
            for (int i = 0; i < Rows; i++)
            {
                TransportRequest request = i < requests.Count ? requests.Requests[i] : null;
                _shown[i] = request != null ? request.Id : GameId.None;
                if (_requestRows[i] != null && _requestRows[i].activeSelf != (request != null))
                {
                    _requestRows[i].SetActive(request != null);
                }
                if (request == null)
                {
                    continue;
                }
                bool taken = request.State == TransportRequestState.InProgress; // STEP 080: a truck carries it
                SetText(_requestTexts[i], taken ? CrusherFormat.InProgressText(request, TruckName(request.TruckId))
                    : CrusherFormat.RequestText(request, source, hopper));
                if (_priorityButtons[i] != null)
                {
                    _priorityButtons[i].interactable = !taken;
                }
                SetText(_priorityTexts[i], CrusherFormat.PriorityText(request.Priority));
                SetText(_cancelButtons[i] != null ? _cancelButtons[i].GetComponentInChildren<TMP_Text>() : null, CrusherFormat.Cancel);
            }
        }

        private static void ShowBar(UiBar bar, long amount, long capacity)
        {
            if (bar != null)
            {
                bar.Show(capacity <= 0 ? 0f : amount / (float)capacity, StorageFormat.Color(amount, capacity));
            }
        }

        // STEP 080: the name of the truck carrying a request.
        private static string TruckName(GameId truckId) =>
            VehicleSystem.Current != null && VehicleSystem.Current.Fleet != null && VehicleSystem.Current.Fleet.TryGet(truckId, out EquipmentState t)
            && t.Model != null ? t.Model.DisplayName : truckId.ToString();

        /// <summary>STEP 083: switches the crusher on or off (the Crusher button calls this).</summary>
        public void OnCrusherClicked()
        {
            CrusherWork crusher = ProcessingSystem.Current != null ? ProcessingSystem.Current.Crusher : null;
            if (crusher != null && IsOpen)
            {
                crusher.SetOn(!crusher.IsOn);
            }
            Refresh();
        }

        private Color StateColor(CrusherState state)
        {
            switch (state)
            {
                case CrusherState.Crushing: return _runColor;
                case CrusherState.NoOre: return _waitColor;
                case CrusherState.OutputFull: return _stopColor;
                default: return _offColor;
            }
        }

        /// <summary>Switches automatic requests (the Auto button calls this).</summary>
        public void OnAutoClicked()
        {
            TransportRequests requests = LogisticsSystem.Current != null ? LogisticsSystem.Current.Requests : null;
            if (requests != null && IsOpen)
            {
                requests.SetAutoEnabled(!requests.IsAutoEnabled);
            }
            Refresh();
        }

        /// <summary>Gives the request on line <paramref name="row"/> the next priority.</summary>
        public void OnPriorityClicked(int row)
        {
            TransportRequests requests = LogisticsSystem.Current != null ? LogisticsSystem.Current.Requests : null;
            if (requests != null && IsOpen && row >= 0 && row < Rows && requests.TryGet(_shown[row], out TransportRequest request))
            {
                requests.TrySetPriority(request.Id, TransportRequests.NextPriority(request.Priority));
            }
            Refresh();
        }

        /// <summary>Cancels the request on line <paramref name="row"/>.</summary>
        public void OnCancelClicked(int row)
        {
            TransportRequests requests = LogisticsSystem.Current != null ? LogisticsSystem.Current.Requests : null;
            if (requests != null && IsOpen && row >= 0 && row < Rows && _shown[row].IsValid)
            {
                requests.TryCancel(_shown[row]);
            }
            Refresh();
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
