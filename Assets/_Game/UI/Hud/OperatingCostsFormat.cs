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
            string text = "Daily costs: -" + Money.Format(e.Total) + " (equipment " + Money.Format(e.Equipment) + ", buildings "
                + Money.Format(e.Building) + ", power " + Money.Format(e.Power) + ")";
            return e.Owed > 0 ? text + " · Owed " + Money.Format(e.Owed) : text;
        }
    }
}
