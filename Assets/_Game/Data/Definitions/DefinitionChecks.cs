using System.Collections.Generic;
using System.Text.RegularExpressions;
using GoldMineFrontier.Core;

namespace GoldMineFrontier.Data
{
    /// <summary>
    /// Small reusable value checks for definitions. Each adds a readable message on failure.
    /// (설정값 검사 도구 모음: 실패하면 이유를 목록에 추가)
    /// </summary>
    public static class DefinitionChecks
    {
        private static readonly Regex IdPattern = new Regex(@"^[a-z0-9]+(\.[a-z0-9_]+)+$");

        /// <summary>Id must look like "category.name", e.g. vein.test_a.</summary>
        public static void DefinitionIdFormat(List<string> errors, string id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                errors.Add("Definition id is empty.");
            }
            else if (!IdPattern.IsMatch(id))
            {
                errors.Add("Definition id '" + id + "' must look like 'category.name' (lowercase, digits, '_').");
            }
        }

        public static void Positive(List<string> errors, string label, double value)
        {
            if (!(value > 0))
            {
                errors.Add(label + " must be greater than 0 (is " + value + ").");
            }
        }

        public static void NonNegative(List<string> errors, string label, double value)
        {
            if (!(value >= 0))
            {
                errors.Add(label + " must be 0 or more (is " + value + ").");
            }
        }

        /// <summary>Money value: whole dollars from 0 to Money.MaxAmount (STEP 039).</summary>
        public static void MoneyAmount(List<string> errors, string label, long value)
        {
            if (!Money.IsValidAmount(value))
            {
                errors.Add(label + " must be between $0 and " + Money.Format(Money.MaxAmount) + " (is " + value + ").");
            }
        }

        /// <summary>Resource amount in screen units (t, g or L): must convert to whole base units within ResourceUnits.MaxAmount (STEP 041).</summary>
        public static void ResourceAmount(List<string> errors, string label, double displayValue)
        {
            if (!ResourceUnits.TryFromDisplayNearest(displayValue, out _))
            {
                errors.Add(label + " must be between 0 and " + ResourceUnits.ToDisplay(ResourceUnits.MaxAmount) + " (is " + displayValue + ").");
            }
        }

        public static void InRange(List<string> errors, string label, double value, double min, double max)
        {
            if (!(value >= min && value <= max))
            {
                errors.Add(label + " must be between " + min + " and " + max + " (is " + value + ").");
            }
        }

        public static void MinNotAboveMax(List<string> errors, string label, double min, double max)
        {
            if (min > max)
            {
                errors.Add(label + ": minimum " + min + " is larger than maximum " + max + ".");
            }
        }
    }
}
