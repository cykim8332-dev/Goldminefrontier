using GoldMineFrontier.Construction;
using GoldMineFrontier.Core;
using GoldMineFrontier.Data;

namespace GoldMineFrontier.UI
{
    /// <summary>Texts of the build menu, the building preview (STEP 092) and the building window (STEP 096). (건설 메뉴·미리보기 글자)</summary>
    public static class BuildFormat
    {
        public static string InfoText(BuildingDefinition card) =>
            Loc.F("Cost {0}", Money.Format(card.BuildCost)) + "\n"
            + Loc.F("Size {0} x {1} cells", card.FootprintCells.x, card.FootprintCells.y) + "\n"
            + Loc.F("Upkeep {0} / day", Money.Format(card.OperatingCostPerDay));

        public const string ChooseText = "Place";

        /// <summary>The Build button: "Build $4,000" (STEP 094).</summary>
        public static string BuildButtonText(BuildingDefinition card) => card != null ? Loc.F("Build {0}", Money.Format(card.BuildCost)) : Loc.T("Build");

        /// <summary>The notice after building: "Built Basic Gold Plant (-$4,000)".</summary>
        public static string BuiltText(BuildingBuiltEvent e) => Loc.F("Built {0} (-{1})", Loc.T(e.DisplayName), Money.Format(e.Cost));

        // ---------- Moving and demolishing (STEP 096) ----------

        /// <summary>The preview's confirm button while moving a building.</summary>
        public const string MoveButtonText = "Move here";

        public const string MoveText = "Move";
        public const string KeepText = "Keep";
        public const string ConfirmDemolishButtonText = "Demolish";

        /// <summary>The demolish button: "Demolish +$2,000".</summary>
        public static string DemolishButtonText(long refund) => Loc.F("Demolish +{0}", Money.Format(refund));

        /// <summary>The question before demolishing: "Demolish Basic Gold Plant? +$2,000 back".</summary>
        public static string ConfirmDemolishText(string displayName, long refund) => Loc.F("Demolish {0}? +{1} back", Loc.T(displayName), Money.Format(refund));

        /// <summary>The notice after moving: "Moved Basic Gold Plant".</summary>
        public static string MovedText(BuildingMovedEvent e) => Loc.F("Moved {0}", Loc.T(e.DisplayName));

        /// <summary>The notice after demolishing: "Demolished Basic Gold Plant (+$2,000)".</summary>
        public static string DemolishedText(BuildingDemolishedEvent e) => Loc.F("Demolished {0} (+{1})", Loc.T(e.DisplayName), Money.Format(e.Refund));

        /// <summary>The building window's line: what may be done with it.</summary>
        public static string ChangeText(BuildingChangeResult canMove, BuildingChangeResult canDemolish)
        {
            if (canMove != BuildingChangeResult.Success)
            {
                return ChangeReasonText(canMove);
            }
            return canDemolish == BuildingChangeResult.Success ? Loc.T("can be moved or demolished") : ChangeReasonText(canDemolish);
        }

        /// <summary>A refused move or demolish in words.</summary>
        public static string ChangeReasonText(BuildingChangeResult result)
        {
            switch (result)
            {
                case BuildingChangeResult.Success: return Loc.T("done");
                case BuildingChangeResult.StartingBuilding: return Loc.T("starting buildings can't be moved");
                case BuildingChangeResult.HasStock: return Loc.T("empty it first");
                case BuildingChangeResult.NotFound: return Loc.T("already gone");
                case BuildingChangeResult.NotAllowed: return Loc.T("cannot be placed there");
                default: return Loc.T("cannot be changed now");
            }
        }

        /// <summary>One line under the preview: green "can be placed" or what is in the way.</summary>
        public static string StatusText(BuildPreview preview)
        {
            return Loc.T(preview.Card.DisplayName) + ": " + ReasonText(preview.Check);
        }

        /// <summary>The placement check in words (STEP 093).</summary>
        public static string ReasonText(PlacementCheck check)
        {
            switch (check.Result)
            {
                case PlacementResult.Ok: return Loc.T("can be placed here");
                case PlacementResult.OutOfBounds:
                case PlacementResult.Blocked: return BlockerText(check.Blocker.Use);
                case PlacementResult.Occupied: return Loc.T("someone is in the way");
                case PlacementResult.EntranceBlocked: return Loc.T("the entrance is blocked");
                case PlacementResult.NoRoadAccess: return Loc.T("no way to the road");
                case PlacementResult.BlocksEntrance:
                    return Loc.F("blocks the way to {0}", Loc.T(check.BlockedBuilding != null ? check.BlockedBuilding.Card.DisplayName : "a building"));
                case PlacementResult.NotEnoughMoney: return Loc.F("not enough money ({0} more)", Money.Format(check.Shortfall));
                default: return Loc.T("cannot be placed now");
            }
        }

        public static string BlockerText(CellUse use)
        {
            switch (use)
            {
                case CellUse.OutOfBounds: return Loc.T("outside the mine");
                case CellUse.Building: return Loc.T("a building is in the way");
                case CellUse.Vein: return Loc.T("an ore vein is in the way");
                case CellUse.VeinWork: return Loc.T("too close to a vein's work spots");
                case CellUse.Road: return Loc.T("the truck road is in the way");
                case CellUse.Parking: return Loc.T("a parking spot is in the way");
                case CellUse.TransportSpot: return Loc.T("a loading spot is in the way");
                case CellUse.TestSpace: return Loc.T("the test space is in the way");
                default: return Loc.T("something is in the way");
            }
        }
    }
}
