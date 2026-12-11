using System;
using GoldMineFrontier.Core;
using GoldMineFrontier.Mining;
using GoldMineFrontier.Workers;
using UnityEngine;
using UnityEngine.UI;

namespace GoldMineFrontier.UI
{
    /// <summary>
    /// The miners part of a vein's info window (STEP 064): one line per work spot (miner name, status, X to cancel its job, or
    /// "Free spot") and the "Assign" button that opens the <see cref="MinerPickerPanel"/>. Follows the vein the window shows;
    /// closes the picker when the window closes or shows another vein. Jobs change only through <see cref="MinerJobs"/>.
    /// (광맥 창의 광부 부분: 작업 위치별 광부·상태·해제 X, Assign 버튼으로 광부 고르기)
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class VeinCrewView : MonoBehaviour
    {
        [SerializeField] private VeinInfoPanel _veinPanel;
        [SerializeField] private VeinCrewRowView[] _rows = new VeinCrewRowView[0];
        [SerializeField] private Button _assignButton;
        [SerializeField] private MinerPickerPanel _picker;

        private Action<GameId> _cancel;
        private GameId _shownVein;

        public VeinCrewRowView[] Rows => _rows;
        public Button AssignButton => _assignButton;
        public MinerPickerPanel Picker => _picker;

        private void Awake()
        {
            _cancel = id => Cancel(id);
            if (_assignButton != null)
            {
                _assignButton.onClick.AddListener(OnAssignClicked);
            }
        }

        private void OnDestroy()
        {
            if (_assignButton != null)
            {
                _assignButton.onClick.RemoveListener(OnAssignClicked);
            }
        }

        private void LateUpdate()
        {
            Refresh();
        }

        /// <summary>Redraws the spot lines (every frame; public for tests).</summary>
        public void Refresh()
        {
            GameId veinId = _veinPanel != null && _veinPanel.IsOpen ? _veinPanel.ShownVeinId : GameId.None;
            if (veinId != _shownVein)
            {
                _shownVein = veinId;
                if (_picker != null && _picker.IsOpen)
                {
                    _picker.Close();
                }
            }
            WorkerSystem workers = WorkerSystem.Current;
            OreVeinState vein = null;
            if (veinId.IsValid && MiningSystem.Current != null)
            {
                MiningSystem.Current.Veins.TryGet(veinId, out vein);
            }
            if (vein == null || workers == null || workers.Jobs == null)
            {
                return;
            }
            for (int spot = 0; spot < _rows.Length; spot++)
            {
                if (_rows[spot] == null)
                {
                    continue;
                }
                if (spot >= vein.MaxWorkers)
                {
                    _rows[spot].Hide();
                    continue;
                }
                GameId worker = workers.Jobs.WorkerAt(veinId, spot);
                if (worker.IsValid && workers.Roster.TryGet(worker, out WorkerState state))
                {
                    long rate = MiningSystem.Current.Production != null ? MiningSystem.Current.Production.MinerKilogramsPerHour(vein, worker) : 0;
                    _rows[spot].ShowMiner(worker, state.Name, workers.Activities.Get(worker), rate, _cancel);
                }
                else
                {
                    _rows[spot].ShowFree();
                }
            }
            if (_assignButton != null)
            {
                _assignButton.interactable = vein.HasFreeWorkerSlot;
            }
        }

        /// <summary>Takes a miner off this vein (the X of its line; public for tests).</summary>
        public bool Cancel(GameId workerId)
        {
            WorkerSystem workers = WorkerSystem.Current;
            bool cancelled = workers != null && workers.Jobs != null && workers.Jobs.TryCancel(workerId);
            Refresh();
            return cancelled;
        }

        private void OnAssignClicked()
        {
            if (_picker == null || !_shownVein.IsValid)
            {
                return;
            }
            if (_picker.IsOpen && _picker.VeinId == _shownVein && !_picker.IsOperatorMode)
            {
                _picker.Close(); // second tap closes
            }
            else
            {
                _picker.Open(_shownVein);
            }
        }
    }
}
