using GoldMineFrontier.Core;
using GoldMineFrontier.Raid;

namespace GoldMineFrontier.UI
{
    /// <summary>Texts of thief raids (STEP 104~106). (도둑 습격 알림 글자)</summary>
    public static class RaidFormat
    {
        /// <summary>"Thief stole 50.00 g!".</summary>
        public static string StoleText(long milligrams) => Loc.F("Thief stole {0}!", ResourceUnits.Format(ResourceType.Gold, milligrams));

        /// <summary>"Recovered 50.00 g!".</summary>
        public static string RecoveredText(long milligrams) => Loc.F("Recovered {0}!", ResourceUnits.Format(ResourceType.Gold, milligrams));

        /// <summary>"Thief escaped with 50.00 g!".</summary>
        public static string LostText(long milligrams) => Loc.F("Thief escaped with {0}!", ResourceUnits.Format(ResourceType.Gold, milligrams));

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
        public static string WarningText(RaidSide side) => Loc.F("Raid incoming from the {0}!", Loc.T(SideName(side)));

        /// <summary>"Raid! Thieves from the east".</summary>
        public static string ActiveText(RaidSide side) => Loc.F("Raid! Thieves from the {0}", Loc.T(SideName(side)));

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
        public static string ThievesLine(RaidSummary s) => Loc.F("Thieves: {0} ({1} caught, {2} got away)", s.Thieves, s.Caught, s.Escaped);

        public static string StolenLine(RaidSummary s) => Loc.F("Stolen: {0}", ResourceUnits.Format(ResourceType.Gold, s.Stolen));

        public static string RecoveredLine(RaidSummary s) => Loc.F("Recovered: {0}", ResourceUnits.Format(ResourceType.Gold, s.Recovered));

        public static string LostLine(RaidSummary s) => Loc.F("Lost: {0}", ResourceUnits.Format(ResourceType.Gold, s.Lost));

        /// <summary>The whole result text, one line each.</summary>
        public static string ResultBody(RaidSummary s) => ThievesLine(s) + "\n" + StolenLine(s) + "\n" + RecoveredLine(s) + "\n" + LostLine(s);

        /// <summary>
        /// STEP 123-B: the same result with the numbers coloured — caught and recovered in the good colour, got away, stolen and
        /// lost in the bad one; a zero stays plain. Colours are "#RRGGBB".
        /// </summary>
        public static string ResultBody(RaidSummary s, string good, string bad) =>
            Loc.F("Thieves: {0} ({1}, {2})", s.Thieves, Tint(Loc.F("{0} caught", s.Caught), s.Caught > 0, good), Tint(Loc.F("{0} got away", s.Escaped), s.Escaped > 0, bad)) + "\n"
            + Loc.F("Stolen: {0}", Tint(ResourceUnits.Format(ResourceType.Gold, s.Stolen), s.Stolen > 0, bad)) + "\n"
            + Loc.F("Recovered: {0}", Tint(ResourceUnits.Format(ResourceType.Gold, s.Recovered), s.Recovered > 0, good)) + "\n"
            + Loc.F("Lost: {0}", Tint(ResourceUnits.Format(ResourceType.Gold, s.Lost), s.Lost > 0, bad));

        private static string Tint(string text, bool on, string color) =>
            on && !string.IsNullOrEmpty(color) ? "<color=" + color + ">" + text + "</color>" : text;

        /// <summary>"Door broken: thieves steal in 5 min" / "Door: thieves need 15 min".</summary>
        public static string DoorText(bool broken, int stealMinutes) =>
            broken ? Loc.F("Door broken: thieves steal in {0} min", stealMinutes) : Loc.F("Door: thieves need {0} min", stealMinutes);

        /// <summary>"Repair $200", or why it cannot.</summary>
        public static string RepairText(VaultRepairResult check, long cost)
        {
            switch (check)
            {
                case VaultRepairResult.Success: return Loc.F("Repair {0}", Money.Format(cost));
                case VaultRepairResult.NotBroken: return Loc.T(NotBrokenText);
                case VaultRepairResult.NotEnoughMoney: return Loc.T(NotEnoughMoneyText);
                default: return Loc.T(NoEconomyText);
            }
        }
    }
}
