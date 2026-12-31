using GoldMineFrontier.Core;
using GoldMineFrontier.Mining;
using GoldMineFrontier.Workers;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GoldMineFrontier.UI
{
    /// <summary>
    /// The Operator line of a vein's info window (STEP 072, developer decision: pick the operator in the vein window): the
    /// operator of the vein's excavator ("Kim · Driving" / "· Walking" / "· Resting", or "None"), an X button that lets it get
    /// out, and "Pick" / "Change" which opens the miner picker in operator mode. Without an excavator on the vein the line shows
    /// "-" and its buttons are off. Seats change only through <see cref="EquipmentOperators"/>.
    /// (광맥 창의 운전원 줄: 운전원 이름·상태, X 하차, Pick/Change 고르기)
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class VeinOperatorView : MonoBehaviour
    {
        [SerializeField] private VeinInfoPanel _veinPanel;
        [SerializeField] private MinerPickerPanel _picker;
        [SerializeField] private TMP_Text _seatText;
        [SerializeField] private Button _releaseButton;
        [SerializeField] private Button _pickButton;
        [SerializeField] private TMP_Text _pickText;
        [SerializeField] private Color _drivingColor = new Color(0.45f, 0.90f, 0.45f, 1f);
        [SerializeField] private Color _waitingColor = new Color(0.95f, 0.70f, 0.15f, 1f);
        [SerializeField] private Color _idleColor = new Color(0.78f, 0.80f, 0.84f, 1f);

        private GameId _shownVein;
        private GameId _shownMachine;

        public TMP_Text SeatText => _seatText;
        public Button ReleaseButton => _releaseButton;
        public Button PickButton => _pickButton;
        public TMP_Text PickText => _pickText;

        private void Awake()
        {
            if (_releaseButton != null)
            {
                _releaseButton.onClick.AddListener(OnReleaseClicked);
            }
            if (_pickButton != null)
            {
                _pickButton.onClick.AddListener(OnPickClicked);
            }
        }

        private void OnDestroy()
        {
            if (_releaseButton != null)
            {
                _releaseButton.onClick.RemoveListener(OnReleaseClicked);
            }
            if (_pickButton != null)
            {
                _pickButton.onClick.RemoveListener(OnPickClicked);
            }
        }

        private void LateUpdate()
        {
            Refresh();
        }

        /// <summary>Redraws the line for the shown vein (every frame; public for tests).</summary>
        public void Refresh()
        {
            _shownVein = _veinPanel != null && _veinPanel.IsOpen ? _veinPanel.ShownVeinId : GameId.None;
            WorkerSystem workers = WorkerSystem.Current;
            EquipmentOperators operators = workers != null ? workers.Operators : null;
            _shownMachine = GameId.None;
            if (_shownVein.IsValid && operators != null && MiningSystem.Current != null && MiningSystem.Current.Veins != null
                && MiningSystem.Current.Veins.TryGet(_shownVein, out OreVeinState vein) && vein.HasEquipment)
            {
                _shownMachine = vein.EquipmentId;
            }
            if (!_shownMachine.IsValid)
            {
                SetSeat(OperatorFormat.NoMachine, _idleColor);
                SetButtons(OperatorFormat.Pick, false, false);
                return;
            }
            GameId op = operators.OperatorOf(_shownMachine);
            if (!op.IsValid)
            {
                SetSeat(OperatorFormat.None, _waitingColor);
                SetButtons(OperatorFormat.Pick, true, false);
                return;
            }
            string name = workers.Roster.TryGet(op, out WorkerState worker) ? worker.Name : op.ToString();
            bool aboard = operators.IsAboard(op);
            MinerActivity activity = workers.Activities.Get(op);
            bool driving = aboard && activity == MinerActivity.Driving;
            SetSeat(OperatorFormat.SeatText(name, aboard, activity), driving ? _drivingColor : _waitingColor);
            SetButtons(OperatorFormat.Change, true, true);
        }

        private void SetSeat(string text, Color color)
        {
            text = Loc.T(text); // STEP 126-B
            if (_seatText != null)
            {
                if (_seatText.text != text)
                {
                    _seatText.text = text;
                }
                _seatText.color = color;
            }
        }

        private void SetButtons(string pickText, bool canPick, bool canRelease)
        {
            pickText = Loc.T(pickText); // STEP 126-B
            if (_pickText != null && _pickText.text != pickText)
            {
                _pickText.text = pickText;
            }
            if (_pickButton != null)
            {
                _pickButton.interactable = canPick;
            }
            if (_releaseButton != null)
            {
                _releaseButton.interactable = canRelease;
            }
        }

        /// <summary>Opens the operator picker for the shown machine; a second tap closes it (the button calls this).</summary>
        public void OnPickClicked()
        {
            if (_picker == null || !_shownMachine.IsValid)
            {
                return;
            }
            if (_picker.IsOpen && _picker.IsOperatorMode && _picker.EquipmentId == _shownMachine)
            {
                _picker.Close();
            }
            else
            {
                _picker.OpenOperator(_shownVein, _shownMachine);
            }
        }

        /// <summary>The operator gets out of the shown machine (the X button calls this).</summary>
        public void OnReleaseClicked()
        {
            EquipmentOperators operators = WorkerSystem.Current != null ? WorkerSystem.Current.Operators : null;
            if (operators != null && _shownMachine.IsValid)
            {
                operators.TryRelease(_shownMachine);
            }
            Refresh();
        }
    }
}
