using System.Collections.Generic;
using GoldMineFrontier.Core;
using GoldMineFrontier.Workers;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GoldMineFrontier.UI
{
    /// <summary>
    /// Crew screen (STEP 059, developer decisions: opened with the "Crew" button next to "Hire", firing is free, a confirm window
    /// asks before firing, a worker on a job can be fired and its job is released). Left: hired workers, one line each; right: the
    /// selected worker's details and the Fire button. Fire opens the confirm window; only its Fire button calls
    /// <see cref="WorkerDismissal.TryDismiss"/>. Header: hired / max workers and the daily payroll.
    /// (광부 목록 화면: Crew 버튼으로 열기, 왼쪽 목록·오른쪽 상세, 해고는 확인 창의 Fire만 TryDismiss 호출)
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CrewPanel : MonoBehaviour
    {
        [SerializeField] private Button _openButton;
        [SerializeField] private GameObject _panel;
        [SerializeField] private Button _closeButton;

        [Tooltip("Hidden while the screen is open (the bottom-left buttons would show through its bottom edge).")]
        [SerializeField] private GameObject[] _hideWhileOpen = new GameObject[0];

        [Header("Header")]
        [SerializeField] private TMP_Text _workerCountText;
        [SerializeField] private TMP_Text _payrollText;
        [SerializeField] private TMP_Text _nextPayText;
        [SerializeField] private TMP_Text _messageText;

        [Header("List and details")]
        [SerializeField] private CrewRowView[] _rows = new CrewRowView[0];
        [SerializeField] private GameObject _emptyList;
        [SerializeField] private WorkerDetailView _detail;

        [Header("Confirm window")]
        [SerializeField] private GameObject _confirm;
        [SerializeField] private TMP_Text _confirmText;
        [SerializeField] private Button _confirmYes;
        [SerializeField] private Button _confirmNo;

        private readonly List<GameId> _shownIds = new List<GameId>();
        private readonly List<UnityEngine.Events.UnityAction> _rowHandlers = new List<UnityEngine.Events.UnityAction>();
        private GameId _selected;
        private GameId _pending;
        private int _shownCount = -1;
        private long _shownPayroll = -1;
        private long _shownOwed = -1;
        private string _shownNextPay;
        private bool _redraw = true;

        public bool IsOpen => _panel != null && _panel.activeSelf;
        public bool IsConfirmOpen => _confirm != null && _confirm.activeSelf;
        public Button OpenButton => _openButton;
        public Button CloseButton => _closeButton;
        public TMP_Text WorkerCountText => _workerCountText;
        public TMP_Text PayrollText => _payrollText;
        public TMP_Text NextPayText => _nextPayText;
        public TMP_Text MessageText => _messageText;
        public TMP_Text ConfirmText => _confirmText;
        public Button ConfirmYes => _confirmYes;
        public Button ConfirmNo => _confirmNo;
        public GameObject EmptyList => _emptyList;
        public IReadOnlyList<CrewRowView> Rows => _rows;
        public WorkerDetailView Detail => _detail;

        /// <summary>The selected worker, or None.</summary>
        public GameId SelectedWorker => _selected;

        private void Awake()
        {
            AddListener(_openButton, Open);
            AddListener(_closeButton, Close);
            AddListener(_detail != null ? _detail.FireButton : null, OnFireClicked);
            AddListener(_confirmYes, OnConfirmYes);
            AddListener(_confirmNo, CloseConfirm);
            for (int i = 0; i < _rows.Length; i++)
            {
                int index = i;
                UnityEngine.Events.UnityAction handler = () => OnRowClicked(index);
                _rowHandlers.Add(handler);
                AddListener(_rows[i] != null ? _rows[i].Button : null, handler);
            }
            SetOpen(false);
        }

        private void OnDestroy()
        {
            RemoveListener(_openButton, Open);
            RemoveListener(_closeButton, Close);
            RemoveListener(_detail != null ? _detail.FireButton : null, OnFireClicked);
            RemoveListener(_confirmYes, OnConfirmYes);
            RemoveListener(_confirmNo, CloseConfirm);
            for (int i = 0; i < _rows.Length && i < _rowHandlers.Count; i++)
            {
                RemoveListener(_rows[i] != null ? _rows[i].Button : null, _rowHandlers[i]);
            }
        }

        private void LateUpdate()
        {
            if (IsOpen)
            {
                Refresh();
            }
        }

        public void Open()
        {
            SetText(_messageText, "");
            _shownIds.Clear();
            _shownCount = -1;
            _shownOwed = -1;
            _shownNextPay = null;
            _shownPayroll = -1;
            _redraw = true;
            CloseConfirm();
            SetOpen(true);
            Refresh();
        }

        public void Close()
        {
            CloseConfirm();
            SetOpen(false);
        }

        /// <summary>Selects a hired worker (ignored for anyone else).</summary>
        public void Select(GameId workerId)
        {
            WorkerSystem workers = WorkerSystem.Current;
            if (workers != null && workers.Roster != null && workers.Roster.Contains(workerId))
            {
                _selected = workerId;
                Refresh();
            }
        }

        /// <summary>Updates the screen from the game state (every frame while open; public for tests).</summary>
        public void Refresh()
        {
            WorkerSystem workers = WorkerSystem.Current;
            if (workers == null || workers.Roster == null || workers.Dismissal == null)
            {
                return;
            }
            WorkerRoster roster = workers.Roster;
            IReadOnlyList<GameId> ids = roster.WorkerIds;

            if (!roster.Contains(_selected))
            {
                // Keep the place in the list: after firing, the next worker down (or the last one) is selected.
                int index = _shownIds.IndexOf(_selected);
                _selected = ids.Count == 0 ? GameId.None : ids[Mathf.Clamp(index < 0 ? 0 : index, 0, ids.Count - 1)];
            }
            if (IsConfirmOpen && !roster.Contains(_pending))
            {
                CloseConfirm();
            }

            bool listChanged = _redraw || ids.Count != _shownIds.Count;
            _redraw = false;
            for (int i = 0; !listChanged && i < ids.Count; i++)
            {
                listChanged = ids[i] != _shownIds[i];
            }
            if (listChanged)
            {
                _shownIds.Clear();
                _shownIds.AddRange(ids);
            }
            for (int i = 0; i < _rows.Length; i++)
            {
                if (_rows[i] == null)
                {
                    continue;
                }
                if (i < ids.Count && roster.TryGet(ids[i], out WorkerState worker))
                {
                    bool unpaid = workers.Payroll != null && workers.Payroll.IsUnpaid(worker.Id);
                    if (listChanged || _rows[i].WorkerId != worker.Id || _rows[i].IsUnpaid != unpaid)
                    {
                        _rows[i].Show(worker, WorkerAbility.MiningEfficiency(workers.Rules, worker.Stats), worker.Id == _selected, unpaid);
                    }
                    else if (_rows[i].IsSelected != (worker.Id == _selected))
                    {
                        _rows[i].SetSelected(worker.Id == _selected);
                    }
                    _rows[i].SetActivity(workers.Activities != null ? workers.Activities.Get(worker.Id) : MinerActivity.Idle);
                }
                else
                {
                    _rows[i].Hide();
                }
            }
            if (_emptyList != null && _emptyList.activeSelf != (ids.Count == 0))
            {
                _emptyList.SetActive(ids.Count == 0);
            }

            if (_detail != null)
            {
                if (roster.TryGet(_selected, out WorkerState selected))
                {
                    _detail.Show(selected, WorkerAbility.MiningEfficiency(workers.Rules, selected.Stats), workers.Dismissal.DescribeJob(selected.Id),
                        workers.Payroll != null ? workers.Payroll.Owed(selected.Id) : 0,
                        workers.Activities != null ? workers.Activities.Get(selected.Id) : MinerActivity.Idle);
                }
                else if (!_detail.IsEmpty || listChanged)
                {
                    _detail.ShowEmpty();
                }
            }

            int max = workers.Hiring != null ? workers.Hiring.MaxWorkers : 0;
            if (roster.Count != _shownCount)
            {
                _shownCount = roster.Count;
                SetText(_workerCountText, HireFormat.WorkerCountText(roster.Count, max));
            }
            long payroll = roster.TotalDailySalary;
            long owed = workers.Payroll != null ? workers.Payroll.TotalOwed : 0;
            if (payroll != _shownPayroll || owed != _shownOwed)
            {
                _shownPayroll = payroll;
                _shownOwed = owed;
                SetText(_payrollText, CrewFormat.PayrollText(payroll, owed));
            }
            long minutes = GameTimeSystem.Current != null && GameTimeSystem.Current.Clock != null ? GameTimeSystem.Current.Clock.TotalMinutes : 0;
            string nextPay = CrewFormat.NextPayText(minutes);
            if (nextPay != _shownNextPay)
            {
                _shownNextPay = nextPay;
                SetText(_nextPayText, nextPay);
            }
        }

        private void OnRowClicked(int index)
        {
            if (index < _rows.Length && _rows[index] != null && _rows[index].WorkerId.IsValid)
            {
                Select(_rows[index].WorkerId);
            }
        }

        // Fire on the details only asks; the confirm window's Fire does it.
        private void OnFireClicked()
        {
            WorkerSystem workers = WorkerSystem.Current;
            if (workers == null || workers.Roster == null || !workers.Roster.TryGet(_selected, out WorkerState worker))
            {
                return;
            }
            _pending = worker.Id;
            SetText(_confirmText, CrewFormat.ConfirmText(worker.Name, workers.Dismissal.DescribeJob(worker.Id)));
            if (_confirm != null)
            {
                _confirm.SetActive(true);
            }
        }

        private void OnConfirmYes()
        {
            GameId target = _pending;
            CloseConfirm(); // a second tap finds nothing pending
            WorkerSystem workers = WorkerSystem.Current;
            if (!target.IsValid || workers == null || workers.Dismissal == null)
            {
                return;
            }
            string name = workers.Roster.TryGet(target, out WorkerState worker) ? worker.Name : target.ToString();
            DismissResult result = workers.Dismissal.TryDismiss(target);
            SetText(_messageText, CrewFormat.ResultText(result, name));
            Refresh();
        }

        private void CloseConfirm()
        {
            _pending = GameId.None;
            if (_confirm != null && _confirm.activeSelf)
            {
                _confirm.SetActive(false);
            }
        }

        private void SetOpen(bool open)
        {
            if (_panel != null && _panel.activeSelf != open)
            {
                _panel.SetActive(open);
            }
            if (_openButton != null && _openButton.gameObject.activeSelf == open)
            {
                _openButton.gameObject.SetActive(!open);
            }
            foreach (GameObject target in _hideWhileOpen)
            {
                if (target != null && target.activeSelf == open)
                {
                    target.SetActive(!open);
                }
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

        private static void SetText(TMP_Text text, string value)
        {
            if (text != null)
            {
                text.text = value;
            }
        }
    }
}
