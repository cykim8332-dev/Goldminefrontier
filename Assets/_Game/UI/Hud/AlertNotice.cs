using GoldMineFrontier.Core;
using GoldMineFrontier.Stats;
using GoldMineFrontier.Vehicles;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GoldMineFrontier.UI
{
    /// <summary>
    /// Production alerts (STEP 122-B, developer decision; KI-035): a one-line notice above the other notices for a few real seconds —
    /// a new bottleneck (panel colour, yellow words, red mark on the Stats button until the Stats window is opened or the bottleneck
    /// ends, see <see cref="BottleneckAlert"/>), or a machine that just ran out of fuel (red, "tap to refuel": tapping selects the
    /// machine so its window opens with the Refuel button). Only shows; nothing in the game changes.
    /// (생산 알림: 새 병목 — 노란 글자·Stats 버튼 느낌표, 연료가 떨어진 장비 — 빨간 알림, 누르면 그 장비 창이 열림)
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AlertNotice : MonoBehaviour
    {
        [SerializeField] private GameObject _root;
        [SerializeField] private TMP_Text _text;
        [Tooltip("The whole notice is a button (taps open the machine for a fuel alert).")]
        [SerializeField] private Button _button;
        [SerializeField] private ThemedImage _background;
        [SerializeField] private ThemedText _themedText;

        [Header("Stats button mark")]
        [SerializeField] private GameObject _statsMark;
        [SerializeField] private StatsPanel _statsPanel;

        [Tooltip("Selection used to open a machine's window. Empty = the SelectionController in the scene.")]
        [SerializeField] private SelectionController _selection;

        [Tooltip("Real seconds the notice stays on screen.")]
        [SerializeField, Min(0.5f)] private float _seconds = 6f;

        private EventBus _events;
        private float _hideAt = -1f;

        /// <summary>The bottleneck alert rules (public for tests).</summary>
        public BottleneckAlert Bottlenecks { get; } = new BottleneckAlert();

        /// <summary>The machine a fuel alert points at, or None.</summary>
        public GameId FuelTarget { get; private set; }

        public bool IsShowing => _root != null && _root.activeSelf;
        public TMP_Text Text => _text;
        public Button Button => _button;
        public GameObject StatsMark => _statsMark;

        private void Start()
        {
            Hide();
            if (_button != null)
            {
                _button.onClick.AddListener(OnTapped);
            }
            _events = GameBootstrap.Instance != null ? GameBootstrap.Instance.Events : null;
            _events?.Subscribe<GameMinutePassedEvent>(OnMinutePassed);
            _events?.Subscribe<EquipmentChangedEvent>(OnEquipmentChanged);
        }

        private void OnDestroy()
        {
            if (_button != null)
            {
                _button.onClick.RemoveListener(OnTapped);
            }
            _events?.Unsubscribe<GameMinutePassedEvent>(OnMinutePassed);
            _events?.Unsubscribe<EquipmentChangedEvent>(OnEquipmentChanged);
            _events = null;
        }

        private void Update()
        {
            if (_hideAt >= 0f && Time.unscaledTime >= _hideAt)
            {
                Hide();
            }
            if (_statsPanel != null && _statsPanel.IsOpen)
            {
                Bottlenecks.MarkSeen();
            }
            if (_statsMark != null && _statsMark.activeSelf != Bottlenecks.HasMark)
            {
                _statsMark.SetActive(Bottlenecks.HasMark);
            }
        }

        /// <summary>Checks this minute's bottleneck (public for tests; normally the game clock calls it).</summary>
        public void CheckBottleneck(long minute)
        {
            StatsSystem stats = StatsSystem.Current;
            if (stats == null)
            {
                return;
            }
            Bottleneck current = stats.Bottlenecks.Current(out int _);
            if (Bottlenecks.Update(current, minute))
            {
                Show(StatsFormat.AlertText(current), UiColorRole.Panel, UiColorRole.Gold, GameId.None);
            }
        }

        /// <summary>Tells that a machine ran out of fuel (public for tests).</summary>
        public void ShowOutOfFuel(GameId equipmentId)
        {
            EquipmentFleet fleet = VehicleSystem.Current != null ? VehicleSystem.Current.Fleet : null;
            string name = fleet != null && fleet.TryGet(equipmentId, out EquipmentState machine) && machine.Model != null
                ? machine.Model.DisplayName : "A machine";
            Show(AlertFormat.OutOfFuel(name), UiColorRole.Danger, UiColorRole.Text, equipmentId);
        }

        public void Hide()
        {
            _hideAt = -1f;
            FuelTarget = GameId.None;
            if (_root != null && _root.activeSelf)
            {
                _root.SetActive(false);
            }
        }

        /// <summary>A tap on the notice: a fuel alert selects its machine (its window opens), then the notice goes.</summary>
        public void OnTapped()
        {
            if (FuelTarget.IsValid)
            {
                if (_selection == null)
                {
                    _selection = FindAnyObjectByType<SelectionController>();
                }
                SelectableObject target = FindSelectable(FuelTarget);
                if (_selection != null && target != null)
                {
                    _selection.SetSelection(target);
                }
            }
            Hide();
        }

        private void Show(string message, UiColorRole background, UiColorRole words, GameId fuelTarget)
        {
            if (string.IsNullOrEmpty(message))
            {
                return;
            }
            FuelTarget = fuelTarget;
            if (_text != null)
            {
                _text.text = Loc.T(message); // STEP 126-B: fixed notices; translated sentences pass through
            }
            if (_background != null)
            {
                _background.Set(_background.Theme, background);
            }
            if (_themedText != null)
            {
                _themedText.SetColor(words);
            }
            if (_root != null)
            {
                _root.SetActive(true); // STEP 123-A: stays in its place under the windows, so it never covers an open window
            }
            _hideAt = Time.unscaledTime + _seconds;
        }

        private static SelectableObject FindSelectable(GameId id)
        {
            foreach (SelectableObject s in FindObjectsByType<SelectableObject>(FindObjectsSortMode.None))
            {
                if (s.Id == id)
                {
                    return s;
                }
            }
            return null;
        }

        private void OnMinutePassed(GameMinutePassedEvent e) => CheckBottleneck(e.TotalMinutes);

        private void OnEquipmentChanged(EquipmentChangedEvent e)
        {
            if (e.Change == EquipmentChange.StateChanged && e.State == EquipmentWorkState.OutOfFuel)
            {
                ShowOutOfFuel(e.EquipmentId);
            }
        }
    }
}
