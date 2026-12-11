using GoldMineFrontier.Core;
using GoldMineFrontier.Data;
using GoldMineFrontier.Mining;
using GoldMineFrontier.Vehicles;
using GoldMineFrontier.Workers;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GoldMineFrontier.UI
{
    /// <summary>
    /// Equipment info window (STEP 073, developer decision: tap a dump truck or an excavator to see a small window in the same
    /// place as the vein window). Opens when a machine is selected and shows its kind, work state, operator, fuel, load (truck)
    /// or work (excavator: the vein it is sent to) and durability; follows the selection and closes when it is cleared, so only
    /// one of the vein and equipment windows is open. Information only: it changes nothing.
    /// (장비 정보 창: 트럭·굴착기를 누르면 열림 — 종류·상태·운전원·연료·짐/작업·내구도, 선택을 따라감)
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class EquipmentInfoPanel : MonoBehaviour
    {
        private const string Missing = "-";

        [Tooltip("Selection to follow. Empty = the SelectionController in the scene.")]
        [SerializeField] private SelectionController _selection;

        [Tooltip("The panel object shown while a machine is selected.")]
        [SerializeField] private GameObject _panel;

        [Header("Texts")]
        [SerializeField] private TMP_Text _titleText;
        [SerializeField] private TMP_Text _statusText;
        [SerializeField] private TMP_Text _kindText;
        [SerializeField] private TMP_Text _operatorText;
        [SerializeField] private TMP_Text _fuelText;
        [SerializeField] private TMP_Text _loadLabel;
        [SerializeField] private TMP_Text _loadText;
        [SerializeField] private TMP_Text _durabilityText;

        [SerializeField] private Button _closeButton;

        [Header("Colors")]
        [SerializeField] private Color _workingColor = new Color(0.45f, 0.90f, 0.45f, 1f);
        [SerializeField] private Color _idleColor = new Color(0.78f, 0.80f, 0.84f, 1f);
        [SerializeField] private Color _problemColor = new Color(0.95f, 0.35f, 0.30f, 1f);

        private GameId _shownId;

        /// <summary>Machine shown now, or None when the window is closed.</summary>
        public GameId ShownEquipmentId => _shownId;

        public bool IsOpen => _panel != null && _panel.activeSelf;

        public TMP_Text TitleText => _titleText;
        public TMP_Text StatusText => _statusText;
        public TMP_Text KindText => _kindText;
        public TMP_Text OperatorText => _operatorText;
        public TMP_Text FuelText => _fuelText;
        public TMP_Text LoadLabel => _loadLabel;
        public TMP_Text LoadText => _loadText;
        public TMP_Text DurabilityText => _durabilityText;
        public Button CloseButton => _closeButton;

        private void Awake()
        {
            if (_closeButton != null)
            {
                _closeButton.onClick.AddListener(OnCloseClicked);
            }
            SetOpen(false);
        }

        private void OnDestroy()
        {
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
            EquipmentFleet fleet = VehicleSystem.Current != null ? VehicleSystem.Current.Fleet : null;
            EquipmentState machine = null;
            if (selected != null && selected.Kind == EntityKind.Equipment && fleet != null)
            {
                fleet.TryGet(selected.Id, out machine);
            }
            if (machine == null || machine.Model == null)
            {
                if (_shownId.IsValid || IsOpen)
                {
                    _shownId = GameId.None;
                    SetOpen(false);
                }
                return;
            }
            if (machine.Id != _shownId)
            {
                _shownId = machine.Id;
                SetOpen(true);
            }

            EquipmentDefinition model = machine.Model;
            bool truck = model.Category == EquipmentCategory.DumpTruck;
            SetText(_titleText, model.DisplayName);
            SetText(_kindText, EquipmentInfoFormat.KindText(model.Category));
            EquipmentWorkState state = machine.WorkState;
            SetText(_statusText, EquipmentInfoFormat.StateText(state));
            if (_statusText != null)
            {
                _statusText.color = state == EquipmentWorkState.Working ? _workingColor
                    : state == EquipmentWorkState.Broken || state == EquipmentWorkState.OutOfFuel ? _problemColor : _idleColor;
            }
            SetText(_operatorText, OperatorLine(machine.Id));
            SetText(_fuelText, EquipmentInfoFormat.FuelText(fleet.FuelMilliliters(machine.Id), fleet.FuelCapacityMilliliters(machine.Id)));
            SetText(_loadLabel, truck ? EquipmentInfoFormat.LoadLabel : EquipmentInfoFormat.WorkLabel);
            SetText(_loadText, truck
                ? EquipmentInfoFormat.LoadText(fleet.LoadKilograms(machine.Id), fleet.LoadCapacityKilograms(machine.Id))
                : EquipmentInfoFormat.WorkText(VeinName(machine.Id)));
            SetText(_durabilityText, EquipmentInfoFormat.DurabilityText(machine.Durability, model.MaxDurability));
        }

        private static string OperatorLine(GameId equipmentId)
        {
            WorkerSystem workers = WorkerSystem.Current;
            EquipmentOperators operators = workers != null ? workers.Operators : null;
            GameId op = operators != null ? operators.OperatorOf(equipmentId) : GameId.None;
            if (!op.IsValid)
            {
                return OperatorFormat.None;
            }
            string name = workers.Roster.TryGet(op, out WorkerState worker) ? worker.Name : op.ToString();
            return OperatorFormat.SeatText(name, operators.IsAboard(op), workers.Activities.Get(op));
        }

        private static string VeinName(GameId equipmentId)
        {
            EquipmentJobs jobs = WorkerSystem.Current != null ? WorkerSystem.Current.EquipmentJobs : null;
            GameId veinId = jobs != null ? jobs.FindVeinOf(equipmentId) : GameId.None;
            return veinId.IsValid && MiningSystem.Current != null && MiningSystem.Current.Veins.TryGet(veinId, out OreVeinState vein)
                ? vein.DisplayName : null;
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
            if (text != null && text.text != value)
            {
                text.text = value;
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
