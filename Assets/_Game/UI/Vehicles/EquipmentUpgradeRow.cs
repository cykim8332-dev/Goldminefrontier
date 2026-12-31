using GoldMineFrontier.Core;
using GoldMineFrontier.Vehicles;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GoldMineFrontier.UI
{
    /// <summary>
    /// The upgrade rows of the machine window (STEP 097, developer decisions: 3 levels, half the purchase price × the level, finished
    /// at once): "1 / 3 (+20% digging)" or "(+20% load)" and "Upgrade $3,000" — locked without the money, "Max level" at the top.
    /// The button only calls <see cref="EquipmentUpgrades.TryUpgrade"/>. (장비 창 업그레이드 줄)
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class EquipmentUpgradeRow : MonoBehaviour
    {
        [Tooltip("Selection to follow. Empty = the SelectionController in the scene.")]
        [SerializeField] private SelectionController _selection;

        [SerializeField] private TMP_Text _levelText;
        [SerializeField] private Button _button;
        [SerializeField] private TMP_Text _buttonText;

        private GameId _shownId;

        public GameId ShownId => _shownId;
        public TMP_Text LevelText => _levelText;
        public Button Button => _button;
        public TMP_Text ButtonText => _buttonText;

        /// <summary>The answer of the last press.</summary>
        public EquipmentUpgradeResult LastResult { get; private set; } = EquipmentUpgradeResult.NotFound;

        private void Awake()
        {
            if (_button != null)
            {
                _button.onClick.AddListener(OnUpgradeClicked);
            }
        }

        private void OnDestroy()
        {
            if (_button != null)
            {
                _button.onClick.RemoveListener(OnUpgradeClicked);
            }
        }

        private void LateUpdate() => Refresh();

        /// <summary>Shows the selected machine's level and next price (public for tests).</summary>
        public void Refresh()
        {
            if (_selection == null)
            {
                _selection = FindAnyObjectByType<SelectionController>();
            }
            SelectableObject selected = _selection != null ? _selection.Current : null;
            VehicleSystem vehicles = VehicleSystem.Current;
            EquipmentState machine = null;
            if (selected != null && selected.Kind == EntityKind.Equipment && vehicles != null && vehicles.Fleet != null && vehicles.Upgrades != null)
            {
                vehicles.Fleet.TryGet(selected.Id, out machine);
            }
            _shownId = machine != null ? machine.Id : GameId.None;
            if (machine == null)
            {
                SetText(_levelText, "-");
                SetButton(false, UpgradeFormat.NoneText);
                return;
            }
            string what = Loc.T(machine.Model != null && machine.Model.CapacityKilograms > 0 ? "load" : "digging");
            SetText(_levelText, UpgradeFormat.LevelText(machine.UpgradeLevel, EquipmentFleet.MaxUpgradeLevel,
                EquipmentUpgrades.BonusPercentPerLevel * machine.UpgradeLevel, what));
            EquipmentUpgradeResult can = vehicles.Upgrades.CanUpgrade(machine.Id);
            if (can == EquipmentUpgradeResult.MaxLevel)
            {
                SetButton(false, UpgradeFormat.MaxText);
            }
            else
            {
                SetButton(can == EquipmentUpgradeResult.Success, UpgradeFormat.ButtonText(vehicles.Upgrades.NextCost(machine.Id)));
            }
        }

        /// <summary>The Upgrade button (public for tests).</summary>
        public void OnUpgradeClicked()
        {
            if (_shownId.IsValid && VehicleSystem.Current != null && VehicleSystem.Current.Upgrades != null)
            {
                LastResult = VehicleSystem.Current.Upgrades.TryUpgrade(_shownId, out _);
            }
            Refresh();
        }

        private void SetButton(bool interactable, string text)
        {
            if (_button != null)
            {
                _button.interactable = interactable;
            }
            SetText(_buttonText, Loc.T(text)); // fixed English labels; the cost text is already translated and passes through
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
