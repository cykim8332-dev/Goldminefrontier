using System.Collections.Generic;

namespace GoldMineFrontier.Vehicles
{
    /// <summary>
    /// Fuel, wear and repair numbers (STEP 075, developer decisions, MVP temporary values): a full repair costs 20% of the machine's
    /// price (less when less worn); below durability 30 a running machine may break down at random — (30 − durability) × 0.5% per
    /// running hour; a machine standing at its parking spot takes 4 L a minute from the fuel tank building; fuel is bought in packs
    /// of 100 L (STEP 132: $200; the value lives on VehicleSystem in the scene).
    /// (연료·마모·수리 수치: 수리비 장비 값의 20%, 내구도 30 미만 무작위 고장, 주차장 자동 보충 분당 4 L, 연료 100 L $200 — STEP 132)
    /// </summary>
    public readonly struct ServiceRules
    {
        public ServiceRules(int repairPercentOfPrice, int breakdownBelowDurability, int breakdownPermillePerPointHour,
            long autoRefuelMillilitersPerMinute, long fuelPackMilliliters, long fuelPackPrice)
        {
            RepairPercentOfPrice = repairPercentOfPrice;
            BreakdownBelowDurability = breakdownBelowDurability;
            BreakdownPermillePerPointHour = breakdownPermillePerPointHour;
            AutoRefuelMillilitersPerMinute = autoRefuelMillilitersPerMinute;
            FuelPackMilliliters = fuelPackMilliliters;
            FuelPackPrice = fuelPackPrice;
        }

        /// <summary>The developer's values: 20%, below 30, 5‰ per point per hour, 4 L a minute, 100 L for $200 (STEP 132).</summary>
        public static ServiceRules Default => new ServiceRules(20, 30, 5, 4_000, 100_000, 200);

        /// <summary>Cost of a full repair in percent of the purchase price.</summary>
        public int RepairPercentOfPrice { get; }

        /// <summary>Random breakdowns can happen below this many durability points (and the window warns).</summary>
        public int BreakdownBelowDurability { get; }

        /// <summary>Breakdown chance per running hour for each point below the line, in permille (5 = 0.5%).</summary>
        public int BreakdownPermillePerPointHour { get; }

        /// <summary>Fuel moved from the fuel tank building into a machine at its parking spot each game minute, mL.</summary>
        public long AutoRefuelMillilitersPerMinute { get; }

        /// <summary>Fuel bought with one press, mL.</summary>
        public long FuelPackMilliliters { get; }

        /// <summary>Price of one pack, dollars.</summary>
        public long FuelPackPrice { get; }

        public bool IsValid(List<string> errors)
        {
            int before = errors.Count;
            if (RepairPercentOfPrice < 0 || RepairPercentOfPrice > 100)
            {
                errors.Add("Repair cost must be 0-100% of the price.");
            }
            if (BreakdownBelowDurability < 0 || BreakdownBelowDurability > 10_000)
            {
                errors.Add("Breakdown line must be 0-10000 durability.");
            }
            if (BreakdownPermillePerPointHour < 0 || BreakdownPermillePerPointHour > 1000)
            {
                errors.Add("Breakdown chance must be 0-1000 permille per point per hour.");
            }
            if (AutoRefuelMillilitersPerMinute < 0 || FuelPackMilliliters <= 0 || FuelPackPrice < 0)
            {
                errors.Add("Refuel speed, fuel pack size and price must be positive.");
            }
            return errors.Count == before;
        }
    }
}
