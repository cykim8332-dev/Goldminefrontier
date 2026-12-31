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
        public static string KindText(EquipmentCategory category) => Loc.T(category == EquipmentCategory.DumpTruck ? "Dump Truck" : "Excavator");

        /// <summary>Excavator "Dig 2.00 t/h", truck "Load 10.00 t".</summary>
        public static string PerformanceText(EquipmentDefinition card) => card.Category == EquipmentCategory.Excavator
            ? Loc.F("Dig {0}/h", ResourceUnits.Format(ResourceType.RawOre, card.WorkKilogramsPerHour))
            : Loc.F("Load {0}", ResourceUnits.Format(ResourceType.RawOre, card.CapacityKilograms));

        /// <summary>"Fuel 12.0 L/h · tank 240.0 L".</summary>
        public static string FuelText(EquipmentDefinition card) =>
            Loc.F("Fuel {0}/h · tank {1}", ResourceUnits.Format(ResourceType.Fuel, card.FuelPerHourMilliliters), ResourceUnits.Format(ResourceType.Fuel, card.FuelTankMilliliters));

        /// <summary>"Upkeep $40 / day".</summary>
        public static string UpkeepText(long perDay) => Loc.F("Upkeep {0} / day", Money.Format(perDay));

        /// <summary>"Needs TEC 40".</summary>
        public static string TechniqueText(int required) => Loc.F("Needs TEC {0}", required);

        /// <summary>"Owned 1 / 2".</summary>
        public static string OwnedText(int owned, int max) => Loc.F("Owned {0} / {1}", owned, max);

        /// <summary>The buy button text for the current check result.</summary>
        public static string BuyButtonText(BuyResult check, long price)
        {
            switch (check)
            {
                case BuyResult.Success: return Loc.F("Buy {0}", Money.Format(price));
                case BuyResult.InsufficientFunds: return Loc.F("Need {0}", Money.Format(price));
                case BuyResult.LimitReached: return Loc.T("Limit reached");
                case BuyResult.NoParkingSpot: return Loc.T("Parking full");
                default: return Loc.T("Unavailable");
            }
        }

        /// <summary>The message after pressing buy.</summary>
        public static string ResultText(BuyResult result, string name)
        {
            switch (result)
            {
                case BuyResult.Success: return Loc.F("Bought {0}! It is waiting in the parking area.", Loc.T(name));
                case BuyResult.InsufficientFunds: return Loc.T("Not enough money.");
                case BuyResult.LimitReached: return Loc.F("You already own the most {0}s.", Loc.T(name));
                case BuyResult.NoParkingSpot: return Loc.T("No free parking spot.");
                case BuyResult.RegisterFailed: return Loc.T("Could not register it. The money was paid back.");
                default: return Loc.F("Could not buy ({0}).", result);
            }
        }

        /// <summary>Placeholder color: excavator yellow, truck orange.</summary>
        public static Color KindColor(EquipmentCategory category) =>
            category == EquipmentCategory.DumpTruck ? new Color(0.91f, 0.55f, 0.20f) : new Color(0.95f, 0.76f, 0.20f);
    }
}
