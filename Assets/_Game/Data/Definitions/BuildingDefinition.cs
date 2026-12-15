using System.Collections.Generic;
using GoldMineFrontier.Core;
using UnityEngine;

namespace GoldMineFrontier.Data
{
    /// <summary>
    /// Fixed properties of a building type (GAME_DESIGN 5 "자유 건설"). STEP 090: entrance cell and upgrade level fields; the building's
    /// current state (where it stands, which way it faces, its level) lives in Construction's BuildingState.
    /// (건물 설정: 건설 비용, 점유 칸 수, 운영비, 저장 용량, 최대 업그레이드 단계, 입구 칸, 단계별 업그레이드 정보)
    /// </summary>
    [CreateAssetMenu(menuName = "Gold Mine Frontier/Building Definition", fileName = "Building_New")]
    public sealed class BuildingDefinition : GameDefinition
    {
        public const int MaxFootprintCells = 20;

        [SerializeField] private BuildingCategory _category = BuildingCategory.GoldVault;

        [Tooltip("Construction cost.")]
        [Min(0)] [SerializeField] private long _buildCost = 1000;

        [Tooltip("Size on the build grid in cells (x by z). Cell size is fixed in STEP 030/091.")]
        [SerializeField] private Vector2Int _footprintCells = new Vector2Int(2, 2);

        [Tooltip("Operating cost per game day.")]
        [Min(0)] [SerializeField] private long _operatingCostPerDay = 10;

        [Tooltip("Storage capacity in screen units: tonnes of EACH ore type (ore storage), tonnes of raw ore and of crushed ore (crusher hopper, STEP 076, and output, STEP 083), grams of gold (vault), litres of fuel (fuel tank). 0 if it stores nothing.")]
        [Min(0)] [SerializeField] private float _storageCapacity = 0f;

        [Tooltip("Highest upgrade level (0 = cannot be upgraded).")]
        [Range(0, 10)] [SerializeField] private int _maxUpgradeLevel = 0;

        [Tooltip("STEP 090: the entrance cell, relative to the lower-left footprint cell before rotation (outside the footprint, touching one side; e.g. (1, -1) = in front of the second cell of the south side). Turns with the building.")]
        [SerializeField] private Vector2Int _entranceCell = new Vector2Int(0, -1);

        [Tooltip("STEP 090: one entry per upgrade level 1..Max upgrade level (values and effects in STEP 097). Empty when it cannot be upgraded.")]
        [SerializeField] private List<BuildingUpgradeLevel> _upgradeLevels = new List<BuildingUpgradeLevel>();

        public BuildingCategory Category => _category;
        public long BuildCost => _buildCost;
        public Vector2Int FootprintCells => _footprintCells;
        public long OperatingCostPerDay => _operatingCostPerDay;
        public float StorageCapacity => _storageCapacity;

        /// <summary>Storage capacity in base units (kg of ore, or mg of gold for a vault; STEP 041), nearest. 0 if invalid.</summary>
        public long StorageCapacityBaseUnits => ResourceUnits.TryFromDisplayNearest(_storageCapacity, out long amount) ? amount : 0;

        public int MaxUpgradeLevel => _maxUpgradeLevel;

        /// <summary>STEP 090: the entrance cell relative to the lower-left footprint cell before rotation (see the Inspector tooltip).</summary>
        public Vector2Int EntranceCell => _entranceCell;

        /// <summary>STEP 090: upgrade levels 1..<see cref="MaxUpgradeLevel"/> (index 0 = level 1; values in STEP 097).</summary>
        public IReadOnlyList<BuildingUpgradeLevel> UpgradeLevels => _upgradeLevels;

        /// <summary>The values of upgrade <paramref name="level"/> (1..max), or null for level 0 or a level without values (STEP 097).</summary>
        public BuildingUpgradeLevel UpgradeAt(int level) => level >= 1 && level <= _upgradeLevels.Count ? _upgradeLevels[level - 1] : null;

        /// <summary>Daily operating cost at an upgrade level, dollars (STEP 097: + the level's upkeep bonus %, rounded down).</summary>
        public long OperatingCostAt(int level)
        {
            BuildingUpgradeLevel up = UpgradeAt(level);
            return up == null ? _operatingCostPerDay : _operatingCostPerDay * (100 + up.UpkeepBonusPercent) / 100;
        }

        /// <summary>Storage capacity per stored resource at an upgrade level, base units (STEP 097: + the level's capacity bonus %).</summary>
        public long StorageCapacityAt(int level)
        {
            BuildingUpgradeLevel up = UpgradeAt(level);
            long baseUnits = StorageCapacityBaseUnits;
            return up == null ? baseUnits : baseUnits / 100 * (100 + up.CapacityBonusPercent) + baseUnits % 100 * (100 + up.CapacityBonusPercent) / 100;
        }

