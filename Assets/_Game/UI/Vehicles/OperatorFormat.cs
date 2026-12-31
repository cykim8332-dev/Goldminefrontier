using System.Globalization;
using GoldMineFrontier.Workers;

namespace GoldMineFrontier.UI
{
    /// <summary>
    /// Texts of the machine operator (STEP 072): the Operator line of the vein window and the miner picker in operator mode.
    /// English by default (GAME_DESIGN).
    /// (장비 운전원 글자: 광맥 창 운전원 줄, 운전원 고르기 창)
    /// </summary>
    public static class OperatorFormat
    {
        private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

        public const string Label = "Operator";
        public const string None = "None";
        public const string NoMachine = "-";
        public const string Pick = "Pick";
        public const string Change = "Change";
        public const string Release = "X";

        /// <summary>The operator line: "Kim Dae-ho · Driving" / "· Walking" (on the way to the machine) / "· Resting".</summary>
        public static string SeatText(string name, bool aboard, MinerActivity activity)
        {
            string state = Loc.T(!aboard ? "Walking" : activity == MinerActivity.Resting ? "Resting" : "Driving");
            return (string.IsNullOrEmpty(name) ? "?" : name) + " · " + state;
        }

        /// <summary>Picker title: "Operator for Basic Excavator".</summary>
        public static string PickerTitle(string modelName) => Loc.F("Operator for {0}", string.IsNullOrEmpty(modelName) ? Loc.T("the machine") : Loc.T(modelName));

        /// <summary>How well a miner would drive the machine: "TEC 45 · 104%".</summary>
        public static string EfficiencyText(int technique, int permille) =>
            Loc.T("TEC") + " " + technique.ToString(Invariant) + " · " + (permille < 0 ? 0 : permille / 10).ToString(Invariant) + "%";

        /// <summary>Second line of a miner in the operator picker: its status when it can be picked, otherwise why not.</summary>
        public static string PickNote(OperatorResult check, MinerActivity activity, string currentVeinName)
        {
            switch (check)
            {
                case OperatorResult.Success: return CrewFormat.ActivityText(activity);
                case OperatorResult.HasVeinJob: return Loc.F("On {0}", string.IsNullOrEmpty(currentVeinName) ? Loc.T("a vein") : Loc.T(currentVeinName));
                case OperatorResult.AlreadyDriving: return Loc.T("Drives another machine");
                case OperatorResult.Unpaid: return Loc.T(CrewFormat.UnpaidMark);
                case OperatorResult.Busy: return Loc.F("Busy ({0})", CrewFormat.ActivityText(activity));
                default: return "-";
            }
        }

        /// <summary>Message after tapping a miner in the operator picker (a refusal; success closes the picker).</summary>
        public static string ResultText(OperatorResult result, string name, string modelName)
        {
            switch (result)
            {
                case OperatorResult.Success: return Loc.F("{0} is walking to the {1}.", name, Loc.T(modelName));
                case OperatorResult.HasVeinJob: return Loc.F("{0} works a vein. Release the vein job first.", name);
                case OperatorResult.AlreadyDriving: return Loc.F("{0} already drives another machine.", name);
                case OperatorResult.Unpaid: return Loc.F("{0} is owed wages and will not work.", name);
                case OperatorResult.Busy: return Loc.F("{0} is busy. Try again in a moment.", name);
                default: return Loc.F("Could not pick {0} ({1}).", name, result);
            }
        }
    }
}
