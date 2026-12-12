using GoldMineFrontier.Core;

namespace GoldMineFrontier.UI
{
    /// <summary>Texts of the gold vault window (STEP 085). English by default (GAME_DESIGN). (금 창고 창 글자)</summary>
    public static class GoldVaultFormat
    {
        public const string Title = "Gold Vault";
        public const string Storing = "Storing gold";
        public const string Full = "Full: sell gold to make room";

        /// <summary>"Storing gold" / "Full: sell gold to make room".</summary>
        public static string StateText(bool full) => full ? Full : Storing;

        /// <summary>Stored row value "153.00 g".</summary>
        public static string StoredText(long milligrams) =>
            ResourceUnits.Format(ResourceType.Gold, milligrams < 0 ? 0 : milligrams);

        /// <summary>Capacity row value "5,000.00 g".</summary>
        public static string CapacityText(long milligrams) =>
            ResourceUnits.Format(ResourceType.Gold, milligrams < 0 ? 0 : milligrams);

        /// <summary>How full the vault is, 0..1 (for the bar).</summary>
        public static float FillRatio(long amount, long capacity)
        {
            if (capacity <= 0 || amount <= 0)
            {
                return 0f;
            }
            return amount >= capacity ? 1f : (float)((double)amount / capacity);
        }

        /// <summary>"3%" — how full the vault is, rounded down (100% only when completely full).</summary>
        public static string PercentText(long amount, long capacity)
        {
            if (capacity <= 0 || amount <= 0)
            {
                return "0%";
            }
            if (amount >= capacity)
            {
                return "100%";
            }
            return (amount * 100 / capacity) + "%";
        }
    }
}
