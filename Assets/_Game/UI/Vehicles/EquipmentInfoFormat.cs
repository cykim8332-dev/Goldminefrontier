using System.Globalization;
using GoldMineFrontier.Core;
using GoldMineFrontier.Data;
using GoldMineFrontier.Vehicles;

namespace GoldMineFrontier.UI
{
    /// <summary>
    /// Texts of the equipment info window (STEP 073, developer decision: tap a truck or an excavator to see a small window).
    /// English by default (GAME_DESIGN), amounts rounded down.
    /// (장비 정보 창 글자: 종류·상태·운전원·연료·짐/작업·내구도)
    /// </summary>
    public static class EquipmentInfoFormat
    {
        private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

        public const string LoadLabel = "Load";
        public const string WorkLabel = "Work";
        public const string None = "None";

        /// <summary>"Excavator" / "Dump truck".</summary>
        public static string KindText(EquipmentCategory category) => category == EquipmentCategory.DumpTruck ? "Dump truck" : "Excavator";

        /// <summary>"Parked", "Moving", "Working", "Out of fuel", "Broken".</summary>
        public static string StateText(EquipmentWorkState state)
        {
            switch (state)
            {
                case EquipmentWorkState.OutOfFuel: return "Out of fuel";
                default: return state.ToString();
            }
        }

        /// <summary>"160.0 / 160.0 L".</summary>
        public static string FuelText(long milliliters, long capacityMilliliters) =>
            ResourceUnits.Format(ResourceType.Fuel, milliliters < 0 ? 0 : milliliters).Replace(" L", "") + " / "
            + ResourceUnits.Format(ResourceType.Fuel, capacityMilliliters < 0 ? 0 : capacityMilliliters);

        /// <summary>A truck's load: "0.00 / 10.00 t".</summary>
        public static string LoadText(long kilograms, long capacityKilograms) =>
            ResourceUnits.Format(ResourceType.RawOre, kilograms < 0 ? 0 : kilograms).Replace(" t", "") + " / "
            + ResourceUnits.Format(ResourceType.RawOre, capacityKilograms < 0 ? 0 : capacityKilograms);

        /// <summary>An excavator's work: the vein it is sent to, or "None".</summary>
        public static string WorkText(string veinName) => string.IsNullOrEmpty(veinName) ? None : veinName;

        /// <summary>"100 / 100".</summary>
        public static string DurabilityText(int durability, int max) =>
            (durability < 0 ? 0 : durability).ToString(Invariant) + " / " + (max < 0 ? 0 : max).ToString(Invariant);
    }
}
