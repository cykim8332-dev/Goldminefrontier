using GoldMineFrontier.Core;
using GoldMineFrontier.Workers;

namespace GoldMineFrontier.UI
{
    /// <summary>Texts of the guard post window and the guard notices (STEP 100). (경비 초소 창·경비원 알림 글자)</summary>
    public static class GuardFormat
    {
        public const string Title = "Guard Post";
        public const string FireText = "Fire";
        public const string KeepText = "Keep";
        public const string UnpaidText = "Unpaid";

        /// <summary>"Guards 1 / 4".</summary>
        public static string CountText(int count, int max) => "Guards " + count + " / " + max;

        public const string ZoneLabel = "Zone";
        public const string WageLabel = "Wage";

        /// <summary>The zone row's value: "15 m around the post".</summary>
        public static string ZoneText(float radius) => radius.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + " m around the post";

        /// <summary>The wage row's value: "$120 / day each".</summary>
        public static string WageText(long dailyWage) => Money.Format(dailyWage) + " / day each";

        /// <summary>The hire button: "Hire guard $500", or why it is locked.</summary>
        public static string HireText(GuardResult check, GuardRules rules)
        {
            switch (check)
            {
                case GuardResult.Full:
                    return "All " + rules.MaxGuards + " places taken";
                case GuardResult.NotEnoughMoney:
                    return "Need " + Money.Format(rules.HireCost);
                default:
                    return "Hire guard " + Money.Format(rules.HireCost);
            }
        }

        /// <summary>A guard row's second part: "100/100 · Patrolling" (STEP 101: what the guard is doing), or "Unpaid".</summary>
        public static string RowInfo(int health, int maxHealth, GuardMode mode, bool unpaid) =>
            health + "/" + maxHealth + " · " + (unpaid ? UnpaidText : mode.ToString());

        /// <summary>The development-only practice thief button.</summary>
        public const string DevThiefText = "Dev";

        /// <summary>"Fire Gus Brooks?".</summary>
        public static string ConfirmFireText(string name) => "Fire " + name + "?";

        /// <summary>"Hired guard Gus Brooks (-$500)".</summary>
        public static string HiredText(string name, long cost) => "Hired guard " + name + " (-" + Money.Format(cost) + ")";

        /// <summary>"Fired guard Gus Brooks".</summary>
        public static string FiredText(string name) => "Fired guard " + name;
    }
}
