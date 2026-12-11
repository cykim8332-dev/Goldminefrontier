using System;
using GoldMineFrontier.Data;

namespace GoldMineFrontier.Mining
{
    /// <summary>
    /// Basic mining calculation (STEP 049). Whole numbers only, so the same inputs always give the same amount on every
    /// device. Amount for a work time = base kg/h × workers × hardness efficiency × minutes ÷ 60, rounded down, never more
    /// than the ore left. To mine minute by minute without losing fractions, use <see cref="KilogramsInMinute"/>: it gives
    /// the difference of two running totals, so the minutes always add up to the total for the whole time.
    /// Based on game minutes only, so speed (1x/2x/3x) changes nothing per game minute. Invalid inputs give 0.
    /// (기본 채굴 계산: 정수 계산, 같은 조건 = 같은 양, 내림, 남은 매장량까지만, 잘못된 값은 0)
    /// </summary>
    public static class MiningCalculator
    {
        /// <summary>Longest work time one calculation accepts (about 190 game years) — keeps the math far from overflow.</summary>
        public const long MaxMinutes = 100_000_000;

        private const int MinutesPerHour = 60;
        private const int FullPermille = 1000;

        /// <summary>
        /// Efficiency at a hardness in permille: a straight line from SoftestPermille at hardness 1 to HardestPermille at the
        /// highest hardness, rounded toward the softer value. 0 for invalid rates or hardness.
        /// </summary>
        public static int EfficiencyPermille(MiningRates rates, int hardness)
        {
            if (!rates.IsValid || hardness < OreVeinDefinition.MinLevel || hardness > OreVeinDefinition.MaxHardness)
            {
                return 0;
            }
            int drop = rates.SoftestPermille - rates.HardestPermille;
            return rates.SoftestPermille - drop * (hardness - OreVeinDefinition.MinLevel) / (OreVeinDefinition.MaxHardness - OreVeinDefinition.MinLevel);
        }

        /// <summary>Ore mined by <paramref name="workers"/> in <paramref name="minutes"/> on rock of this hardness, kg (rounded down, no ore limit).</summary>
        public static long Kilograms(MiningRates rates, int hardness, int workers, long minutes)
        {
            int efficiency = EfficiencyPermille(rates, hardness);
            if (efficiency <= 0 || workers <= 0 || workers > OreVeinDefinition.MaxWorkersLimit || minutes <= 0 || minutes > MaxMinutes)
            {
                return 0;
            }
            // decimal keeps every step exact; the result always fits in a long for the limits above.
            decimal grams = (decimal)rates.BaseKilogramsPerWorkerHour * workers * efficiency * minutes;
            return (long)Math.Floor(grams / (FullPermille * MinutesPerHour));
        }

        /// <summary>
        /// Ore mined in minute number <paramref name="minuteIndex"/> (0 = first minute) of a work session, kg:
        /// total after the minute minus total before it. Summing minutes 0..n-1 equals <see cref="Kilograms"/> for n minutes.
        /// </summary>
        public static long KilogramsInMinute(MiningRates rates, int hardness, int workers, long minuteIndex)
        {
            if (minuteIndex < 0 || minuteIndex >= MaxMinutes)
            {
                return 0;
            }
            return Kilograms(rates, hardness, workers, minuteIndex + 1) - Kilograms(rates, hardness, workers, minuteIndex);
        }

        /// <summary>Work units in one kilogram (STEP 051): kg/h × workers × permille is per hour, so one kg = 1000 permille × 60 minutes.</summary>
        public const long WorkUnitsPerKilogram = (long)FullPermille * MinutesPerHour;

        /// <summary>
        /// Work done in one game minute (STEP 051), in units of 1/<see cref="WorkUnitsPerKilogram"/> kg: base kg/h × workers × efficiency.
        /// Adding these up minute by minute and taking whole kilograms gives exactly <see cref="Kilograms"/> for the whole time,
        /// even when the worker count changes between minutes. 0 for invalid inputs.
        /// </summary>
        public static long WorkUnitsPerMinute(MiningRates rates, int hardness, int workers)
        {
            int efficiency = EfficiencyPermille(rates, hardness);
            if (efficiency <= 0 || workers <= 0 || workers > OreVeinDefinition.MaxWorkersLimit)
            {
                return 0;
            }
            return rates.BaseKilogramsPerWorkerHour * workers * efficiency;
        }

