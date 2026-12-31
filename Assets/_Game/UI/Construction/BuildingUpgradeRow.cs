using GoldMineFrontier.Construction;
using GoldMineFrontier.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GoldMineFrontier.UI
{
    /// <summary>
    /// The upgrade rows of a building window (STEP 097, developer decisions: 3 levels, finished at once). Put on a row inside each
    /// building window (gold plant, vault, crusher, fuel tank and the building window); it follows the selected building: "1 / 3
    /// (+50% space)" and "Upgrade $2,000" — locked without the money, "Max level" at the top, "No upgrades" for a card without levels,
    /// "Not working yet" for a building built in the game. The button only calls <see cref="ConstructionSystem.TryUpgrade"/>.
    /// (건물 창 업그레이드 줄: 선택한 건물의 단계·효과·비용, 누르면 업그레이드)
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BuildingUpgradeRow : MonoBehaviour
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
        public BuildingUpgradeResult LastResult { get; private set; } = BuildingUpgradeResult.NotReady;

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

        /// <summary>Shows the selected building's level and next price (every frame while its window is open; public for tests).</summary>
        public void Refresh()
        {
            if (_selection == null)
            {
                _selection = FindAnyObjectByType<SelectionController>();
            }
            SelectableObject selected = _selection != null ? _selection.Current : null;
            ConstructionSystem construction = ConstructionSystem.Current;
            BuildingState building = null;
            if (selected != null && selected.Kind == EntityKind.Building && construction != null && construction.Buildings != null)
            {
                construction.Buildings.TryGet(selected.Id, out building);
            }
            _shownId = building != null ? building.Id : GameId.None;
            if (building == null)
            {
                SetText(_levelText, "-");
                SetButton(false, UpgradeFormat.NoneText);
                return;
            }
            int level = building.UpgradeLevel;
            int capacity = building.Card.UpgradeAt(level)?.CapacityBonusPercent ?? 0;
            int speed = building.Card.SpeedBonusAt(level);
            SetText(_levelText, UpgradeFormat.LevelText(level, building.Card.MaxUpgradeLevel, capacity, speed));
            BuildingUpgradeResult can = construction.CanUpgrade(building.Id);
            switch (can)
            {
                case BuildingUpgradeResult.Success:
                case BuildingUpgradeResult.NotEnoughMoney:
                    SetButton(can == BuildingUpgradeResult.Success, UpgradeFormat.ButtonText(BuildingUpgrades.NextCost(building)));
                    break;
                case BuildingUpgradeResult.MaxLevel:
                    SetButton(false, building.Card.MaxUpgradeLevel > 0 ? UpgradeFormat.MaxText : UpgradeFormat.NoneText);
                    break;
                case BuildingUpgradeResult.NotWorking:
                    SetButton(false, UpgradeFormat.NotWorkingText);
                    break;
                default:
                    SetButton(false, UpgradeFormat.NoneText);
                    break;
            }
        }

        /// <summary>The Upgrade button (public for tests).</summary>
        public void OnUpgradeClicked()
        {
            if (_shownId.IsValid && ConstructionSystem.Current != null)
            {
                LastResult = ConstructionSystem.Current.TryUpgrade(_shownId, out _);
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
