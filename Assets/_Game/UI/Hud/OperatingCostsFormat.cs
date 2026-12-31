using GoldMineFrontier.Core;
using GoldMineFrontier.Economy;

namespace GoldMineFrontier.UI
{
    /// <summary>Texts of the midnight operating cost notice (STEP 087). English by default (GAME_DESIGN). (운영비 알림 글자)</summary>
    public static class OperatingCostsFormat
    {
        /// <summary>"Daily costs: -$135 (equipment $70, buildings $45, power $20)", plus " · Owed $40" when not everything could be
        /// paid. Null when nothing was billed or owed.</summary>
        public static string Notice(OperatingCostsPaidEvent e)
        {
            if (e.Total <= 0 && e.Owed <= 0)
            {
                return null;
            }
            string text = Loc.F("Daily costs: -{0} (equipment {1}, buildings {2}, power {3})", Money.Format(e.Total), Money.Format(e.Equipment),
                Money.Format(e.Building), Money.Format(e.Power));
            return e.Owed > 0 ? text + " · " + Loc.F("Owed {0}", Money.Format(e.Owed)) : text;
        }
    }
}
