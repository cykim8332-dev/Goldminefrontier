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
    /// STEP 122: sort buttons above the list (Mining · Wage · Fatigue, the chosen one is yellow; tapping it again goes back to the
    /// order they were hired). The order is taken when a sort is chosen or the crew changes, so lines do not jump while open.
    /// (광부 목록 화면: Crew 버튼으로 열기, 왼쪽 목록·오른쪽 상세, 해고는 확인 창의 Fire만 TryDismiss 호출, 정렬 버튼)
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CrewPanel : MonoBehaviour
    {
        [SerializeField] private Button _openButton;
        [SerializeField] private GameObject _panel;
        [SerializeField] private Button _closeButton;

        [Tooltip("Hidden while the screen is open (the bottom-left buttons would show through its bottom edge).")]
        [SerializeField] private GameObject[] _hideWhileOpen = new GameObject[0];
        private readonly System.Collections.Generic.List<GameObject> _hiddenByMe = new System.Collections.Generic.List<GameObject>();

        [Header("Header")]
        [SerializeField] private TMP_Text _workerCountText;
        [SerializeField] private TMP_Text _payrollText;
        [SerializeField] private TMP_Text _nextPayText;
        [SerializeField] private TMP_Text _messageText;

        [Header("List and details")]
        [SerializeField] private CrewRowView[] _rows = new CrewRowView[0];
        [SerializeField] private GameObject _emptyList;
        [SerializeField] private WorkerDetailView _detail;

        [Header("Sort buttons (STEP 122)")]
        [SerializeField] private Button _sortMining;
        [SerializeField] private Button _sortWage;
        [SerializeField] private Button _sortFatigue;

        [Header("Confirm window")]
        [SerializeField] private GameObject _confirm;
        [SerializeField] private TMP_Text _confirmText;
        [SerializeField] private Button _confirmYes;
        [SerializeField] private Button _confirmNo;

        private readonly List<GameId> _shownIds = new List<GameId>();
        private readonly List<GameId> _rosterSeen = new List<GameId>();
        private CrewSortKey _sort = CrewSortKey.Hired;
        private bool _resort;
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

        /// <summary>How the list is ordered now (STEP 122).</summary>
        public CrewSortKey Sort => _sort;
        public Button SortMiningButton => _sortMining;
        public Button SortWageButton => _sortWage;
        public Button SortFatigueButton => _sortFatigue;

        /// <summary>The workers in the order the list shows them.</summary>
        public IReadOnlyList<GameId> ShownOrder => _shownIds;

        /// <summary>Orders the list by a key; choosing the key already chosen goes back to the hiring order.</summary>
        public void SetSort(CrewSortKey key)
        {
            _sort = key == _sort ? CrewSortKey.Hired : key;
            _resort = true;
            PaintSortButtons();
            if (IsOpen)
            {
                Refresh();
            }
        }

        private void Awake()
        {
            AddListener(_openButton, Open);
            AddListener(_closeButton, Close);
            AddListener(_detail != null ? _detail.FireButton : null, OnFireClicked);
            AddListener(_confirmYes, OnConfirmYes);
            AddListener(_confirmNo, CloseConfirm);
            AddListener(_sortMining, OnSortMining);
            AddListener(_sortWage, OnSortWage);
            AddListener(_sortFatigue, OnSortFatigue);
            PaintSortButtons();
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
            RemoveListener(_sortMining, OnSortMining);
            RemoveListener(_sortWage, OnSortWage);
            RemoveListener(_sortFatigue, OnSortFatigue);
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
            IReadOnlyList<GameId> hired = roster.WorkerIds;

            bool listChanged = _redraw || _resort || hired.Count != _rosterSeen.Count;
            for (int i = 0; !listChanged && i < hired.Count; i++)
            {
                listChanged = hired[i] != _rosterSeen[i];
            }
            _redraw = false;
            _resort = false;
            GameId nextDown = NextRemaining(roster, _shownIds, _shownIds.IndexOf(_selected));
            if (listChanged)
            {
                _rosterSeen.Clear();
                _rosterSeen.AddRange(hired);
                CrewSort.Order(roster, workers.Rules, _sort, _shownIds);
            }
            List<GameId> ids = _shownIds;

            if (!roster.Contains(_selected))
            {
                // Keep the place in the list: after firing, the next worker down (or the one above at the end) is selected.
                _selected = nextDown.IsValid ? nextDown : ids.Count == 0 ? GameId.None : ids[0];
            }
            if (IsConfirmOpen && !roster.Contains(_pending))
            {
                CloseConfirm();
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
                    _rows[i].SetFatigue(worker.Fatigue, FatigueRulesOf(workers));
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
                        workers.Activities != null ? workers.Activities.Get(selected.Id) : MinerActivity.Idle,
                        workers.Growth != null ? workers.Growth.Rules : default, FatigueRulesOf(workers));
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

        // The first worker still hired below the given line of the old list, else the nearest above it; None if nobody is left.
        private static GameId NextRemaining(WorkerRoster roster, List<GameId> shown, int index)
        {
            if (index < 0)
            {
                return GameId.None;
            }
            for (int i = index + 1; i < shown.Count; i++)
            {
                if (roster.Contains(shown[i]))
                {
                    return shown[i];
                }
            }
            for (int i = index - 1; i >= 0; i--)
            {
                if (roster.Contains(shown[i]))
                {
                    return shown[i];
                }
            }
            return GameId.None;
        }

        private static FatigueRules FatigueRulesOf(WorkerSystem workers) => workers.Fatigue != null ? workers.Fatigue.Rules : default;

        private void OnSortMining() => SetSort(CrewSortKey.Mining);
        private void OnSortWage() => SetSort(CrewSortKey.Wage);
        private void OnSortFatigue() => SetSort(CrewSortKey.Fatigue);

        // The chosen sort is a yellow (Primary) button, the others grey.
        private void PaintSortButtons()
        {
            PaintSort(_sortMining, CrewSortKey.Mining);
            PaintSort(_sortWage, CrewSortKey.Wage);
            PaintSort(_sortFatigue, CrewSortKey.Fatigue);
        }

        private void PaintSort(Button button, CrewSortKey key)
        {
            var themed = button != null ? button.GetComponent<ThemedButton>() : null;
            if (themed != null)
            {
                themed.SetRole(_sort == key ? ButtonRole.Primary : ButtonRole.Secondary);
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
            // STEP 122: only what this window hid comes back (developer buttons stay off in a release build)
            if (open)
            {
                foreach (GameObject target in _hideWhileOpen)
                {
                    if (target != null && target.activeSelf)
                    {
                        target.SetActive(false);
                        _hiddenByMe.Add(target);
                    }
                }
            }
            else
            {
                foreach (GameObject target in _hiddenByMe)
                {
                    if (target != null && !target.activeSelf)
                    {
                        target.SetActive(true);
                    }
                }
                _hiddenByMe.Clear();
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
