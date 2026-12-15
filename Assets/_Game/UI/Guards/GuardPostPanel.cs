using GoldMineFrontier.Combat;
using GoldMineFrontier.Core;
using GoldMineFrontier.Raid;
using GoldMineFrontier.Workers;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GoldMineFrontier.UI
{
    /// <summary>
    /// Guard post window (STEP 100 — developer decision: hire and fire guards in the guard post window). Opens while the guard post
    /// is selected and shows "Guards 1 / 4", the zone ("15 m around the post"), the wage, the "Hire guard $500" button (locked with the reason when it cannot) and
    /// one row per guard (name, health · state or Unpaid, Fire). Fire asks once more ("Fire …?" Fire / Keep). The zone
    /// circle is drawn on the ground while the window is open. The buttons only call <see cref="GuardHiring"/>.
    /// (경비 초소 창: 인원·구역·고용 버튼·경비원 줄·해고 확인, 열려 있는 동안 경비 구역 표시)
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class GuardPostPanel : MonoBehaviour
    {
        [Tooltip("Selection to follow. Empty = the SelectionController in the scene.")]
        [SerializeField] private SelectionController _selection;

        [Tooltip("The guard post building in the scene (its selectable).")]
        [SerializeField] private SelectableObject _post;

        [Tooltip("Puts guards in front of the post and draws the zone.")]
        [SerializeField] private GuardSpawner _spawner;

        [SerializeField] private GameObject _panel;
        [SerializeField] private TMP_Text _titleText;
        [SerializeField] private TMP_Text _countText;
        [SerializeField] private TMP_Text _zoneText;
        [SerializeField] private TMP_Text _wageText;
        [SerializeField] private Button _hireButton;
        [SerializeField] private TMP_Text _hireText;
        [SerializeField] private GuardRowView[] _rows = new GuardRowView[0];
        [SerializeField] private Button _closeButton;

        [Header("Development builds only (STEP 101)")]
        [Tooltip("Puts a practice thief at the zone edge, to see the guards chase and fight on a device.")]
        [SerializeField] private Button _devThiefButton;
        [SerializeField] private PracticeThiefSpawner _thiefSpawner;

        [Header("Asking before firing")]
        [SerializeField] private GameObject _confirmRow;
        [SerializeField] private TMP_Text _confirmText;
        [SerializeField] private Button _confirmButton;
        [SerializeField] private Button _keepButton;

        private GameId _asking;

        public bool IsOpen => _panel != null && _panel.activeSelf;
        public SelectableObject Post => _post;
        public TMP_Text CountText => _countText;
        public TMP_Text ZoneText => _zoneText;
        public TMP_Text WageText => _wageText;
        public Button HireButton => _hireButton;
        public TMP_Text HireText => _hireText;
        public GuardRowView[] Rows => _rows;
        public TMP_Text ConfirmText => _confirmText;
        public Button DevThiefButton => _devThiefButton;
        public PracticeThiefSpawner ThiefSpawner => _thiefSpawner;

        /// <summary>The guard "Fire …?" is asked about, or None.</summary>
        public GameId AskingAbout => IsOpen ? _asking : GameId.None;

        public GuardResult LastResult { get; private set; } = GuardResult.Success;

        private void Awake()
        {
            _hireButton?.onClick.AddListener(OnHireClicked);
            _closeButton?.onClick.AddListener(OnCloseClicked);
            _confirmButton?.onClick.AddListener(OnConfirmClicked);
            _keepButton?.onClick.AddListener(OnKeepClicked);
            if (_devThiefButton != null)
            {
                _devThiefButton.gameObject.SetActive(Debug.isDebugBuild); // release builds never show it
                _devThiefButton.onClick.AddListener(OnDevThiefButton);
            }
            for (int i = 0; i < _rows.Length; i++)
            {
                int index = i;
                if (_rows[i] != null && _rows[i].FireButton != null)
                {
                    _rows[i].FireButton.onClick.AddListener(() => OnFireClicked(index));
                }
            }
            SetOpen(false);
        }

        private void OnDestroy()
        {
            _hireButton?.onClick.RemoveListener(OnHireClicked);
            _closeButton?.onClick.RemoveListener(OnCloseClicked);
            _confirmButton?.onClick.RemoveListener(OnConfirmClicked);
            _keepButton?.onClick.RemoveListener(OnKeepClicked);
            _devThiefButton?.onClick.RemoveListener(OnDevThiefButton);
            foreach (GuardRowView row in _rows)
            {
                row?.FireButton?.onClick.RemoveAllListeners();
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
            GuardSystem guards = GuardSystem.Current;
            bool open = selected != null && _post != null && selected == _post && guards != null && guards.Hiring != null;
            if (open != IsOpen)
            {
                _asking = GameId.None;
                SetOpen(open);
            }
            if (!open)
            {
                return;
            }
            GuardHiring hiring = guards.Hiring;
            GuardRules rules = guards.Rules;
            SetText(_titleText, GuardFormat.Title);
            SetText(_countText, GuardFormat.CountText(hiring.Count, rules.MaxGuards));
            SetText(_zoneText, GuardFormat.ZoneText(rules.ZoneRadius));
            SetText(_wageText, GuardFormat.WageText(rules.DailyWage));
            GuardResult check = hiring.CheckHire();
            SetText(_hireText, GuardFormat.HireText(check, rules));
            if (_hireButton != null)
            {
                _hireButton.interactable = check == GuardResult.Success;
            }
            CombatRoster combat = CombatSystem.Current != null ? CombatSystem.Current.Roster : null;
            for (int i = 0; i < _rows.Length; i++)
            {
                if (_rows[i] == null)
                {
                    continue;
                }
                if (i >= hiring.Count)
                {
                    _rows[i].Hide();
                    continue;
                }
                GuardRecord guard = hiring.Guards[i];
                CombatUnit unit = null;
                combat?.TryGet(guard.Id, out unit);
                bool unpaid = guards.Payroll != null && guards.Payroll.IsUnpaid(guard.Id);
                GuardMode mode = guards.Tactics != null ? guards.Tactics.ModeOf(guard.Id) : GuardMode.Patrolling;
                string info = unit != null
                    ? GuardFormat.RowInfo(unit.Health, unit.MaxHealth, mode, unpaid)
                    : GuardFormat.RowInfo(0, 0, mode, unpaid);
                _rows[i].Show(guard.Name, info, !_asking.IsValid);
            }
            if (_asking.IsValid && !hiring.TryGet(_asking, out _))
            {
                _asking = GameId.None;
            }
            bool asking = _asking.IsValid;
            if (asking && hiring.TryGet(_asking, out GuardRecord asked))
            {
                SetText(_confirmText, GuardFormat.ConfirmFireText(asked.Name));
            }
            SetActive(_confirmRow, asking);
            SetActive(_confirmText != null ? _confirmText.gameObject : null, asking);
            if (_devThiefButton != null && _devThiefButton.gameObject.activeSelf)
            {
                _devThiefButton.interactable = _thiefSpawner != null && _thiefSpawner.CanSpawn;
            }
        }

        private void OnDevThiefButton() => OnDevThiefClicked();

        /// <summary>Development builds only: a practice thief at the edge of the guard zone (public for tests).</summary>
        public bool OnDevThiefClicked()
        {
            bool made = false;
            if (Debug.isDebugBuild && _thiefSpawner != null && _spawner != null && IsOpen)
            {
                made = _thiefSpawner.TrySpawn(_spawner.ZoneCenter, _spawner.ZoneRadius, _spawner.PlacePosition(0), out _);
            }
            Refresh();
            return made;
        }

        /// <summary>Hires one guard (the Hire button; public for tests).</summary>
        public void OnHireClicked()
        {
            GuardHiring hiring = GuardSystem.Current != null ? GuardSystem.Current.Hiring : null;
            if (hiring != null && IsOpen)
            {
                LastResult = hiring.TryHire(out _);
            }
            Refresh();
        }

        /// <summary>A row's Fire: asks once more (public for tests).</summary>
        public void OnFireClicked(int row)
        {
            GuardHiring hiring = GuardSystem.Current != null ? GuardSystem.Current.Hiring : null;
            if (hiring != null && IsOpen && row >= 0 && row < hiring.Count)
            {
                _asking = hiring.Guards[row].Id;
            }
            Refresh();
        }

        /// <summary>The second Fire: fires the guard asked about (public for tests).</summary>
        public void OnConfirmClicked()
        {
            GuardHiring hiring = GuardSystem.Current != null ? GuardSystem.Current.Hiring : null;
            if (hiring != null && _asking.IsValid)
            {
                LastResult = hiring.TryFire(_asking);
            }
            _asking = GameId.None;
            Refresh();
        }

        /// <summary>Keep: does not fire (public for tests).</summary>
        public void OnKeepClicked()
        {
            _asking = GameId.None;
            Refresh();
        }

        private void OnCloseClicked()
        {
            _asking = GameId.None;
            _selection?.SetSelection(null);
            Refresh();
        }

        private void SetOpen(bool open)
        {
            if (_panel != null && _panel.activeSelf != open)
            {
                _panel.SetActive(open);
            }
            if (_spawner != null)
            {
                _spawner.ShowZone(open);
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
    }
}
