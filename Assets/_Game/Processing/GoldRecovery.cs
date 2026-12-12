using System;

namespace GoldMineFrontier.Processing
{
    /// <summary>
    /// Gold recovery maths (STEP 084, GAME_DESIGN: gold produced (g) = ore processed (t) × grade (g/t) × recovery). Ore carries its gold
    /// in mg, so the same number is "gold in the processed ore × recovery". Recovery is in permille (850 = 85%, developer decision).
    /// Parts of a milligram are not thrown away: the remainder (in 1/1000 mg) is carried to the next batch, so many small batches make
    /// exactly as much gold as one big one. (금 회수 계산: 광석 속 금 × 회수율, 1 mg 미만 자투리는 다음으로 넘김)
    /// </summary>
    public static class GoldRecovery
    {
        /// <summary>Recovery 100% in permille.</summary>
        public const int FullPermille = 1000;

        /// <summary>True for a recovery between 0.1% and 100% (1 to 1,000 permille).</summary>
        public static bool IsValidRecovery(int permille) => permille >= 1 && permille <= FullPermille;

        /// <summary>
        /// Gold recovered from <paramref name="oreGoldMilligrams"/> at <paramref name="recoveryPermille"/>, adding the carried remainder
        /// <paramref name="carryIn"/> (0–999, in 1/1000 mg). <paramref name="carryOut"/> is the new remainder. False for invalid input.
        /// </summary>
        public static bool TryRecover(long oreGoldMilligrams, int recoveryPermille, long carryIn, out long goldMilligrams, out long carryOut)
        {
            goldMilligrams = 0;
            carryOut = carryIn;
            if (oreGoldMilligrams < 0 || !IsValidRecovery(recoveryPermille) || carryIn < 0 || carryIn >= FullPermille)
            {
                return false;
            }
            decimal thousandths = (decimal)oreGoldMilligrams * recoveryPermille + carryIn;
            goldMilligrams = (long)decimal.Floor(thousandths / FullPermille);
            carryOut = (long)(thousandths - (decimal)goldMilligrams * FullPermille);
            return true;
        }

        /// <summary>The design formula in screen units: tonnes × grade (g/t) × recovery (0–1) = grams.</summary>
        public static double GramsFromTonnes(double tonnes, double gradeGramsPerTonne, double recovery)
        {
            if (tonnes < 0 || gradeGramsPerTonne < 0 || recovery < 0 || recovery > 1)
            {
                throw new ArgumentOutOfRangeException(nameof(recovery), "Tonnes and grade must not be negative and recovery must be 0 to 1.");
            }
            return tonnes * gradeGramsPerTonne * recovery;
        }
    }
}