        /// <summary>Highest efficiency one miner can reach after every bonus, permille (STEP 065 production cap = the worker cap, 150%).</summary>
        public const int MaxMinerPermille = 1500;

        /// <summary>
        /// Hardness efficiency for a miner with this strength (STEP 065, developer decision: strength softens the hardness loss),
        /// permille: the plain <see cref="EfficiencyPermille"/> plus the part of the loss strength spares
        /// (loss × strength/100 × relief%, rounded down). Strength 0 or relief 0 = the plain value. 0 for invalid inputs.
        /// </summary>
        public static int HardnessPermille(MiningRates rates, int hardness, int strength)
        {
            int plain = EfficiencyPermille(rates, hardness);
            if (plain <= 0 || strength < 0 || strength > MinerPower.MaxStrength)
            {
                return 0;
            }
            int loss = rates.SoftestPermille - plain;
            return plain + loss * strength * rates.StrengthReliefPercent / (MinerPower.MaxStrength * 100);
        }

        /// <summary>
        /// One miner's working rate on rock of this hardness, permille of the base rate (STEP 065): its stat efficiency × its
        /// hardness efficiency ÷ 1000, rounded down, at most <see cref="MaxMinerPermille"/>. <see cref="MinerPower.Standard"/>
        /// gives exactly <see cref="EfficiencyPermille"/>. 0 for invalid inputs.
        /// </summary>
        public static int MinerPermille(MiningRates rates, int hardness, MinerPower miner)
        {
            if (!miner.IsValid)
            {
                return 0;
            }
            long permille = (long)miner.EfficiencyPermille * HardnessPermille(rates, hardness, miner.Strength) / FullPermille;
            return (int)Math.Min(permille, MaxMinerPermille);
        }

        /// <summary>Ore one miner mines in one game hour on rock of this hardness, kg (rounded down) — shown in the vein window.</summary>
        public static long MinerKilogramsPerHour(MiningRates rates, int hardness, MinerPower miner)
        {
            return rates.IsValid ? rates.BaseKilogramsPerWorkerHour * MinerPermille(rates, hardness, miner) / FullPermille : 0;
        }

        /// <summary>
        /// Work done in one game minute by miners whose <see cref="MinerPermille"/> add up to <paramref name="teamPermille"/>
        /// (STEP 065), in the same units as <see cref="WorkUnitsPerMinute"/>: base kg/h × team permille. 0 for invalid inputs.
        /// </summary>
        public static long WorkUnitsPerMinuteForTeam(MiningRates rates, long teamPermille)
        {
            if (!rates.IsValid || teamPermille <= 0 || teamPermille > (long)OreVeinDefinition.MaxWorkersLimit * MaxMinerPermille)
            {
                return 0;
            }
            return rates.BaseKilogramsPerWorkerHour * teamPermille;
        }

        /// <summary>Limits an amount to the ore left (never negative).</summary>
        public static long LimitToRemaining(long kilograms, long remainingKilograms)
        {
            if (kilograms <= 0 || remainingKilograms <= 0)
            {
                return 0;
            }
            return Math.Min(kilograms, remainingKilograms);
        }

        /// <summary>
        /// Ore a vein would give in <paramref name="minutes"/> with <paramref name="workers"/> workers: uses the vein's hardness,
        /// gives 0 when it cannot be mined (stopped, depleted) or the worker count is above its limit, and never more than is left.
        /// </summary>
        public static long KilogramsFromVein(MiningRates rates, OreVeinState vein, int workers, long minutes)
        {
            if (vein == null || !vein.CanMine || workers > vein.MaxWorkers)
            {
                return 0;
            }
            return LimitToRemaining(Kilograms(rates, vein.RockHardness, workers, minutes), vein.RemainingKilograms);
        }
    }
}
