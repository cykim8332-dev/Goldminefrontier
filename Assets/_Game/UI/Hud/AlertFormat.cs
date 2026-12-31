namespace GoldMineFrontier.UI
{
    /// <summary>Texts of the production alerts (STEP 122-B). (생산 알림 글자)</summary>
    public static class AlertFormat
    {
        /// <summary>The mark on the Stats button.</summary>
        public const string Mark = "!";

        /// <summary>"Excavator is out of fuel — tap to refuel".</summary>
        public static string OutOfFuel(string machineName) => Loc.F("{0} is out of fuel — tap to refuel", Loc.T(machineName));
    }
}
