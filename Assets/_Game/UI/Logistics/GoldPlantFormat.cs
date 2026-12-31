using GoldMineFrontier.Core;
using GoldMineFrontier.Processing;

namespace GoldMineFrontier.UI
{
    /// <summary>Texts of the gold plant window (STEP 084). English by default (GAME_DESIGN). (금 가공 시설 창 글자)</summary>
    public static class GoldPlantFormat
    {
        public const string Title = "Gold Plant";
        public const string NoOre = "Waiting: no crushed ore";
        public const string VaultFull = "Stopped: vault full";
        public const string Off = "Off";

        /// <summary>"Processing 1.00 t/min", "Waiting: no crushed ore", "Stopped: vault full", "Off".</summary>
        public static string StateText(GoldPlantState state, long kilogramsPerMinute)
        {
            switch (state)
            {
                case GoldPlantState.Processing: return Loc.F("Processing {0}/min", ResourceUnits.Format(ResourceType.CrushedOre, kilogramsPerMinute));
                case GoldPlantState.NoOre: return Loc.T(NoOre);
                case GoldPlantState.VaultFull: return Loc.T(VaultFull);
                default: return Loc.T(Off);
            }
        }

        /// <summary>Feed row value "9.00 t" — crushed ore waiting in the crusher output.</summary>
        public static string FeedText(long kilograms) =>
            ResourceUnits.Format(ResourceType.CrushedOre, kilograms < 0 ? 0 : kilograms);

        /// <summary>Recovery row value "85%" (one decimal when needed: "85.5%").</summary>
        public static string RecoveryText(int permille) =>
            (permille % 10 == 0 ? (permille / 10).ToString() : (permille / 10f).ToString("0.0")) + "%";

        /// <summary>Gold made row value "76.50 g".</summary>
        public static string MadeText(long milligrams) =>
            ResourceUnits.Format(ResourceType.Gold, milligrams < 0 ? 0 : milligrams);

        /// <summary>"Plant: On" / "Plant: Off".</summary>
        public static string SwitchText(bool on) => Loc.T(on ? "Plant: On" : "Plant: Off");
    }
}
