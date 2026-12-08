using System;
using System.Globalization;
using UnityEngine;

namespace GoldMineFrontier.Core
{
    /// <summary>
    /// Gold grade of ore (STEP 041): grams of gold per tonne of ore (g/t), stored exactly as whole
    /// milligrams per tonne (precision 0.001 g/t). Handy fact: g/t equals mg/kg, so 1 kg of 4 g/t ore holds 4 mg of gold.
    /// Ore lots should carry their gold CONTENT (kg of ore + mg of gold, STEP 050); the grade is derived from it,
    /// so mixing ores keeps the exact amount of gold.
    /// (광석 품위: g/t, 내부는 mg/t 정수. 광석 kg × 품위 = 금 mg, 금 함유량에서 품위를 계산)
    /// </summary>
    [Serializable]
    public struct OreGrade : IEquatable<OreGrade>
    {
        /// <summary>Highest grade accepted: 1,000,000 g/t (pure gold).</summary>
        public const long MaxMilligramsPerTonne = 1_000_000_000;

        [SerializeField] private long _milligramsPerTonne;

        private OreGrade(long milligramsPerTonne)
        {
            _milligramsPerTonne = milligramsPerTonne;
        }

        public static readonly OreGrade Zero = default;

        /// <summary>Exact stored value.</summary>
        public long MilligramsPerTonne => _milligramsPerTonne;

        /// <summary>Grade in g/t (for screens and balance math).</summary>
        public double GramsPerTonne => _milligramsPerTonne / 1000.0;

        /// <summary>From a stored value. False for negative or above <see cref="MaxMilligramsPerTonne"/>.</summary>
        public static bool TryFromMilligramsPerTonne(long milligramsPerTonne, out OreGrade grade)
        {
            grade = Zero;
            if (milligramsPerTonne < 0 || milligramsPerTonne > MaxMilligramsPerTonne)
            {
                return false;
            }
            grade = new OreGrade(milligramsPerTonne);
            return true;
        }

        /// <summary>From a settings-card value in g/t (e.g. 4.5), nearest 0.001 g/t. False for invalid values.</summary>
        public static bool TryFromGramsPerTonne(double gramsPerTonne, out OreGrade grade)
        {
            grade = Zero;
            if (double.IsNaN(gramsPerTonne) || double.IsInfinity(gramsPerTonne) || gramsPerTonne < 0
                || gramsPerTonne > MaxMilligramsPerTonne / 1000.0)
            {
                return false;
            }
            long mg = (long)decimal.Round((decimal)gramsPerTonne * 1000m, MidpointRounding.AwayFromZero);
            return TryFromMilligramsPerTonne(mg, out grade);
        }

        /// <summary>
        /// Grade of a lot from its content: gold mg ÷ ore kg = g/t, rounded DOWN to 0.001 g/t (never overstated).
        /// False if the amounts are invalid or the ore is 0 kg while gold is above 0.
        /// </summary>
        public static bool TryFromContent(long oreKilograms, long goldMilligrams, out OreGrade grade)
        {
            grade = Zero;
            if (!ResourceUnits.IsValidAmount(oreKilograms) || !ResourceUnits.IsValidAmount(goldMilligrams))
            {
                return false;
            }
            if (oreKilograms == 0)
            {
                return goldMilligrams == 0;
            }
            decimal mgPerTonne = decimal.Floor((decimal)goldMilligrams * 1000m / oreKilograms);
            if (mgPerTonne > MaxMilligramsPerTonne)
            {
                return false;
            }
            grade = new OreGrade((long)mgPerTonne);
            return true;
        }

        /// <summary>
        /// Gold (mg) contained in <paramref name="oreKilograms"/> of ore at this grade, rounded DOWN.
        /// False for invalid amounts.
        /// </summary>
        public bool TryGoldIn(long oreKilograms, out long goldMilligrams)
        {
            goldMilligrams = 0;
            if (!ResourceUnits.IsValidAmount(oreKilograms))
            {
                return false;
            }
            decimal mg = decimal.Floor((decimal)oreKilograms * _milligramsPerTonne / 1000m);
            if (mg > ResourceUnits.MaxAmount)
            {
                return false;
            }
            goldMilligrams = (long)mg;
            return true;
        }

        /// <summary>Screen text such as "4.5 g/t" or "9.125 g/t" (up to 3 decimals, no trailing zeros).</summary>
        public override string ToString() => GramsPerTonne.ToString("0.###", CultureInfo.InvariantCulture) + " g/t";

        public bool Equals(OreGrade other) => _milligramsPerTonne == other._milligramsPerTonne;

        public override bool Equals(object obj) => obj is OreGrade other && Equals(other);

        public override int GetHashCode() => _milligramsPerTonne.GetHashCode();

        public static bool operator ==(OreGrade a, OreGrade b) => a.Equals(b);

        public static bool operator !=(OreGrade a, OreGrade b) => !a.Equals(b);
    }
}
