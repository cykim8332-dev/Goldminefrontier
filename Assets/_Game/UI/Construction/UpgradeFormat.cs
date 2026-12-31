using GoldMineFrontier.Core;

namespace GoldMineFrontier.UI
{
    /// <summary>Texts of the upgrade rows and notices (STEP 097). (업그레이드 줄·알림 글자)</summary>
    public static class UpgradeFormat
    {
        public const string RowLabel = "Upgrades";
        public const string MaxText = "Max level";
        public const string NoneText = "No upgrades";
        public const string NotWorkingText = "Not working yet";

        /// <summary>"1 / 3 (+50% space)", or "0 / 3" at level 0, or "-" when it has no upgrades.</summary>
        public static string LevelText(int level, int max, int bonusPercent, string what)
        {
            if (max <= 0)
            {
                return "-";
            }
            string text = level + " / " + max;
            return level > 0 && bonusPercent > 0 ? text + " (" + Loc.F("+{0}% {1}", bonusPercent, what) + ")" : text;
        }

        /// <summary>
        /// A building's level with both bonuses: "1 / 3 (+50% space, +25% speed)", only the ones above 0,
        /// or "0 / 3" at level 0, or "-" when it has no upgrades.
        /// </summary>
        public static string LevelText(int level, int max, int spacePercent, int speedPercent)
        {
            if (max <= 0)
            {
                return "-";
            }
            string text = level + " / " + max;
            if (level <= 0)
            {
                return text;
            }
            string bonus = spacePercent > 0 ? Loc.F("+{0}% space", spacePercent) : "";
            if (speedPercent > 0)
            {
                bonus += (bonus.Length > 0 ? ", " : "") + Loc.F("+{0}% speed", speedPercent);
            }
            return bonus.Length > 0 ? text + " (" + bonus + ")" : text;
        }

        /// <summary>The upgrade button: "Upgrade $2,000".</summary>
        public static string ButtonText(long cost) => Loc.F("Upgrade {0}", Money.Format(cost));

        /// <summary>The notice: "Upgraded Basic Gold Vault to level 2 (-$2,000)".</summary>
        public static string UpgradedText(string displayName, int level, long cost) =>
            Loc.F("Upgraded {0} to level {1} (-{2})", Loc.T(displayName), level, Money.Format(cost));
    }
}