        /// <summary>Work speed bonus at an upgrade level, % (STEP 097; 0 at level 0).</summary>
        public int SpeedBonusAt(int level) => UpgradeAt(level)?.SpeedBonusPercent ?? 0;

        /// <summary>True when <paramref name="entrance"/> touches one side of a <paramref name="footprint"/> from outside (not a corner).</summary>
        public static bool IsValidEntrance(Vector2Int footprint, Vector2Int entrance)
        {
            bool alongX = entrance.x >= 0 && entrance.x < footprint.x && (entrance.y == -1 || entrance.y == footprint.y);
            bool alongZ = entrance.y >= 0 && entrance.y < footprint.y && (entrance.x == -1 || entrance.x == footprint.x);
            return alongX || alongZ;
        }

        /// <summary>
        /// Resources this kind of building stores (STEP 042). Each one gets the full <see cref="StorageCapacityBaseUnits"/>
        /// separately (developer decision: capacity per resource, not shared). Empty for buildings that store nothing.
        /// </summary>
        public IReadOnlyList<ResourceType> StoredResources => StoredResourcesOf(_category);

        /// <summary>Resources stored by a building category (see <see cref="StoredResources"/>).</summary>
        public static IReadOnlyList<ResourceType> StoredResourcesOf(BuildingCategory category)
        {
            switch (category)
            {
                case BuildingCategory.GoldVault: return GoldOnly;
                case BuildingCategory.OreStorage: return OreTypes;
                case BuildingCategory.FuelTank: return FuelOnly;
                case BuildingCategory.Crusher: return CrusherOres; // STEP 076: the hopper trucks fill; STEP 083: the crushed-ore output
                default: return Nothing;
            }
        }

        private static readonly ResourceType[] GoldOnly = { ResourceType.Gold };
        private static readonly ResourceType[] OreTypes = { ResourceType.RawOre, ResourceType.CrushedOre };
        private static readonly ResourceType[] FuelOnly = { ResourceType.Fuel };
        private static readonly ResourceType[] CrusherOres = { ResourceType.RawOre, ResourceType.CrushedOre };
        private static readonly ResourceType[] Nothing = new ResourceType[0];

        protected override void ValidateValues(List<string> errors)
        {
            DefinitionChecks.MoneyAmount(errors, "Build cost", _buildCost);
            DefinitionChecks.InRange(errors, "Footprint X (cells)", _footprintCells.x, 1, MaxFootprintCells);
            DefinitionChecks.InRange(errors, "Footprint Z (cells)", _footprintCells.y, 1, MaxFootprintCells);
            DefinitionChecks.MoneyAmount(errors, "Operating cost per day", _operatingCostPerDay);
            DefinitionChecks.NonNegative(errors, "Storage capacity", _storageCapacity);
            DefinitionChecks.ResourceAmount(errors, "Storage capacity", _storageCapacity);
            bool storesThings = StoredResourcesOf(_category).Count > 0;
            if (storesThings)
            {
                DefinitionChecks.Positive(errors, _category + " storage capacity", _storageCapacity);
            }
            DefinitionChecks.InRange(errors, "Max upgrade level", _maxUpgradeLevel, 0, 10);
            if (!IsValidEntrance(_footprintCells, _entranceCell))
            {
                errors.Add("Entrance cell " + _entranceCell + " must touch one side of the " + _footprintCells.x + "x" + _footprintCells.y + " footprint from outside.");
            }
            if (_upgradeLevels.Count > 0 && _upgradeLevels.Count != _maxUpgradeLevel)
            {
                errors.Add("Upgrade levels: " + _upgradeLevels.Count + " entries for max level " + _maxUpgradeLevel + " (one per level, or none until STEP 097).");
            }
            for (int i = 0; i < _upgradeLevels.Count; i++)
            {
                BuildingUpgradeLevel level = _upgradeLevels[i];
                if (level == null)
                {
                    errors.Add("Upgrade level " + (i + 1) + " is empty.");
                    continue;
                }
                DefinitionChecks.MoneyAmount(errors, "Upgrade level " + (i + 1) + " cost", level.Cost);
                DefinitionChecks.InRange(errors, "Upgrade level " + (i + 1) + " capacity bonus %", level.CapacityBonusPercent, 0, 1000);
                DefinitionChecks.InRange(errors, "Upgrade level " + (i + 1) + " speed bonus %", level.SpeedBonusPercent, 0, 1000);
                DefinitionChecks.InRange(errors, "Upgrade level " + (i + 1) + " upkeep bonus %", level.UpkeepBonusPercent, 0, 1000);
            }
        }
    }
}
