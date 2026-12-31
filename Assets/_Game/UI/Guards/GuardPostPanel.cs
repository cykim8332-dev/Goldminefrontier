using System.Collections.Generic;
using GoldMineFrontier.Combat;
using GoldMineFrontier.Core;
using GoldMineFrontier.Data;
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
    /// STEP 103: an Orders row of five buttons for all guards together — Auto, Move (the window closes and the next tap on the ground
    /// is the spot, <see cref="GuardMovePicker"/>), Defend vault (the gold vault's thief entrance), Focus (the thief nearest the gold
    /// vault) and Retreat; the command in force is lit. They only call <see cref="GuardTactics.SetCommand"/>.
    /// (경비 초소 창: 인원·구역·고용 버튼·경비원 줄·해고 확인, 열려 있는 동안 경비 구역 표시, STEP 103 전략 명령 버튼)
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
        [Tooltip("Sends one thief in from the map edge (STEP 102), to see thieves and guards on a device.")]
        [SerializeField] private Button _devThiefButton;
        [SerializeField] private ThiefSpawner _thiefSpawner;
        [Tooltip("Starts a raid now: warning at once, thieves an hour later (STEP 106).")]
        [SerializeField] private Button _devRaidButton;
        [SerializeField] private RaidDirector _raidDirector;

        [Header("Orders for all guards (STEP 103)")]
        [Tooltip("Auto, Move, Defend vault, Focus, Retreat - in this order.")]
        [SerializeField] private Button[] _commandButtons = new Button[0];
        [Tooltip("Why the last order could not be given (no thief, no vault).")]
        [SerializeField] private TMP_Text _commandHint;
        [SerializeField] private GuardMovePicker _movePicker;

        [Header("Asking before firing")]
        [SerializeField] private GameObject _confirmRow;
        [SerializeField] private TMP_Text _confirmText;
        [SerializeField] private Button _confirmButton;
        [SerializeField] private Button _keepButton;

        /// <summary>The lit button of the command in force.</summary>
        public static readonly Color ActiveCommandColor = new Color(0.95f, 0.72f, 0.18f, 1f);

        private GameId _asking;
        private Color[] _commandColors = new Color[0];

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
        public ThiefSpawner ThiefSpawner => _thiefSpawner;
        public Button DevRaidButton => _devRaidButton;
        public RaidDirector RaidDirector => _raidDirector;
        public Button[] CommandButtons => _commandButtons;
        public TMP_Text CommandHint => _commandHint;
        public GuardMovePicker MovePicker => _movePicker;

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
            if (_devRaidButton != null)
            {
                _devRaidButton.gameObject.SetActive(Debug.isDebugBuild); // release builds never show it
                _devRaidButton.onClick.AddListener(OnDevRaidButton);
            }
            for (int i = 0; i < _rows.Length; i++)
            {
                int index = i;
                if (_rows[i] != null && _rows[i].FireButton != null)
                {
                    _rows[i].FireButton.onClick.AddListener(() => OnFireClicked(index));
                }
            }
            _commandColors = new Color[_commandButtons.Length];
            for (int i = 0; i < _commandButtons.Length; i++)
            {
                if (_commandButtons[i] == null)
                {
                    continue;
                }
                var kind = (GuardCommandKind)i;
                _commandColors[i] = _commandButtons[i].image != null ? _commandButtons[i].image.color : Color.white;
                _commandButtons[i].onClick.AddListener(() => OnCommandClicked(kind));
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
            _devRaidButton?.onClick.RemoveListener(OnDevRaidButton);
            foreach (GuardRowView row in _rows)
            {
                row?.FireButton?.onClick.RemoveAllListeners();
            }
            foreach (Button button in _commandButtons)
            {
                button?.onClick.RemoveAllListeners();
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
                SetText(_commandHint, "");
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
                GuardCommandKind command = guards.Tactics != null ? guards.Tactics.Command.Kind : GuardCommandKind.Auto;
                string info = unit != null
                    ? GuardFormat.RowInfo(unit.Health, unit.MaxHealth, mode, unpaid, command)
                    : GuardFormat.RowInfo(0, 0, mode, unpaid, command);
                _rows[i].Show(guard.Name, info, !_asking.IsValid);
                _rows[i].SetHealth(unit != null ? unit.Health : 0, unit != null ? unit.MaxHealth : 0);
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
            if (_devRaidButton != null && _devRaidButton.gameObject.activeSelf)
            {
                _devRaidButton.interactable = _raidDirector != null
                    && (_raidDirector.State == RaidState.Idle || _raidDirector.State == RaidState.Planned);
            }
            RefreshCommands(guards, hiring.Count > 0 && !asking);
        }

        private void RefreshCommands(GuardSystem guards, bool usable)
        {
            GuardCommandKind active = guards.Tactics != null ? guards.Tactics.Command.Kind : GuardCommandKind.Auto;
            for (int i = 0; i < _commandButtons.Length; i++)
            {
                Button button = _commandButtons[i];
                if (button == null)
                {
                    continue;
                }
                button.interactable = usable;
                ThemedButton themed = button.GetComponent<ThemedButton>();
                if (themed != null && themed.Theme != null)
                {
                    // STEP 123-B: the chosen order is the theme's yellow, the others grey
                    themed.SetRole((GuardCommandKind)i == active ? ButtonRole.Primary : ButtonRole.Secondary);
                }
                else if (button.image != null && i < _commandColors.Length)
                {
                    Color color = (GuardCommandKind)i == active ? ActiveCommandColor : _commandColors[i];
                    if (button.image.color != color)
                    {
                        button.image.color = color;
                    }
                }
            }
        }

        /// <summary>
        /// An Orders button (STEP 103; public for tests): gives every guard the command. Move starts the ground tap (the window
        /// closes); Defend vault uses the gold vault's thief entrance; Focus picks the standing thief nearest the gold vault. False
        /// (with the reason under the buttons) when it cannot be given.
        /// </summary>
        public bool OnCommandClicked(GuardCommandKind kind)
        {
            GuardSystem guards = GuardSystem.Current;
            if (!IsOpen || guards == null || guards.Tactics == null || guards.Hiring == null || guards.Hiring.Count == 0)
            {
                return false;
            }
            bool given;
            string hint = "";
            switch (kind)
            {
                case GuardCommandKind.MoveTo:
                    given = _movePicker != null && _movePicker.Begin();
                    break;
                case GuardCommandKind.DefendVault:
                    given = TryVaultPoint(out Vector3 vault) && guards.Tactics.SetCommand(GuardCommand.DefendVault(vault));
                    hint = given ? "" : GuardFormat.NoVaultText;
                    break;
                case GuardCommandKind.Focus:
                    given = TryFocusTarget(out GameId thief) && guards.Tactics.SetCommand(GuardCommand.Focus(thief));
                    hint = given ? "" : GuardFormat.NoThiefText;
                    break;
                case GuardCommandKind.Retreat:
                    given = guards.Tactics.SetCommand(GuardCommand.Retreat);
                    break;
                default:
                    given = guards.Tactics.SetCommand(GuardCommand.Auto);
                    break;
            }
            if (given)
            {
                GameLog.Info("Guards", "Guard orders: " + guards.Tactics.Command + ".", this);
            }
            SetText(_commandHint, hint);
            Refresh();
            return given;
        }

        // The first gold vault's thief entrance.
        private static bool TryVaultPoint(out Vector3 point)
        {
            IReadOnlyList<RaidTarget> targets = RaidTarget.All;
            for (int i = 0; i < targets.Count; i++)
            {
                if (targets[i] != null)
                {
                    point = targets[i].Entrance;
                    return true;
                }
            }
            point = default;
            return false;
        }

        // The standing thief nearest the gold vault (nearest the post when there is no vault).
        private bool TryFocusTarget(out GameId thief)
        {
            thief = GameId.None;
            CombatSystem combat = CombatSystem.Current;
            if (combat == null || combat.Roster == null || combat.Positions == null)
            {
                return false;
            }
            Vector3 from = TryVaultPoint(out Vector3 vault) ? vault : _spawner != null ? _spawner.ZoneCenter : Vector3.zero;
            float best = float.MaxValue;
            foreach (CombatUnit unit in combat.Roster.All)
            {
                if (unit.Faction != CombatFaction.Enemy || unit.IsDown || !combat.Positions.TryGet(unit.Id, out Vector3 position))
                {
                    continue;
                }
                float d = CombatPositions.FlatDistance(position, from);
                if (d < best)
                {
                    best = d;
                    thief = unit.Id;
                }
            }
            return thief.IsValid;
        }

        private void OnDevThiefButton() => OnDevThiefClicked();

        private void OnDevRaidButton() => OnDevRaidClicked();

        /// <summary>Development builds only: a raid starts now — warning at once, thieves an hour later (public for tests).</summary>
        public bool OnDevRaidClicked()
        {
            bool started = Debug.isDebugBuild && _raidDirector != null && IsOpen && _raidDirector.StartNow();
            Refresh();
            return started;
        }

        /// <summary>Development builds only: one thief comes in from the map edge and goes for the gold vault (public for tests).</summary>
        public bool OnDevThiefClicked()
        {
            bool made = false;
            if (Debug.isDebugBuild && _thiefSpawner != null && IsOpen)
            {
                made = _thiefSpawner.TrySpawn(out _);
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
            value = Loc.T(value); // STEP 126-B: fixed English words in this window; translated sentences and numbers pass through
            if (text != null && text.text != value)
            {
                text.text = value;
            }
        }
    }
}
