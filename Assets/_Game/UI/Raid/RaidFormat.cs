using GoldMineFrontier.Core;

namespace GoldMineFrontier.UI
{
    /// <summary>Texts of thief raids (STEP 104, 105). (도둑 습격 알림 글자)</summary>
    public static class RaidFormat
    {
        /// <summary>"Thief stole 50.00 g!".</summary>
        public static string StoleText(long milligrams) => "Thief stole " + ResourceUnits.Format(ResourceType.Gold, milligrams) + "!";

        /// <summary>"Recovered 50.00 g!".</summary>
        public static string RecoveredText(long milligrams) => "Recovered " + ResourceUnits.Format(ResourceType.Gold, milligrams) + "!";

        /// <summary>"Thief escaped with 50.00 g!".</summary>
        public static string LostText(long milligrams) => "Thief escaped with " + ResourceUnits.Format(ResourceType.Gold, milligrams) + "!";
    }
}
