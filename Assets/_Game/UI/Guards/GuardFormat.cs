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
        public static string CountText(int count, int max) => Loc.F("Guards {0} / {1}", count, max);

        /// <summary>STEP 123-B (developer decision): health bar colour — green from 60%, yellow from 30%, red below 30% (or no health).</summary>
        public static UiColorRole HealthColor(int health, int maxHealth)
        {
            if (maxHealth <= 0 || health * 100 < maxHealth * 30)
            {
                return UiColorRole.Danger;
            }
            return health * 100 < maxHealth * 60 ? UiColorRole.Gold : UiColorRole.Money;
        }

        /// <summary>STEP 123-B: how much of the health bar is filled (0..1).</summary>
        public static float HealthFill(int health, int maxHealth) =>
            maxHealth <= 0 ? 0f : UnityEngine.Mathf.Clamp01(health / (float)maxHealth);

        public const string ZoneLabel = "Zone";
        public const string WageLabel = "Wage";

        /// <summary>The zone row's value: "15 m around the post".</summary>
        public static string ZoneText(float radius) => Loc.F("{0:0.#} m around the post", radius);

        /// <summary>The wage row's value: "$120 / day each".</summary>
        public static string WageText(long dailyWage) => Loc.F("{0} / day each", Money.Format(dailyWage));

        /// <summary>The hire button: "Hire guard $500", or why it is locked.</summary>
        public static string HireText(GuardResult check, GuardRules rules)
        {
            switch (check)
            {
                case GuardResult.Full:
                    return Loc.F("All {0} places taken", rules.MaxGuards);
                case GuardResult.NotEnoughMoney:
                    return Loc.F("Need {0}", Money.Format(rules.HireCost));
                default:
                    return Loc.F("Hire guard {0}", Money.Format(rules.HireCost));
            }
        }

        /// <summary>
        /// A guard row's second part: "100/100 · Patrolling" (STEP 101: what the guard is doing), or "Unpaid". STEP 103: a guard
        /// holding a spot reads "Vault guard" or "Holding spot", one pulled back by the Retreat command "Withdrawn".
        /// </summary>
        public static string RowInfo(int health, int maxHealth, GuardMode mode, bool unpaid, GuardCommandKind command = GuardCommandKind.Auto) =>
            health + "/" + maxHealth + " · " + (unpaid ? Loc.T(UnpaidText) : ModeText(mode, command));

        /// <summary>What a guard is doing in words (STEP 103: the held spot named after the command).</summary>
        public static string ModeText(GuardMode mode, GuardCommandKind command)
        {
            if (mode == GuardMode.Guarding)
            {
                return Loc.T(command == GuardCommandKind.DefendVault ? "Vault guard" : "Holding spot"); // short: the row is narrow
            }
            return Loc.T(mode.ToString());
        }

        public const string OrdersLabel = "Orders";

        /// <summary>A command button's label (STEP 103): "Auto", "Move", "Defend vault", "Focus", "Retreat".</summary>
        public static string CommandButtonText(GuardCommandKind kind)
        {
            switch (kind)
            {
                case GuardCommandKind.MoveTo:
                    return Loc.T("Move");
                case GuardCommandKind.DefendVault:
                    return Loc.T("Defend vault");
                default:
                    return Loc.T(kind.ToString());
            }
        }

        /// <summary>The Move command's banner (STEP 103).</summary>
        public const string MovePickText = "Tap the ground for the guards";

        /// <summary>The Move command's banner after a tap guards cannot walk to.</summary>
        public const string CantGoText = "Can't go there - tap another spot";

        public const string CancelText = "Cancel";

        /// <summary>Focus without a thief in the mine.</summary>
        public const string NoThiefText = "No thief to focus on";

        /// <summary>Defend vault without a gold vault.</summary>
        public const string NoVaultText = "No gold vault to defend";

        /// <summary>The development-only practice thief button.</summary>
        public const string DevThiefText = "Dev";

        /// <summary>"Fire Gus Brooks?".</summary>
        public static string ConfirmFireText(string name) => Loc.F("Fire {0}?", name);

        /// <summary>"Hired guard Gus Brooks (-$500)".</summary>
        public static string HiredText(string name, long cost) => Loc.F("Hired guard {0} (-{1})", name, Money.Format(cost));

        /// <summary>"Fired guard Gus Brooks".</summary>
        public static string FiredText(string name) => Loc.F("Fired guard {0}", name);
    }
}
