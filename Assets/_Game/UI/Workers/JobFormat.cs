using GoldMineFrontier.Core;
using GoldMineFrontier.Workers;

namespace GoldMineFrontier.UI
{
    /// <summary>
    /// English texts for vein jobs (STEP 064): the miners on a vein in its info window, and the miner picker of "Assign".
    /// (광맥 작업 배정 글자: 광맥 창 광부 줄, 광부 고르기 창)
    /// </summary>
    public static class JobFormat
    {
        public const string AssignButton = "Assign";
        public const string EmptySpot = "Free spot";
        public const string NoMiners = "No miners hired yet.\nHire some with the Hire button.";

        /// <summary>Picker title: "Assign to Test Vein A".</summary>
        public static string PickerTitle(string veinName) => Loc.F("Assign to {0}", string.IsNullOrEmpty(veinName) ? Loc.T("vein") : Loc.T(veinName));

        /// <summary>A miner's rate at a vein (STEP 065): "0.45 t/h" (rounded down like other ore amounts).</summary>
        public static string RateText(long kilogramsPerHour) => ResourceUnits.Format(ResourceType.RawOre, kilogramsPerHour < 0 ? 0 : kilogramsPerHour) + "/h";

        /// <summary>
        /// Second line of a miner in the picker: its status when it can be picked, otherwise why not
        /// (On Test Vein B / Unpaid / Busy).
        /// </summary>
        public static string PickNote(AssignResult check, MinerActivity activity, string currentVeinName)
        {
            switch (check)
            {
                case AssignResult.Success: return CrewFormat.ActivityText(activity);
                case AssignResult.AlreadyAssigned: return Loc.F("On {0}", string.IsNullOrEmpty(currentVeinName) ? Loc.T("a vein") : Loc.T(currentVeinName));
                case AssignResult.Unpaid: return Loc.T(CrewFormat.UnpaidMark);
                case AssignResult.Busy: return Loc.F("Busy ({0})", CrewFormat.ActivityText(activity));
                case AssignResult.VeinFull: return Loc.T("Vein full");
                case AssignResult.VeinDepleted: return Loc.T("Vein depleted");
                default: return "-";
            }
        }

        /// <summary>Message after tapping a miner in the picker.</summary>
        public static string ResultText(AssignResult result, string name, string veinName)
        {
            switch (result)
            {
                case AssignResult.Success: return Loc.F("{0} is heading to {1}.", name, Loc.T(veinName));
                case AssignResult.AlreadyAssigned: return Loc.F("{0} already works a vein.", name);
                case AssignResult.VeinFull: return Loc.F("{0} has no free work spot.", Loc.T(veinName));
                case AssignResult.VeinDepleted: return Loc.F("{0} has no ore left.", Loc.T(veinName));
                case AssignResult.Unpaid: return Loc.F("{0} is owed wages and will not work.", name);
                case AssignResult.Busy: return Loc.F("{0} is busy. Try again in a moment.", name);
                default: return Loc.F("Could not assign {0} ({1}).", name, result);
            }
        }
    }
}
