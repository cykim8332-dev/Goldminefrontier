using GoldMineFrontier.Core;
using GoldMineFrontier.Raid;

namespace GoldMineFrontier.UI
{
    /// <summary>Texts of thief raids (STEP 104~106). (도둑 습격 알림 글자)</summary>
    public static class RaidFormat
    {
        /// <summary>"Thief stole 50.00 g!".</summary>
        public static string StoleText(long milligrams) => "Thief stole " + ResourceUnits.Format(ResourceType.Gold, milligrams) + "!";

        /// <summary>"Recovered 50.00 g!".</summary>
        public static string RecoveredText(long milligrams) => "Recovered " + ResourceUnits.Format(ResourceType.Gold, milligrams) + "!";

        /// <summary>"Thief escaped with 50.00 g!".</summary>
        public static string LostText(long milligrams) => "Thief escaped with " + ResourceUnits.Format(ResourceType.Gold, milligrams) + "!";

        public const string ResultTitle = "Raid over";
        public const string NotBrokenText = "Door is fine";
        public const string NotEnoughMoneyText = "Not enough money";
        public const string NoEconomyText = "Can't repair now";

        /// <summary>"east".</summary>
        public static string SideName(RaidSide side)
        {
            switch (side)
            {
                case RaidSide.North: return "north";
                case RaidSide.East: return "east";
                case RaidSide.South: return "south";
                default: return "west";
            }
        }

        /// <summary>"Raid incoming from the east!".</summary>
        public static string WarningText(RaidSide side) => "Raid incoming from the " + SideName(side) + "!";

        /// <summary>"Raid! Thieves from the east".</summary>
        public static string ActiveText(RaidSide side) => "Raid! Thieves from the " + SideName(side);

        /// <summary>The banner line for a raid state, or "" when nothing shows.</summary>
        public static string BannerText(RaidState state, RaidSide side)
        {
            switch (state)
            {
                case RaidState.Warning: return WarningText(side);
                case RaidState.Arriving:
                case RaidState.Active: return ActiveText(side);
                default: return "";
            }
        }

        /// <summary>"Thieves: 3 (2 caught, 1 got away)".</summary>
        public static string ThievesLine(RaidSummary s) => "Thieves: " + s.Thieves + " (" + s.Caught + " caught, " + s.Escaped + " got away)";

        public static string StolenLine(RaidSummary s) => "Stolen: " + ResourceUnits.Format(ResourceType.Gold, s.Stolen);

        public static string RecoveredLine(RaidSummary s) => "Recovered: " + ResourceUnits.Format(ResourceType.Gold, s.Recovered);

        public static string LostLine(RaidSummary s) => "Lost: " + ResourceUnits.Format(ResourceType.Gold, s.Lost);

        /// <summary>The whole result text, one line each.</summary>
        public static string ResultBody(RaidSummary s) => ThievesLine(s) + "\n" + StolenLine(s) + "\n" + RecoveredLine(s) + "\n" + LostLine(s);

        /// <summary>
        /// STEP 123-B: the same result with the numbers coloured — caught and recovered in the good colour, got away, stolen and
        /// lost in the bad one; a zero stays plain. Colours are "#RRGGBB".
        /// </summary>
        public static string ResultBody(RaidSummary s, string good, string bad) =>
            "Thieves: " + s.Thieves + " (" + Tint(s.Caught + " caught", s.Caught > 0, good) + ", "
            + Tint(s.Escaped + " got away", s.Escaped > 0, bad) + ")\n"
            + "Stolen: " + Tint(ResourceUnits.Format(ResourceType.Gold, s.Stolen), s.Stolen > 0, bad) + "\n"
            + "Recovered: " + Tint(ResourceUnits.Format(ResourceType.Gold, s.Recovered), s.Recovered > 0, good) + "\n"
            + "Lost: " + Tint(ResourceUnits.Format(ResourceType.Gold, s.Lost), s.Lost > 0, bad);

        private static string Tint(string text, bool on, string color) =>
            on && !string.IsNullOrEmpty(color) ? "<color=" + color + ">" + text + "</color>" : text;

        /// <summary>"Door broken: thieves steal in 5 min" / "Door: thieves need 15 min".</summary>
        public static string DoorText(bool broken, int stealMinutes) =>
            broken ? "Door broken: thieves steal in " + stealMinutes + " min" : "Door: thieves need " + stealMinutes + " min";

        /// <summary>"Repair $200", or why it cannot.</summary>
        public static string RepairText(VaultRepairResult check, long cost)
        {
            switch (check)
            {
                case VaultRepairResult.Success: return "Repair " + Money.Format(cost);
                case VaultRepairResult.NotBroken: return NotBrokenText;
                case VaultRepairResult.NotEnoughMoney: return NotEnoughMoneyText;
                default: return NoEconomyText;
            }
        }
    }
}
