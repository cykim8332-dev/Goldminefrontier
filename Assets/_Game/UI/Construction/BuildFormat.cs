using GoldMineFrontier.Construction;
using GoldMineFrontier.Core;
using GoldMineFrontier.Data;

namespace GoldMineFrontier.UI
{
    /// <summary>Texts of the build menu and the building preview (STEP 092). (건설 메뉴·미리보기 글자)</summary>
    public static class BuildFormat
    {
        public static string InfoText(BuildingDefinition card) =>
            "Cost " + Money.Format(card.BuildCost) + "\n"
            + "Size " + card.FootprintCells.x + " x " + card.FootprintCells.y + " cells\n"
            + "Upkeep " + Money.Format(card.OperatingCostPerDay) + " / day";

        public const string ChooseText = "Place";

        /// <summary>The Build button: "Build $4,000" (STEP 094).</summary>
        public static string BuildButtonText(BuildingDefinition card) => card != null ? "Build " + Money.Format(card.BuildCost) : "Build";

        /// <summary>The notice after building: "Built Basic Gold Plant (-$4,000)".</summary>
        public static string BuiltText(BuildingBuiltEvent e) => "Built " + e.DisplayName + " (-" + Money.Format(e.Cost) + ")";

        /// <summary>One line under the preview: green "can be placed" or what is in the way.</summary>
        public static string StatusText(BuildPreview preview)
        {
            return preview.Card.DisplayName + ": " + ReasonText(preview.Check);
        }

        /// <summary>The placement check in words (STEP 093).</summary>
        public static string ReasonText(PlacementCheck check)
        {
            switch (check.Result)
            {
                case PlacementResult.Ok: return "can be placed here";
                case PlacementResult.OutOfBounds:
                case PlacementResult.Blocked: return BlockerText(check.Blocker.Use);
                case PlacementResult.Occupied: return "someone is in the way";
                case PlacementResult.EntranceBlocked: return "the entrance is blocked";
                case PlacementResult.NoRoadAccess: return "no way to the road";
                case PlacementResult.BlocksEntrance:
                    return "blocks the way to " + (check.BlockedBuilding != null ? check.BlockedBuilding.Card.DisplayName : "a building");
                case PlacementResult.NotEnoughMoney: return "not enough money (" + Money.Format(check.Shortfall) + " more)";
                default: return "cannot be placed now";
            }
        }

        public static string BlockerText(CellUse use)
        {
            switch (use)
            {
                case CellUse.OutOfBounds: return "outside the mine";
                case CellUse.Building: return "a building is in the way";
                case CellUse.Vein: return "an ore vein is in the way";
                case CellUse.VeinWork: return "too close to a vein's work spots";
                case CellUse.Road: return "the truck road is in the way";
                case CellUse.Parking: return "a parking spot is in the way";
                case CellUse.TransportSpot: return "a loading spot is in the way";
                case CellUse.TestSpace: return "the test space is in the way";
                default: return "something is in the way";
            }
        }
    }
}
