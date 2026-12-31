using GoldMineFrontier.Core;
using GoldMineFrontier.Mining;
using GoldMineFrontier.Vehicles;
using GoldMineFrontier.Workers;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GoldMineFrontier.UI
{
    /// <summary>
    /// The miner picker opened by "Assign" in a vein's info window (STEP 064, developer decision: choose the vein, then the miner).
    /// Lists every hired miner; the ones that can take the job are bright, the others dimmed with the reason (On another vein,
    /// Unpaid, Busy). Tapping one assigns it through <see cref="MinerJobs"/> once and closes the picker; a refusal shows why.
    /// Closes with X, or when the vein window closes or shows another vein.
    /// STEP 072: also opens in operator mode ("Pick" on the Operator line) — lists the miners with their technique and how well
    /// they would drive the machine ("TEC 45 · 104%"); tapping one makes it the operator through <see cref="EquipmentOperators"/>.
    /// (광부 고르기 창: 고용 광부 목록, 고를 수 있는 광부만 밝게, 탭하면 배정 후 닫힘)
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MinerPickerPanel : MonoBehaviour
    {
        [SerializeField] private GameObject _root;
        [SerializeField] private TMP_Text _titleText;
        [SerializeField] private Button _closeButton;
        [SerializeField] private MinerPickRowView[] _rows = new MinerPickRowView[0];
        [SerializeField] private GameObject _emptyText;
        [SerializeField] private TMP_Text _resultText;

        private System.Action<GameId> _pick;

        public GameId VeinId { get; private set; }

        /// <summary>STEP 072: the machine whose operator is being picked, or None (picking a miner for the vein).</summary>
        public GameId EquipmentId { get; private set; }

        public bool IsOperatorMode => EquipmentId.IsValid;

        public bool IsOpen => _root != null && _root.activeSelf;

        public MinerPickRowView[] Rows => _rows;
        public TMP_Text TitleText => _titleText;
        public TMP_Text ResultText => _resultText;
        public Button CloseButton => _closeButton;

        private void Awake()
        {
            _pick = OnRowPicked;
            if (_closeButton != null)
            {
                _closeButton.onClick.AddListener(Close);
            }
            SetOpen(false);
        }

        private void OnDestroy()
        {
            if (_closeButton != null)
            {
                _closeButton.onClick.RemoveListener(Close);
            }
        }

        private void LateUpdate()
        {
            if (IsOpen)
            {
                Refresh();
            }
        }

        /// <summary>Opens the picker for a vein.</summary>
        public void Open(GameId veinId)
        {
            VeinId = veinId;
            EquipmentId = GameId.None;
            SetText(_resultText, "");
            SetOpen(true);
            Refresh();
        }

        public void Close()
        {
            VeinId = GameId.None;
            EquipmentId = GameId.None;
            SetOpen(false);
        }

        /// <summary>STEP 072: opens the picker to choose the operator of the excavator on a vein.</summary>
        public void OpenOperator(GameId veinId, GameId equipmentId)
        {
            VeinId = veinId;
            EquipmentId = equipmentId;
            SetText(_resultText, "");
            SetOpen(true);
            Refresh();
        }

        /// <summary>Redraws the list (every frame while open; public for tests).</summary>
        public void Refresh()
        {
            WorkerSystem workers = WorkerSystem.Current;
            OreVeins veins = MiningSystem.Current != null ? MiningSystem.Current.Veins : null;
            if (IsOperatorMode && workers != null && workers.Jobs != null && veins != null)
            {
                RefreshOperators(workers, veins); // STEP 074: also for a truck (no vein)
                return;
            }
            if (workers == null || workers.Jobs == null || veins == null || !veins.TryGet(VeinId, out OreVeinState vein))
            {
                Close();
                return;
            }
            SetText(_titleText, JobFormat.PickerTitle(vein.DisplayName));
            var ids = workers.Roster.WorkerIds;
            for (int i = 0; i < _rows.Length; i++)
            {
                if (_rows[i] == null)
                {
                    continue;
                }
                if (i < ids.Count && workers.Roster.TryGet(ids[i], out WorkerState worker))
                {
                    AssignResult check = workers.Jobs.Check(worker.Id, VeinId);
                    GameId current = workers.Jobs.VeinOf(worker.Id);
                    string currentName = current.IsValid && veins.TryGet(current, out OreVeinState other) ? other.DisplayName : null;
                    int mining = WorkerAbility.MiningEfficiency(workers.Rules, worker.Stats);
                    _rows[i].Show(worker, mining, workers.Activities.Get(worker.Id), check, currentName, _pick ?? (_pick = OnRowPicked));
                    _rows[i].SetBars(workers.Rules.HighestPermille > 0 ? mining / (float)workers.Rules.HighestPermille : 0f, worker.Fatigue, FatigueRulesOf(workers));
                }
                else
                {
                    _rows[i].Hide();
                }
            }
            if (_emptyText != null && _emptyText.activeSelf != (ids.Count == 0))
            {
                _emptyText.SetActive(ids.Count == 0);
            }
        }

        private void RefreshOperators(WorkerSystem workers, OreVeins veins)
        {
            VehicleSystem vehicles = VehicleSystem.Current;
            EquipmentState machine = null;
            EquipmentStats stats = default;
            OreVeinState vein = null;
            bool veinGone = VeinId.IsValid && (!veins.TryGet(VeinId, out vein) || vein.EquipmentId != EquipmentId); // opened from a vein: it must still have the machine
            if (workers.Operators == null || vehicles == null || veinGone || !vehicles.Fleet.TryGet(EquipmentId, out machine)
                || !vehicles.Models.TryGetStats(machine.DefinitionId, out stats))
            {
                Close(); // the machine left the vein (recalled) or is gone
                return;
            }
            SetText(_titleText, OperatorFormat.PickerTitle(machine.Model.DisplayName));
            var ids = workers.Roster.WorkerIds;
            for (int i = 0; i < _rows.Length; i++)
            {
                if (_rows[i] == null)
                {
                    continue;
                }
                if (i < ids.Count && workers.Roster.TryGet(ids[i], out WorkerState worker))
                {
                    OperatorResult check = workers.Operators.Check(EquipmentId, worker.Id);
                    GameId current = workers.Jobs.VeinOf(worker.Id);
                    string currentName = current.IsValid && veins.TryGet(current, out OreVeinState other) ? other.DisplayName : null;
                    MinerActivity activity = workers.Activities.Get(worker.Id);
                    int technique = worker.Stats.Technique;
                    _rows[i].Show(worker, OperatorFormat.EfficiencyText(technique, stats.OperatorPermille(technique)), activity,
                        check == OperatorResult.Success, OperatorFormat.PickNote(check, activity, currentName), _pick ?? (_pick = OnRowPicked));
                    _rows[i].SetBars(technique / (float)WorkerStats.Max, worker.Fatigue, FatigueRulesOf(workers));
                }
                else
                {
                    _rows[i].Hide();
                }
            }
            if (_emptyText != null && _emptyText.activeSelf != (ids.Count == 0))
            {
                _emptyText.SetActive(ids.Count == 0);
            }
        }

        private static FatigueRules FatigueRulesOf(WorkerSystem workers) => workers.Fatigue != null ? workers.Fatigue.Rules : default;

        private void OnRowPicked(GameId workerId)
        {
            if (IsOperatorMode)
            {
                PickOperator(workerId);
            }
            else
            {
                Pick(workerId);
            }
        }

        /// <summary>STEP 072: makes the miner the operator of the shown machine (row tap in operator mode; public for tests).</summary>
        public OperatorResult PickOperator(GameId workerId)
        {
            WorkerSystem workers = WorkerSystem.Current;
            VehicleSystem vehicles = VehicleSystem.Current;
            if (workers == null || workers.Operators == null || vehicles == null || !vehicles.Fleet.TryGet(EquipmentId, out EquipmentState machine))
            {
                return OperatorResult.UnknownEquipment;
            }
            string name = workers.Roster.TryGet(workerId, out WorkerState worker) ? worker.Name : workerId.ToString();
            OperatorResult result = workers.Operators.TryAssign(EquipmentId, workerId);
            if (result == OperatorResult.Success)
            {
                Close();
            }
            else
            {
                SetText(_resultText, OperatorFormat.ResultText(result, name, machine.Model.DisplayName));
                Refresh();
            }
            return result;
        }

        /// <summary>Assigns a miner to the shown vein (row tap; public for tests).</summary>
        public AssignResult Pick(GameId workerId)
        {
            WorkerSystem workers = WorkerSystem.Current;
            if (workers == null || workers.Jobs == null || MiningSystem.Current == null)
            {
                return AssignResult.UnknownWorker;
            }
            string name = workers.Roster.TryGet(workerId, out WorkerState worker) ? worker.Name : workerId.ToString();
            string veinName = MiningSystem.Current.Veins.TryGet(VeinId, out OreVeinState vein) ? vein.DisplayName : "the vein";
            AssignResult result = workers.Jobs.TryAssign(workerId, VeinId);
            if (result == AssignResult.Success)
            {
                Close();
            }
            else
            {
                SetText(_resultText, JobFormat.ResultText(result, name, veinName));
                Refresh();
            }
            return result;
        }

        private void SetOpen(bool open)
        {
            if (_root != null && _root.activeSelf != open)
            {
                _root.SetActive(open);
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
