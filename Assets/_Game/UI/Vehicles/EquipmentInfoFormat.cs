using System;
using System.Globalization;
using GoldMineFrontier.Core;
using GoldMineFrontier.Data;
using GoldMineFrontier.Vehicles;
using GoldMineFrontier.Workers;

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
        public static string KindText(EquipmentCategory category) => Loc.T(category == EquipmentCategory.DumpTruck ? "Dump truck" : "Excavator");

        /// <summary>"Parked", "Moving", "Working", "Out of fuel", "Broken".</summary>
        public static string StateText(EquipmentWorkState state)
        {
            switch (state)
            {
                case EquipmentWorkState.OutOfFuel: return Loc.T("Out of fuel");
                default: return Loc.T(state.ToString());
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
        public static string WorkText(string veinName) => string.IsNullOrEmpty(veinName) ? Loc.T(None) : Loc.T(veinName);

        public const string TestDrive = "Test Drive";
        public const string StopDrive = "Stop";
        public const string NeedsOperator = "Needs operator";

        /// <summary>STEP 074: status while test driving — "Test drive 2 / 4" (the point it heads for), or "Needs operator".</summary>
        public static string DriveStatus(bool hasDriver, int pointIndex, int pointCount) =>
            !hasDriver ? Loc.T(NeedsOperator)
                : Loc.F("Test drive {0} / {1}", Math.Min(pointIndex + 1, pointCount), pointCount);

        /// <summary>STEP 077: "Waiting for Loading spot (2nd)" in line, or "At Loading spot" while standing there.</summary>
        public static string SpotStatus(string spotName, int place, bool atSpot) =>
            atSpot ? Loc.F("At {0}", Loc.T(spotName)) : Loc.F("Waiting for {0} ({1})", Loc.T(spotName), Ordinal(place));

        /// <summary>STEP 078: "Loading 4.00 / 10.00 t" while a truck is loaded at the loading spot.</summary>
        public static string LoadingStatus(long kilograms, long capacityKilograms) => Loc.F("Loading {0}", LoadText(kilograms, capacityKilograms));

        /// <summary>STEP 079: "Unloading 6.00 / 10.00 t" while a truck is unloaded into the crusher hopper (what is still aboard).</summary>
        public static string UnloadingStatus(long kilograms, long capacityKilograms) => Loc.F("Unloading {0}", LoadText(kilograms, capacityKilograms));

        /// <summary>STEP 079: the truck waits at the unloading spot because the crusher hopper is full.</summary>
        public const string HopperFull = "Waiting: Crusher hopper full";

        /// <summary>STEP 081: the truck stands still for a machine close ahead (yellow).</summary>
        public const string VehicleAhead = "Waiting: vehicle ahead";

        /// <summary>STEP 081: the truck gave up a jammed drive and drives home (red).</summary>
        public const string StuckRecovering = "Stuck, recovering";

        /// <summary>STEP 080: the truck window's switch — "Auto haul: On" / "Auto haul: Off".</summary>
        public static string AutoHaulText(bool on) => Loc.T(on ? "Auto haul: On" : "Auto haul: Off");

        /// <summary>STEP 080: the Auto haul switch did not change (no logistics system, or not a truck).</summary>
        public const string AutoHaulProblem = "This truck cannot haul here.";

        /// <summary>
        /// STEP 080: the status line of a truck on auto haul (null for Off and for the states the window already words: loading, unloading,
        /// broken, out of fuel).
        /// </summary>
        public static string HaulText(HaulState state)
        {
            switch (state)
            {
                case HaulState.WaitingForWork: return Loc.T("Waiting for work");
                case HaulState.ToLoading: return Loc.T("To Loading spot");
                case HaulState.ToUnloading: return Loc.T("To Unloading spot");
                case HaulState.Returning: return Loc.T("Returning");
                case HaulState.Cancelled: return Loc.T("Job cancelled, returning");
                default: return null;
            }
        }

        /// <summary>"1st", "2nd", "3rd", "4th", "11th", "21st".</summary>
        public static string Ordinal(int n)
        {
            int lastTwo = Math.Abs(n) % 100;
            int last = Math.Abs(n) % 10;
            if (Loc.Translating)
            {
                return n.ToString(Invariant) + "번째"; // STEP 126-B: Korean has one ending for every number
            }
            string suffix = lastTwo >= 11 && lastTwo <= 13 ? "th" : last == 1 ? "st" : last == 2 ? "nd" : last == 3 ? "rd" : "th";
            return n.ToString(Invariant) + suffix;
        }

        /// <summary>STEP 074: why a test drive cannot start or stopped early (null when there is nothing to say).</summary>
        public static string DriveProblemText(TestDriveResult result)
        {
            switch (result)
            {
                case TestDriveResult.Success: return null;
                case TestDriveResult.NoRoute: return Loc.T("There is no test route in this mine.");
                case TestDriveResult.Unavailable: return Loc.T("The truck cannot drive now (broken or out of fuel).");
                case TestDriveResult.AlreadyDriving: return Loc.T("Already on a test drive.");
                default: return Loc.F("Cannot test drive ({0}).", result);
            }
        }

        public const string Refuel = "Refuel";
        public const string TankFull = "Tank full";
        public const string FuelTankEmpty = "Fuel tank empty";
        public const string Repair = "Repair";

        /// <summary>STEP 075: the Refuel button — "Refuel", "Tank full" or "Fuel tank empty".</summary>
        public static string RefuelText(ServiceResult check)
        {
            switch (check)
            {
                case ServiceResult.TankFull: return Loc.T(TankFull);
                case ServiceResult.NoFuelInStock: return Loc.T(FuelTankEmpty);
                default: return Loc.T(Refuel);
            }
        }

        /// <summary>STEP 075: the Repair button — "Repair $300", or "Repair" when nothing is worn.</summary>
        public static string RepairText(long cost) => cost > 0 ? Loc.F("Repair {0}", "$" + cost.ToString("N0", Invariant)) : Loc.T(Repair);

        /// <summary>STEP 075: durability below the breakdown line — "25 / 100 Worn".</summary>
        public static string WornText(int durability, int max) => Loc.F("{0} Worn", DurabilityText(durability, max));

        /// <summary>STEP 075: why a refuel, repair or fuel purchase did not happen (null on success).</summary>
        public static string ServiceProblemText(ServiceResult result)
        {
            switch (result)
            {
                case ServiceResult.Success: return null;
                case ServiceResult.NotStopped: return Loc.T("Stop the machine first.");
                case ServiceResult.TankFull: return Loc.T("The tank is full.");
                case ServiceResult.NoFuelInStock: return Loc.T("The fuel tank is empty. Buy fuel at the fuel tank.");
                case ServiceResult.NotDamaged: return Loc.T("Nothing to repair.");
                case ServiceResult.InsufficientFunds: return Loc.T("Not enough money.");
                default: return Loc.F("Could not do it ({0}).", result);
            }
        }

        /// <summary>"100 / 100".</summary>
        public static string DurabilityText(int durability, int max) =>
            (durability < 0 ? 0 : durability).ToString(Invariant) + " / " + (max < 0 ? 0 : max).ToString(Invariant);

        /// <summary>STEP 122-B (developer decision): the fuel bar turns yellow below half a tank and red below a fifth.</summary>
        public const float FuelYellowBelow = 0.5f;
        public const float FuelRedBelow = 0.2f;

        /// <summary>A part of a whole as a bar fraction (0..1); 0 when there is no whole.</summary>
        public static float Fill(long part, long whole) => whole <= 0 ? 0f : UnityEngine.Mathf.Clamp01(part / (float)whole);

        /// <summary>Fuel bar colour: green from half a tank, yellow below, red below a fifth.</summary>
        public static UiColorRole FuelColor(float fraction)
        {
            if (fraction < FuelRedBelow)
            {
                return UiColorRole.Danger;
            }
            return fraction < FuelYellowBelow ? UiColorRole.Gold : UiColorRole.Money;
        }

        /// <summary>
        /// Durability bar colour (STEP 122-B, from the game's rules): red below the breakdown line (<see cref="ServiceRules.BreakdownBelowDurability"/>,
        /// breakdowns can happen), yellow below twice that line, green above.
        /// </summary>
        public static UiColorRole DurabilityColor(int durability, int breakdownBelow)
        {
            if (durability < breakdownBelow)
            {
                return UiColorRole.Danger;
            }
            return durability < breakdownBelow * 2 ? UiColorRole.Gold : UiColorRole.Money;
        }
    }
}
