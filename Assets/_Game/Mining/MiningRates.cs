using System;
using GoldMineFrontier.Data;

namespace GoldMineFrontier.Mining
{
    /// <summary>
    /// The numbers the mining calculation uses, as whole numbers (STEP 049): kg per worker per game hour on the softest
    /// rock and efficiency in permille (1000 = 100%) on the softest and hardest rock. Made from a valid
    /// <see cref="MiningDefinition"/>; the default value means "no rates" and mines nothing.
    /// (채굴 계산에 쓰는 정수 값: 시간당 기본 kg, 가장 무른·단단한 암석의 효율(천분율))
    /// </summary>
    public readonly struct MiningRates
    {
        public MiningRates(long baseKilogramsPerWorkerHour, int softestPermille, int hardestPermille)
        {
            if (baseKilogramsPerWorkerHour <= 0 || softestPermille <= 0 || softestPermille > 1000
                || hardestPermille <= 0 || hardestPermille > softestPermille)
            {
                throw new ArgumentException("Mining rates are invalid: base " + baseKilogramsPerWorkerHour + " kg/h, efficiency "
                    + softestPermille + "‰ to " + hardestPermille + "‰.");
            }
            BaseKilogramsPerWorkerHour = baseKilogramsPerWorkerHour;
            SoftestPermille = softestPermille;
            HardestPermille = hardestPermille;
        }

        public long BaseKilogramsPerWorkerHour { get; }

        /// <summary>Efficiency at hardness 1, permille.</summary>
        public int SoftestPermille { get; }

        /// <summary>Efficiency at the highest hardness, permille.</summary>
        public int HardestPermille { get; }

        /// <summary>False for the default value (no rates set).</summary>
        public bool IsValid => BaseKilogramsPerWorkerHour > 0;

        /// <summary>Rates from a card, or false (with default rates) when the card is missing or invalid.</summary>
        public static bool TryFrom(MiningDefinition definition, out MiningRates rates)
        {
            rates = default;
            if (definition == null || definition.Validate().Count > 0)
            {
                return false;
            }
            rates = new MiningRates(definition.BaseKilogramsPerWorkerHour, definition.SoftestEfficiencyPercent * 10,
                definition.HardestEfficiencyPercent * 10);
            return true;
        }
    }
}
