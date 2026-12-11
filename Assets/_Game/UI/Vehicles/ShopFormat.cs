using GoldMineFrontier.Core;
using GoldMineFrontier.Data;
using GoldMineFrontier.Vehicles;
using UnityEngine;

namespace GoldMineFrontier.UI
{
    /// <summary>
    /// Texts and placeholder colors of the equipment shop (STEP 070, English — the font has no Korean yet).
    /// (장비 구매 화면 글자·임시 색)
    /// </summary>
    public static class ShopFormat
    {
        public const string Title = "Equipment Shop";
        public const string OpenButton = "Shop";

        /// <summary>"Excavator" / "Dump Truck".</summary>
        public static string KindText(EquipmentCategory category) => category == EquipmentCategory.DumpTruck ? "Dump Truck" : "Excavator";

        /// <summary>Excavator "Dig 2.00 t/h", truck "Load 10.00 t".</summary>
        public static string PerformanceText(EquipmentDefinition card) => card.Category == EquipmentCategory.Excavator
            ? "Dig " + ResourceUnits.Format(ResourceType.RawOre, card.WorkKilogramsPerHour) + "/h"
            : "Load " + ResourceUnits.Format(ResourceType.RawOre, card.CapacityKilograms);

        /// <summary>"Fuel 12.0 L/h · tank 240.0 L".</summary>
        public static string FuelText(EquipmentDefinition card) =>
            "Fuel " + ResourceUnits.Format(ResourceType.Fuel, card.FuelPerHourMilliliters) + "/h · tank " + ResourceUnits.Format(ResourceType.Fuel, card.FuelTankMilliliters);

        /// <summary>"Upkeep $40 / day".</summary>
        public static string UpkeepText(long perDay) => "Upkeep " + Money.Format(perDay) + " / day";

        /// <summary>"Needs TEC 40".</summary>
        public static string TechniqueText(int required) => "Needs TEC " + required;

        /// <summary>"Owned 1 / 2".</summary>
        public static string OwnedText(int owned, int max) => "Owned " + owned + " / " + max;

        /// <summary>The buy button text for the current check result.</summary>
        public static string BuyButtonText(BuyResult check, long price)
        {
            switch (check)
            {
                case BuyResult.Success: return "Buy " + Money.Format(price);
                case BuyResult.InsufficientFunds: return "Need " + Money.Format(price);
                case BuyResult.LimitReached: return "Limit reached";
                case BuyResult.NoParkingSpot: return "Parking full";
                default: return "Unavailable";
            }
        }

        /// <summary>The message after pressing buy.</summary>
        public static string ResultText(BuyResult result, string name)
        {
            switch (result)
            {
                case BuyResult.Success: return "Bought " + name + "! It is waiting in the parking area.";
                case BuyResult.InsufficientFunds: return "Not enough money.";
                case BuyResult.LimitReached: return "You already own the most " + name + "s.";
                case BuyResult.NoParkingSpot: return "No free parking spot.";
                case BuyResult.RegisterFailed: return "Could not register it. The money was paid back.";
                default: return "Could not buy (" + result + ").";
            }
        }

        /// <summary>Placeholder color: excavator yellow, truck orange.</summary>
        public static Color KindColor(EquipmentCategory category) =>
            category == EquipmentCategory.DumpTruck ? new Color(0.91f, 0.55f, 0.20f) : new Color(0.95f, 0.76f, 0.20f);
    }
}
