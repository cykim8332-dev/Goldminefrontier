using System.Collections.Generic;
using GoldMineFrontier.Core;
using UnityEngine;

namespace GoldMineFrontier.Data
{
    /// <summary>
    /// Fixed properties of an equipment model (GAME_DESIGN 5 "산업 장비"). Detailed in STEP 068.
    /// (장비 설정: 가격, 작업 속도, 적재량, 연료, 내구도, 유지비, 필요 기술력)
    /// </summary>
    [CreateAssetMenu(menuName = "Gold Mine Frontier/Equipment Definition", fileName = "Equipment_New")]
    public sealed class EquipmentDefinition : GameDefinition
    {
        [SerializeField] private EquipmentCategory _category = EquipmentCategory.DumpTruck;

        [Tooltip("Purchase price.")]
        [Min(0)] [SerializeField] private long _purchasePrice = 5000;

        [Tooltip("Work speed multiplier (1 = normal). For trucks: driving speed factor.")]
        [Min(0)] [SerializeField] private float _workSpeed = 1f;

        [Tooltip("Load capacity in tonnes (0 if the equipment carries nothing).")]
        [Min(0)] [SerializeField] private float _capacityTons = 10f;

        [Tooltip("Fuel used per game hour while working, in litres.")]
        [Min(0)] [SerializeField] private float _fuelPerHour = 5f;

        [Tooltip("Durability when new. Decreases while working; 0 = broken.")]
        [Min(0)] [SerializeField] private float _maxDurability = 100f;

        [Tooltip("Upkeep cost per game day.")]
        [Min(0)] [SerializeField] private long _maintenancePerDay = 20;

        [Tooltip("Minimum operator technique (0-100) to run it efficiently.")]
        [Range(0, 100)] [SerializeField] private int _requiredTechnique = 20;

        public EquipmentCategory Category => _category;
        public long PurchasePrice => _purchasePrice;
        public float WorkSpeed => _workSpeed;
        public float CapacityTons => _capacityTons;
        public float FuelPerHour => _fuelPerHour;

        /// <summary>Load capacity in kilograms (STEP 041 base unit), nearest kg. 0 if invalid.</summary>
        public long CapacityKilograms => ResourceUnits.TryFromDisplayNearest(_capacityTons, out long kg) ? kg : 0;

        /// <summary>Fuel per game hour in milliliters (STEP 041 base unit), nearest mL. 0 if invalid.</summary>
        public long FuelPerHourMilliliters => ResourceUnits.TryFromDisplayNearest(_fuelPerHour, out long ml) ? ml : 0;

        public float MaxDurability => _maxDurability;
        public long MaintenancePerDay => _maintenancePerDay;
        public int RequiredTechnique => _requiredTechnique;

        protected override void ValidateValues(List<string> errors)
        {
            DefinitionChecks.MoneyAmount(errors, "Purchase price", _purchasePrice);
            DefinitionChecks.Positive(errors, "Work speed", _workSpeed);
            DefinitionChecks.NonNegative(errors, "Capacity (t)", _capacityTons);
            DefinitionChecks.ResourceAmount(errors, "Capacity (t)", _capacityTons);
            if (_category == EquipmentCategory.DumpTruck)
            {
                DefinitionChecks.Positive(errors, "Dump truck capacity (t)", _capacityTons);
            }
            DefinitionChecks.NonNegative(errors, "Fuel per hour", _fuelPerHour);
            DefinitionChecks.ResourceAmount(errors, "Fuel per hour (L)", _fuelPerHour);
            DefinitionChecks.Positive(errors, "Max durability", _maxDurability);
            DefinitionChecks.MoneyAmount(errors, "Maintenance per day", _maintenancePerDay);
            DefinitionChecks.InRange(errors, "Required technique", _requiredTechnique, 0, 100);
        }
    }
}
