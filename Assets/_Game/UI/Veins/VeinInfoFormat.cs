using System.Globalization;
using GoldMineFrontier.Core;

namespace GoldMineFrontier.UI
{
    /// <summary>
    /// Texts of the ore vein info panel (STEP 048). English by default (GAME_DESIGN), amounts rounded down (STEP 041).
    /// (광맥 정보 창의 글자 형식: 영어 기본, 양은 내림)
    /// </summary>
    public static class VeinInfoFormat
    {
        private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

        public const string Mining = "Mining";
        public const string Stopped = "Stopped";
        public const string Depleted = "Depleted";

        /// <summary>"798.75 / 800 t" (remaining / initial reserve).</summary>
        public static string RemainingText(long remainingKilograms, long initialKilograms) =>
            ResourceUnits.Format(ResourceType.RawOre, remainingKilograms).Replace(" t", "") + " / "
            + ResourceUnits.Format(ResourceType.RawOre, initialKilograms);

        /// <summary>"1.25 t" ore taken so far.</summary>
        public static string ProducedText(long producedKilograms) => ResourceUnits.Format(ResourceType.RawOre, producedKilograms);

        /// <summary>"4 g/t".</summary>
        public static string GradeText(OreGrade grade) => grade.ToString();

        /// <summary>"3 / 10" for hardness or difficulty.</summary>
        public static string LevelText(int level, int max) => level.ToString(Invariant) + " / " + max.ToString(Invariant);

        /// <summary>STEP 072: hardness and difficulty on one line, "6 / 10 · 5 / 10" (keeps the vein window short).</summary>
        public static string LevelsText(int hardness, int maxHardness, int difficulty, int maxDifficulty) =>
            LevelText(hardness, maxHardness) + " · " + LevelText(difficulty, maxDifficulty);

        /// <summary>"1 / 3" workers now / allowed.</summary>
        public static string WorkersText(int count, int max) => count.ToString(Invariant) + " / " + max.ToString(Invariant);

        /// <summary>Depleted wins over stopped: a depleted vein can never be mined again.</summary>
        public static string StatusText(bool stopped, bool depleted) => depleted ? Depleted : stopped ? Stopped : Mining;

        /// <summary>Label of the stop/resume button.</summary>
        public static string StopButtonText(bool stopped) => Loc.T(stopped ? "Resume" : "Stop");
    }
}
