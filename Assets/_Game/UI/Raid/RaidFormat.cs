using GoldMineFrontier.Core;

namespace GoldMineFrontier.UI
{
    /// <summary>Texts of thief raids (STEP 104). (도둑 습격 알림 글자)</summary>
    public static class RaidFormat
    {
        /// <summary>"Thief stole 50.00 g!".</summary>
        public static string StoleText(long milligrams) => "Thief stole " + ResourceUnits.Format(ResourceType.Gold, milligrams) + "!";
    }
}
