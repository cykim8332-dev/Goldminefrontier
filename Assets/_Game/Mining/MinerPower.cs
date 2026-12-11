namespace GoldMineFrontier.Mining
{
    /// <summary>
    /// What one miner brings to a vein (STEP 065): mining efficiency from its stats in permille (1000 = 100%, the worker module
    /// caps it at 150%) and its strength 0..100 (softens the hardness loss). Mining does not know worker stats — the worker
    /// module turns them into this. <see cref="Standard"/> (100%, no strength) is the plain miner used before abilities existed.
    /// (광부 한 명의 채굴 능력: 능력치 효율(천분율)과 근력)
    /// </summary>
    public readonly struct MinerPower
    {
        public const int MaxStrength = 100;

        public MinerPower(int efficiencyPermille, int strength)
        {
            EfficiencyPermille = efficiencyPermille;
            Strength = strength;
        }

        /// <summary>100% efficiency, strength 0: mines exactly the basic rate for the hardness (STEP 049~064 behaviour).</summary>
        public static MinerPower Standard => new MinerPower(1000, 0);

        /// <summary>Mining efficiency from the stats, permille.</summary>
        public int EfficiencyPermille { get; }

        /// <summary>Strength 0..100.</summary>
        public int Strength { get; }

        /// <summary>False when the values are outside their ranges (such a miner mines nothing).</summary>
        public bool IsValid => EfficiencyPermille > 0 && EfficiencyPermille <= MiningCalculator.MaxMinerPermille
            && Strength >= 0 && Strength <= MaxStrength;

        public override string ToString() => EfficiencyPermille + "‰ STR " + Strength;
    }
}
