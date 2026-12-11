using System.Collections.Generic;
using GoldMineFrontier.Core;
using UnityEngine;

namespace GoldMineFrontier.Data
{
    /// <summary>
    /// Fixed properties of an equipment model (GAME_DESIGN "산업 장비", detailed in STEP 068 — developer decisions):
    /// price, work speed (excavator: tonnes dug per hour), load (truck), driving speed, fuel per working hour (fuel is used only while
    /// working), durability and hours of work until worn out, upkeep per day (paid once a day), and the operator technique it needs —
    /// below it the machine still runs but slower (<see cref="EfficiencyAtZeroTechniquePercent"/> at technique 0, 100% at the
    /// requirement, up to <see cref="EfficiencyAtFullTechniquePercent"/> at technique 100). MVP values are temporary.
    /// (장비 설정: 가격, 작업 속도, 적재량, 이동 속도, 연료, 내구도, 유지비, 필요 기술력과 기술력 효율)
    /// </summary>
    [CreateAssetMenu(menuName = "Gold Mine Frontier/Equipment Definition", fileName = "Equipment_New")]
    public sealed class EquipmentDefinition : GameDefinition
    {
        /// <summary>Upper limits of the checks (STEP 068).</summary>
        public const int MaxDurabilityLimit = 10_000;
        public const int MaxWearOutHours = 10_000;
        public const float MaxMoveSpeed = 30f;
        public const int MinEfficiencyPercent = 10;
        public const int MaxEfficiencyPercent = 200;
        public const int MaxOwnedLimit = 50;

        [SerializeField] private EquipmentCategory _category = EquipmentCategory.DumpTruck;

        [Header("Cost")]
        [Tooltip("Purchase price ($).")]
        [Min(0)] [SerializeField] private long _purchasePrice = 3000;

        [Tooltip("Upkeep paid once per game day ($), working or not.")]
        [Min(0)] [SerializeField] private long _maintenancePerDay = 30;

        [Tooltip("Most machines of this model the player can own (STEP 070).")]
        [Range(1, MaxOwnedLimit)] [SerializeField] private int _maxOwned = 4;

        [Header("Performance")]
        [Tooltip("Excavator: tonnes dug per game hour at 100% efficiency (must be above 0). Trucks: 0 (they carry, they do not dig).")]
        [Min(0)] [SerializeField] private float _workTonsPerHour;

        [Tooltip("Load capacity in tonnes (dump trucks: above 0; 0 if the equipment carries nothing).")]
        [Min(0)] [SerializeField] private float _capacityTons = 10f;

        [Tooltip("Driving speed in metres per (real) second.")]
        [Min(0)] [SerializeField] private float _moveSpeed = 5f;

        [Header("Fuel and wear")]
        [Tooltip("Fuel used per game hour while working, in litres (nothing while parked).")]
        [Min(0)] [SerializeField] private float _fuelPerHour = 8f;

        [Tooltip("Fuel tank size in litres (STEP 069). New equipment comes with a full tank.")]
        [Min(0)] [SerializeField] private float _fuelTankLiters = 160f;

        [Tooltip("Durability points when new. Goes down while working; 0 = broken.")]
        [Min(1)] [SerializeField] private int _maxDurability = 100;

        [Tooltip("Game hours of work from full durability to 0.")]
        [Min(1)] [SerializeField] private int _wearOutHours = 100;

        [Header("Operator")]
        [Tooltip("Operator technique (0-100) for 100% efficiency. Lower still drives, but slower.")]
        [Range(0, 100)] [SerializeField] private int _requiredTechnique = 30;

        [Tooltip("Efficiency (%) with an operator of technique 0.")]
        [Range(MinEfficiencyPercent, 100)] [SerializeField] private int _efficiencyAtZeroTechniquePercent = 50;

        [Tooltip("Efficiency (%) with an operator of technique 100.")]
        [Range(100, MaxEfficiencyPercent)] [SerializeField] private int _efficiencyAtFullTechniquePercent = 120;

