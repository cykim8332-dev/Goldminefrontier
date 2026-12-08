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

        [Tooltip("Storage capacity (tonnes of ore, or grams of gold for a vault). 0 if it stores nothing.")]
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

        protected override void ValidateValues(List<string> errors)
        {
            DefinitionChecks.MoneyAmount(errors, "Build cost", _buildCost);
            DefinitionChecks.InRange(errors, "Footprint X (cells)", _footprintCells.x, 1, MaxFootprintCells);
            DefinitionChecks.InRange(errors, "Footprint Z (cells)", _footprintCells.y, 1, MaxFootprintCells);
            DefinitionChecks.MoneyAmount(errors, "Operating cost per day", _operatingCostPerDay);
            DefinitionChecks.NonNegative(errors, "Storage capacity", _storageCapacity);
            DefinitionChecks.ResourceAmount(errors, "Storage capacity", _storageCapacity);
            bool storesThings = _category == BuildingCategory.GoldVault || _category == BuildingCategory.OreStorage;
            if (storesThings)
            {
                DefinitionChecks.Positive(errors, _category + " storage capacity", _storageCapacity);
            }
            DefinitionChecks.InRange(errors, "Max upgrade level", _maxUpgradeLevel, 0, 10);
        }
    }
}
