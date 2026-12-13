using GoldMineFrontier.Processing;

namespace GoldMineFrontier.Stats
{
    /// <summary>The production state read once a game minute to judge the bottleneck (STEP 088). (병목 판정에 쓰는 1분 표본)</summary>
    public readonly struct ProductionSnapshot
    {
        public ProductionSnapshot(CrusherState crusher, GoldPlantState plant, long oreStorageKilograms, long hopperKilograms,
            long hopperCapacityKilograms)
        {
            Crusher = crusher;
            Plant = plant;
            OreStorageKilograms = oreStorageKilograms;
            HopperKilograms = hopperKilograms;
            HopperCapacityKilograms = hopperCapacityKilograms;
        }

        public CrusherState Crusher { get; }

        public GoldPlantState Plant { get; }

        /// <summary>Raw ore waiting in the ore storage (where trucks load), kg.</summary>
        public long OreStorageKilograms { get; }

        /// <summary>Raw ore in the crusher hopper, kg.</summary>
        public long HopperKilograms { get; }

        /// <summary>Crusher hopper capacity, kg (0 = unknown).</summary>
        public long HopperCapacityKilograms { get; }
    }
}
