using System.Globalization;
using GoldMineFrontier.Core;
using GoldMineFrontier.Vehicles;

namespace GoldMineFrontier.UI
{
    /// <summary>
    /// Texts of the fuel tank window (STEP 075, developer decision: tap the fuel tank to buy fuel). English by default (GAME_DESIGN).
    /// (연료 탱크 창 글자: 저장량·가격·구매 버튼)
    /// </summary>
    public static class FuelTankFormat
    {
        private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

        public const string Title = "Fuel Tank";
        public const string Status = "Fuel for the machines";

        /// <summary>"500.0 / 2,000.0 L".</summary>
        public static string StockText(long milliliters, long capacityMilliliters) =>
            ResourceUnits.Format(ResourceType.Fuel, milliliters < 0 ? 0 : milliliters).Replace(" L", "") + " / "
            + ResourceUnits.Format(ResourceType.Fuel, capacityMilliliters < 0 ? 0 : capacityMilliliters);

        /// <summary>"$1.50 / L".</summary>
        public static string PriceText(long packMilliliters, long packPrice)
        {
            if (packMilliliters <= 0)
            {
                return "-";
            }
            decimal perLiter = packPrice * 1000m / packMilliliters;
            return "$" + perLiter.ToString("0.00", Invariant) + " / L";
        }

        /// <summary>The buy button: "Buy 100 L ($150)", or "Tank full" / "Not enough money" when it cannot buy.</summary>
        public static string BuyText(ServiceResult check, long packMilliliters, long packPrice)
        {
            switch (check)
            {
                case ServiceResult.TankFull: return Loc.T("Tank full");
                case ServiceResult.InsufficientFunds: return Loc.T("Not enough money");
                case ServiceResult.NoFuelInStock: return Loc.T("No fuel tank");
                default:
                    return Loc.F("Buy {0} ({1})", ResourceUnits.Format(ResourceType.Fuel, packMilliliters).Replace(".0 L", " L"),
                        "$" + packPrice.ToString("N0", Invariant));
            }
        }
    }
}
