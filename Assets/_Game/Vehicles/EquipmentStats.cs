using System;
using GoldMineFrontier.Data;

namespace GoldMineFrontier.Vehicles
{
    /// <summary>
    /// An equipment model's numbers in base units (STEP 068), made from a valid <see cref="EquipmentDefinition"/>: price, upkeep per day,
    /// work kg/h, load kg, fuel mL per working hour, durability, wear-out hours, and the operator rule (developer decision: a less
    /// skilled operator still drives, but slower). default(EquipmentStats) is invalid.
    /// (장비 수치(기본 단위)와 운전원 기술력 효율: 기술력 0 = 최저 %, 필요 기술력 = 100%, 100 = 최고 %, 사이는 직선)
    /// </summary>
    public readonly struct EquipmentStats
    {
        public const int FullPermille = 1000;

        public EquipmentStats(string modelId, EquipmentCategory category, long purchasePrice, long maintenancePerDay, long workKilogramsPerHour,
            long capacityKilograms, long fuelMillilitersPerHour, int maxDurability, int wearOutHours, int requiredTechnique,
            int efficiencyAtZeroTechniquePercent, int efficiencyAtFullTechniquePercent)
        {
            if (string.IsNullOrEmpty(modelId) || purchasePrice <= 0 || maintenancePerDay < 0 || workKilogramsPerHour < 0 || capacityKilograms < 0
                || fuelMillilitersPerHour < 0 || maxDurability < 1 || wearOutHours < 1 || requiredTechnique < 0 || requiredTechnique > 100
                || efficiencyAtZeroTechniquePercent < EquipmentDefinition.MinEfficiencyPercent || efficiencyAtZeroTechniquePercent > 100
                || efficiencyAtFullTechniquePercent < 100 || efficiencyAtFullTechniquePercent > EquipmentDefinition.MaxEfficiencyPercent)
            {
                throw new ArgumentException("Equipment stats are invalid.");
            }
            ModelId = modelId;
            Category = category;
            PurchasePrice = purchasePrice;
            MaintenancePerDay = maintenancePerDay;
            WorkKilogramsPerHour = workKilogramsPerHour;
            CapacityKilograms = capacityKilograms;
            FuelMillilitersPerHour = fuelMillilitersPerHour;
            MaxDurability = maxDurability;
            WearOutHours = wearOutHours;
            RequiredTechnique = requiredTechnique;
            EfficiencyAtZeroTechniquePercent = efficiencyAtZeroTechniquePercent;
            EfficiencyAtFullTechniquePercent = efficiencyAtFullTechniquePercent;
        }

        public string ModelId { get; }
        public EquipmentCategory Category { get; }
        public long PurchasePrice { get; }
        public long MaintenancePerDay { get; }
        public long WorkKilogramsPerHour { get; }
        public long CapacityKilograms { get; }
        public long FuelMillilitersPerHour { get; }
        public int MaxDurability { get; }
        public int WearOutHours { get; }
        public int RequiredTechnique { get; }
        public int EfficiencyAtZeroTechniquePercent { get; }
        public int EfficiencyAtFullTechniquePercent { get; }

        public bool IsValid => PurchasePrice > 0;

        /// <summary>
        /// How well an operator with this technique runs the machine, permille: technique 0 = the lowest %, the required technique = 1000,
        /// technique 100 = the highest %, straight lines between (rounded down). More technique is never slower. 0 for a technique
        /// outside 0..100 or invalid stats.
        /// </summary>
        public int OperatorPermille(int technique)
        {
            if (!IsValid || technique < 0 || technique > 100)
            {
                return 0;
            }
            int low = EfficiencyAtZeroTechniquePercent * 10;
            int high = EfficiencyAtFullTechniquePercent * 10;
            if (technique < RequiredTechnique)
            {
                return low + (FullPermille - low) * technique / RequiredTechnique;
            }
            if (RequiredTechnique == 100)
            {
                return FullPermille;
            }
            return FullPermille + (high - FullPermille) * (technique - RequiredTechnique) / (100 - RequiredTechnique);
        }

        /// <summary>Kilograms dug per game hour with an operator of this technique (rounded down). 0 for trucks or a bad technique.</summary>
        public long WorkKilogramsPerHourFor(int technique) => WorkKilogramsPerHour * OperatorPermille(technique) / FullPermille;

        /// <summary>Stats from a card, or false (with invalid default stats) when the card is missing or invalid.</summary>
        public static bool TryFrom(EquipmentDefinition definition, out EquipmentStats stats)
        {
            stats = default;
            if (definition == null || definition.Validate().Count > 0)
            {
                return false;
            }
            stats = new EquipmentStats(definition.DefinitionId, definition.Category, definition.PurchasePrice, definition.MaintenancePerDay,
                definition.WorkKilogramsPerHour, definition.CapacityKilograms, definition.FuelPerHourMilliliters, definition.MaxDurability,
                definition.WearOutHours, definition.RequiredTechnique, definition.EfficiencyAtZeroTechniquePercent,
                definition.EfficiencyAtFullTechniquePercent);
            return true;
        }

        public override string ToString() => ModelId + " (" + Category + ", $" + PurchasePrice + ")";
    }
}
