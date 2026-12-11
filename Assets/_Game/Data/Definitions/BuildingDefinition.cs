using System.Collections.Generic;
using GoldMineFrontier.Core;
using UnityEngine;

namespace GoldMineFrontier.Data
{
    /// <summary>
    /// Fixed properties of a building type (GAME_DESIGN 5 "자유 건설"). Detailed in STEP 090.
    /// (건물 설정: 건설 비용, 점유 칸 수, 운영비, 저장 용량, 최대 업그레이드 단계)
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

        public BuildingCategory Category => _category;
        public long BuildCost => _buildCost;
        public Vector2Int FootprintCells => _footprintCells;
        public long OperatingCostPerDay => _operatingCostPerDay;
        public float StorageCapacity => _storageCapacity;

        /// <summary>Storage capacity in base units (kg of ore, or mg of gold for a vault; STEP 041), nearest. 0 if invalid.</summary>
        public long StorageCapacityBaseUnits => ResourceUnits.TryFromDisplayNearest(_storageCapacity, out long amount) ? amount : 0;

        public int MaxUpgradeLevel => _maxUpgradeLevel;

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
        }
    }
}
