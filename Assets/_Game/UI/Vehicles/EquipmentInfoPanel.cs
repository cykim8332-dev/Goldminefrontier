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
    /// one of the vein and equipment windows is open. STEP 074: a truck's operator and Test Drive. STEP 075: Refuel and Repair
    /// (through <see cref="EquipmentService"/>), durability shown red with "Worn" below the breakdown line.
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

        [Header("Truck (STEP 074)")]
        [Tooltip("Operator buttons on the Operator line (trucks only; an excavator gets its operator in the vein window).")]
        [SerializeField] private Button _releaseButton;
        [SerializeField] private Button _pickButton;
        [SerializeField] private TMP_Text _pickText;
        [SerializeField] private GameObject _driveRow;
        [SerializeField] private Button _driveButton;
        [SerializeField] private TMP_Text _driveText;
        [SerializeField] private MinerPickerPanel _picker;
        [Tooltip("Window height with the truck's Test Drive line / without it (STEP 075: both with the Refuel / Repair line).")]
        [SerializeField] private float _truckHeight = 704f;
        [SerializeField] private float _machineHeight = 602f;

        [Header("Fuel and repair (STEP 075)")]
        [SerializeField] private Button _refuelButton;
        [SerializeField] private TMP_Text _refuelText;
        [SerializeField] private Button _repairButton;
        [SerializeField] private TMP_Text _repairText;

        [Header("Bars (STEP 122-B)")]
        [SerializeField] private UiBar _fuelBar;
        [SerializeField] private UiBar _loadBar;
        [SerializeField] private UiBar _durabilityBar;

        [Header("Colors")]
        [SerializeField] private Color _workingColor = new Color(0.45f, 0.90f, 0.45f, 1f);
        [SerializeField] private Color _idleColor = new Color(0.78f, 0.80f, 0.84f, 1f);
        [SerializeField] private Color _problemColor = new Color(0.95f, 0.35f, 0.30f, 1f);
        [SerializeField] private Color _waitColor = new Color(0.98f, 0.82f, 0.30f, 1f); // STEP 081: waiting for a machine ahead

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
        public Button ReleaseButton => _releaseButton;
        public Button PickButton => _pickButton;
        public TMP_Text PickText => _pickText;
        public GameObject DriveRow => _driveRow;
        public Button DriveButton => _driveButton;
        public TMP_Text DriveText => _driveText;
        public Button RefuelButton => _refuelButton;
        public TMP_Text RefuelText => _refuelText;
        public Button RepairButton => _repairButton;
        public TMP_Text RepairText => _repairText;
        public UiBar FuelBar => _fuelBar;
        public UiBar LoadBar => _loadBar;
        public UiBar DurabilityBar => _durabilityBar;

        /// <summary>Result of the last Test Drive press, or null (for tests and the log).</summary>
        public string LastMessage { get; private set; }

        private void Awake()
        {
            if (_closeButton != null)
            {
                _closeButton.onClick.AddListener(OnCloseClicked);
            }
            if (_releaseButton != null)
            {
                _releaseButton.onClick.AddListener(OnReleaseClicked);
            }
            if (_pickButton != null)
            {
                _pickButton.onClick.AddListener(OnPickClicked);
            }
            if (_driveButton != null)
            {
                _driveButton.onClick.AddListener(OnDriveClicked);
            }
            if (_refuelButton != null)
            {
                _refuelButton.onClick.AddListener(OnRefuelClicked);
            }
            if (_repairButton != null)
            {
                _repairButton.onClick.AddListener(OnRepairClicked);
            }
            SetOpen(false);
        }

        private void OnDestroy()
        {
            if (_closeButton != null)
            {
                _closeButton.onClick.RemoveListener(OnCloseClicked);
            }
            if (_releaseButton != null)
            {
                _releaseButton.onClick.RemoveListener(OnReleaseClicked);
            }
            if (_pickButton != null)
            {
                _pickButton.onClick.RemoveListener(OnPickClicked);
            }
            if (_driveButton != null)
            {
                _driveButton.onClick.RemoveListener(OnDriveClicked);
            }
            if (_refuelButton != null)
            {
                _refuelButton.onClick.RemoveListener(OnRefuelClicked);
            }
            if (_repairButton != null)
            {
                _repairButton.onClick.RemoveListener(OnRepairClicked);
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
                    ClosePicker();
                    _shownId = GameId.None;
                    SetOpen(false);
                }
                return;
            }
            if (machine.Id != _shownId)
            {
                ClosePicker();
                LastMessage = null;
                _shownId = machine.Id;
                SetOpen(true);
            }

            EquipmentDefinition model = machine.Model;
            bool truck = model.Category == EquipmentCategory.DumpTruck;
            SetText(_titleText, Loc.T(model.DisplayName));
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
            SetText(_loadLabel, Loc.T(truck ? EquipmentInfoFormat.LoadLabel : EquipmentInfoFormat.WorkLabel));
            SetText(_loadText, truck
                ? EquipmentInfoFormat.LoadText(fleet.LoadKilograms(machine.Id), fleet.LoadCapacityKilograms(machine.Id))
                : EquipmentInfoFormat.WorkText(VeinName(machine.Id)));
            SetText(_durabilityText, EquipmentInfoFormat.DurabilityText(machine.Durability, model.MaxDurability));
            RefreshBars(machine, fleet, truck);
            RefreshService(machine);
            RefreshTruck(machine, truck);
        }

        // STEP 122-B: fuel (green / yellow / red), load (trucks only) and durability (red below the breakdown line) bars.
        private void RefreshBars(EquipmentState machine, EquipmentFleet fleet, bool truck)
        {
            if (_fuelBar != null)
            {
                float fuel = EquipmentInfoFormat.Fill(fleet.FuelMilliliters(machine.Id), fleet.FuelCapacityMilliliters(machine.Id));
                _fuelBar.Show(fuel, EquipmentInfoFormat.FuelColor(fuel));
            }
            if (_loadBar != null)
            {
                SetActive(_loadBar.gameObject, truck);
                if (truck)
                {
                    _loadBar.Show(EquipmentInfoFormat.Fill(fleet.LoadKilograms(machine.Id), fleet.LoadCapacityKilograms(machine.Id)), UiColorRole.Accent);
                }
            }
            if (_durabilityBar != null)
            {
                EquipmentService service = VehicleSystem.Current != null ? VehicleSystem.Current.Service : null;
                int line = service != null ? service.Rules.BreakdownBelowDurability : ServiceRules.Default.BreakdownBelowDurability;
                _durabilityBar.Show(EquipmentInfoFormat.Fill(machine.Durability, machine.Model.MaxDurability),
                    EquipmentInfoFormat.DurabilityColor(machine.Durability, line));
            }
        }

        // STEP 075: Refuel and Repair buttons, and a red durability below the breakdown line.
        private void RefreshService(EquipmentState machine)
        {
            EquipmentService service = VehicleSystem.Current != null ? VehicleSystem.Current.Service : null;
            bool worn = service != null && service.IsWorn(machine.Id);
            if (_durabilityText != null)
            {
                _durabilityText.color = worn ? _problemColor : _idleColor;
            }
            if (worn && machine.Model != null)
            {
                SetText(_durabilityText, EquipmentInfoFormat.WornText(machine.Durability, machine.Model.MaxDurability));
            }
            ServiceResult refuel = service != null ? service.CheckRefuel(machine.Id) : ServiceResult.UnknownEquipment;
            SetText(_refuelText, EquipmentInfoFormat.RefuelText(refuel));
            if (_refuelButton != null)
            {
                _refuelButton.interactable = refuel == ServiceResult.Success;
            }
            ServiceResult repair = service != null ? service.CheckRepair(machine.Id) : ServiceResult.UnknownEquipment;
            SetText(_repairText, EquipmentInfoFormat.RepairText(service != null ? service.RepairCost(machine.Id) : 0));
            if (_repairButton != null)
            {
                _repairButton.interactable = repair == ServiceResult.Success;
            }
        }

        /// <summary>Fills the shown machine's tank from the fuel tank building (the Refuel button calls this).</summary>
        public void OnRefuelClicked()
        {
            EquipmentService service = VehicleSystem.Current != null ? VehicleSystem.Current.Service : null;
            if (service != null && _shownId.IsValid)
            {
                LastMessage = EquipmentInfoFormat.ServiceProblemText(service.TryRefuel(_shownId));
            }
            Refresh();
        }

        /// <summary>Pays for and does the repair of the shown machine (the Repair button calls this).</summary>
        public void OnRepairClicked()
        {
            EquipmentService service = VehicleSystem.Current != null ? VehicleSystem.Current.Service : null;
            if (service != null && _shownId.IsValid)
            {
                LastMessage = EquipmentInfoFormat.ServiceProblemText(service.TryRepair(_shownId));
            }
            Refresh();
        }

        // STEP 074: operator buttons, Test Drive / Stop and the drive progress — trucks only.
        private void RefreshTruck(EquipmentState machine, bool truck)
        {
            SetActive(_driveRow, truck);
            SetActive(_releaseButton != null ? _releaseButton.gameObject : null, truck);
            SetActive(_pickButton != null ? _pickButton.gameObject : null, truck);
            if (_panel != null && _panel.transform is RectTransform rect)
            {
                float height = truck ? _truckHeight : _machineHeight;
                if (!Mathf.Approximately(rect.sizeDelta.y, height))
                {
                    rect.sizeDelta = new Vector2(rect.sizeDelta.x, height);
                }
            }
            if (!truck)
            {
                return;
            }
            WorkerSystem workers = WorkerSystem.Current;
            EquipmentOperators operators = workers != null ? workers.Operators : null;
            TruckDrives drives = workers != null ? workers.TruckDrives : null;
            GameId op = operators != null ? operators.OperatorOf(machine.Id) : GameId.None;
            SetText(_pickText, Loc.T(op.IsValid ? OperatorFormat.Change : OperatorFormat.Pick));
            if (_pickButton != null)
            {
                _pickButton.interactable = operators != null;
            }
            if (_releaseButton != null)
            {
                _releaseButton.interactable = op.IsValid;
            }
            // STEP 080: the drive button is the Auto haul switch.
            TruckHauling hauling = workers != null ? workers.TruckHauling : null;
            bool auto = hauling != null && hauling.IsAuto(machine.Id);
            HaulState haul = hauling != null ? hauling.StateOf(machine.Id) : HaulState.Off;
            SetText(_driveText, EquipmentInfoFormat.AutoHaulText(auto));
            if (_driveButton != null)
            {
                _driveButton.interactable = hauling != null && hauling.Dispatch != null;
            }
            bool driving = drives != null && drives.TryGetProgress(machine.Id, out RouteProgress route);
            if (driving && drives.TryGetProgress(machine.Id, out route))
            {
                bool aboard = op.IsValid && operators.IsAboard(op);
                // Loc.T: the fixed texts here are English constants; the sentences with numbers are already translated and pass through
                SetText(_statusText, Loc.T(!op.IsValid ? EquipmentInfoFormat.NeedsOperator
                    : !aboard ? ExcavatorFormat.OperatorWalking
                    : drives.IsBlockedAtSpot(machine.Id) ? EquipmentInfoFormat.HopperFull // STEP 079
                    : drives.IsUnloadingAtSpot(machine.Id) && VehicleSystem.Current != null && VehicleSystem.Current.Fleet != null
                        ? EquipmentInfoFormat.UnloadingStatus(VehicleSystem.Current.Fleet.LoadKilograms(machine.Id),
                            VehicleSystem.Current.Fleet.LoadCapacityKilograms(machine.Id)) // STEP 079
                    : drives.IsLoadingAtSpot(machine.Id) && VehicleSystem.Current != null && VehicleSystem.Current.Fleet != null
                        ? EquipmentInfoFormat.LoadingStatus(VehicleSystem.Current.Fleet.LoadKilograms(machine.Id),
                            VehicleSystem.Current.Fleet.LoadCapacityKilograms(machine.Id)) // STEP 078
                    : drives.TryGetSpotStatus(machine.Id, out string spot, out int place, out bool atSpot)
                        ? EquipmentInfoFormat.SpotStatus(spot, place, atSpot) // STEP 077
                    : hauling != null && hauling.IsOnTrip(machine.Id) && EquipmentInfoFormat.HaulText(haul) != null
                        ? EquipmentInfoFormat.HaulText(haul) // STEP 080
                        : EquipmentInfoFormat.DriveStatus(true, route.Index, route.PointCount)));
                if (_statusText != null)
                {
                    _statusText.color = op.IsValid && aboard && !drives.IsBlockedAtSpot(machine.Id) ? _workingColor : _problemColor;
                }
            }
            else if ((auto || haul == HaulState.Returning || haul == HaulState.Cancelled) && EquipmentInfoFormat.HaulText(haul) != null)
            {
                // STEP 080: waiting for work, or driving back after a trip.
                bool aboard = op.IsValid && operators.IsAboard(op);
                bool waiting = haul == HaulState.WaitingForWork;
                SetText(_statusText, Loc.T(waiting && !op.IsValid ? EquipmentInfoFormat.NeedsOperator
                    : waiting && !aboard ? ExcavatorFormat.OperatorWalking
                    : EquipmentInfoFormat.HaulText(haul)));
                if (_statusText != null)
                {
                    _statusText.color = waiting && (!op.IsValid || !aboard) ? _problemColor : waiting ? _idleColor : _workingColor;
                }
            }
            else if (drives != null && drives.LastProblem(machine.Id) != null && machine.WorkState != EquipmentWorkState.Moving
                && machine.WorkState != EquipmentWorkState.OutOfFuel && machine.WorkState != EquipmentWorkState.Broken)
            {
                SetText(_statusText, Loc.T("Test drive failed"));
                if (_statusText != null)
                {
                    _statusText.color = _problemColor;
                }
            }
            // STEP 081: on the way — standing still for a machine ahead, or giving up a jammed drive.
            TruckTraffic traffic = workers != null ? workers.Traffic : null;
            if (traffic != null && machine.WorkState == EquipmentWorkState.Moving)
            {
                bool recovering = traffic.IsRecovering(machine.Id);
                if (recovering || traffic.IsHeld(machine.Id))
                {
                    SetText(_statusText, Loc.T(recovering ? EquipmentInfoFormat.StuckRecovering : EquipmentInfoFormat.VehicleAhead));
                    if (_statusText != null)
                    {
                        _statusText.color = recovering ? _problemColor : _waitColor;
                    }
                }
            }
        }

        private void ClosePicker()
        {
            if (_picker != null && _picker.IsOpen && _picker.IsOperatorMode && !_picker.VeinId.IsValid)
            {
                _picker.Close();
            }
        }

        private static void SetActive(GameObject go, bool active)
        {
            if (go != null && go.activeSelf != active)
            {
                go.SetActive(active);
            }
        }

        /// <summary>Opens the operator picker for the shown truck; a second tap closes it (the Pick button calls this).</summary>
        public void OnPickClicked()
        {
            if (_picker == null || !_shownId.IsValid)
            {
                return;
            }
            if (_picker.IsOpen && _picker.IsOperatorMode && _picker.EquipmentId == _shownId)
            {
                _picker.Close();
            }
            else
            {
                _picker.OpenOperator(GameId.None, _shownId);
            }
        }

        /// <summary>The truck's operator gets out (the X button calls this).</summary>
        public void OnReleaseClicked()
        {
            EquipmentOperators operators = WorkerSystem.Current != null ? WorkerSystem.Current.Operators : null;
            if (operators != null && _shownId.IsValid)
            {
                operators.TryRelease(_shownId);
            }
            Refresh();
        }

        /// <summary>
        /// STEP 080: switches the shown truck's Auto haul on or off (the button calls this; off lets the current trip finish).
        /// </summary>
        public void OnDriveClicked()
        {
            TruckHauling hauling = WorkerSystem.Current != null ? WorkerSystem.Current.TruckHauling : null;
            if (hauling == null || !_shownId.IsValid)
            {
                return;
            }
            LastMessage = hauling.TrySetAuto(_shownId, !hauling.IsAuto(_shownId)) ? null : EquipmentInfoFormat.AutoHaulProblem;
            Refresh();
        }

        private static string OperatorLine(GameId equipmentId)
        {
            WorkerSystem workers = WorkerSystem.Current;
            EquipmentOperators operators = workers != null ? workers.Operators : null;
            GameId op = operators != null ? operators.OperatorOf(equipmentId) : GameId.None;
            if (!op.IsValid)
            {
                return Loc.T(OperatorFormat.None);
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