        public EquipmentCategory Category => _category;
        public long PurchasePrice => _purchasePrice;
        public long MaintenancePerDay => _maintenancePerDay;
        public int MaxOwned => _maxOwned;
        public float WorkTonsPerHour => _workTonsPerHour;
        public float CapacityTons => _capacityTons;
        public float MoveSpeed => _moveSpeed;
        public float FuelPerHour => _fuelPerHour;
        public float FuelTankLiters => _fuelTankLiters;
        public int MaxDurability => _maxDurability;
        public int WearOutHours => _wearOutHours;
        public int RequiredTechnique => _requiredTechnique;
        public int EfficiencyAtZeroTechniquePercent => _efficiencyAtZeroTechniquePercent;
        public int EfficiencyAtFullTechniquePercent => _efficiencyAtFullTechniquePercent;

        /// <summary>Work speed in kilograms per game hour (STEP 041 base unit), nearest kg. 0 if invalid.</summary>
        public long WorkKilogramsPerHour => ResourceUnits.TryFromDisplayNearest(_workTonsPerHour, out long kg) ? kg : 0;

        /// <summary>Load capacity in kilograms (STEP 041 base unit), nearest kg. 0 if invalid.</summary>
        public long CapacityKilograms => ResourceUnits.TryFromDisplayNearest(_capacityTons, out long kg) ? kg : 0;

        /// <summary>Fuel per game hour in milliliters (STEP 041 base unit), nearest mL. 0 if invalid.</summary>
        public long FuelPerHourMilliliters => ResourceUnits.TryFromDisplayNearest(_fuelPerHour, out long ml) ? ml : 0;

        /// <summary>Fuel tank size in milliliters (STEP 069), nearest mL. 0 if invalid.</summary>
        public long FuelTankMilliliters => ResourceUnits.TryFromDisplayNearest(_fuelTankLiters, out long ml) ? ml : 0;

        protected override void ValidateValues(List<string> errors)
        {
            DefinitionChecks.InRange(errors, "Category", (int)_category, (int)EquipmentCategory.Excavator, (int)EquipmentCategory.DumpTruck);
            DefinitionChecks.MoneyAmount(errors, "Purchase price", _purchasePrice);
            DefinitionChecks.Positive(errors, "Purchase price", _purchasePrice);
            DefinitionChecks.MoneyAmount(errors, "Maintenance per day", _maintenancePerDay);
            DefinitionChecks.InRange(errors, "Max owned", _maxOwned, 1, MaxOwnedLimit);
            DefinitionChecks.NonNegative(errors, "Work (t/h)", _workTonsPerHour);
            DefinitionChecks.ResourceAmount(errors, "Work (t/h)", _workTonsPerHour);
            DefinitionChecks.NonNegative(errors, "Capacity (t)", _capacityTons);
            DefinitionChecks.ResourceAmount(errors, "Capacity (t)", _capacityTons);
            if (_category == EquipmentCategory.Excavator)
            {
                DefinitionChecks.Positive(errors, "Excavator work (t/h)", _workTonsPerHour);
            }
            if (_category == EquipmentCategory.DumpTruck)
            {
                DefinitionChecks.Positive(errors, "Dump truck capacity (t)", _capacityTons);
            }
            DefinitionChecks.Positive(errors, "Move speed", _moveSpeed);
            DefinitionChecks.InRange(errors, "Move speed", _moveSpeed, 0, MaxMoveSpeed);
            DefinitionChecks.NonNegative(errors, "Fuel per hour", _fuelPerHour);
            DefinitionChecks.ResourceAmount(errors, "Fuel per hour (L)", _fuelPerHour);
            DefinitionChecks.Positive(errors, "Fuel tank (L)", _fuelTankLiters);
            DefinitionChecks.ResourceAmount(errors, "Fuel tank (L)", _fuelTankLiters);
            DefinitionChecks.InRange(errors, "Max durability", _maxDurability, 1, MaxDurabilityLimit);
            DefinitionChecks.InRange(errors, "Wear-out hours", _wearOutHours, 1, MaxWearOutHours);
            DefinitionChecks.InRange(errors, "Required technique", _requiredTechnique, 0, 100);
            DefinitionChecks.InRange(errors, "Efficiency at technique 0 (%)", _efficiencyAtZeroTechniquePercent, MinEfficiencyPercent, 100);
            DefinitionChecks.InRange(errors, "Efficiency at technique 100 (%)", _efficiencyAtFullTechniquePercent, 100, MaxEfficiencyPercent);
        }
    }
}
