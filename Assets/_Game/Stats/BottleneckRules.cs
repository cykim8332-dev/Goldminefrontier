using GoldMineFrontier.Processing;

namespace GoldMineFrontier.Stats
{
    /// <summary>
    /// Judges which stage held production up in one game minute (STEP 088, developer plan), checked from the end of the line:
    /// vault full → crusher output full (gold plant off or too slow) → crusher off → hopper full (trucks wait) → crusher waiting for
    /// ore (ore in storage = hauling, none = mining) → gold plant off → none.
    /// (병목 판정 규칙: 생산 줄 끝에서부터 막힌 곳을 찾음)
    /// </summary>
    public static class BottleneckRules
    {
        /// <summary>At least this much ore in the ore storage means the ore is there but not hauled (1 t).</summary>
        public const long HaulableKilograms = 1000;

        public static Bottleneck Judge(ProductionSnapshot s)
        {
            if (s.Plant == GoldPlantState.VaultFull)
            {
                return Bottleneck.VaultFull;
            }
            if (s.Crusher == CrusherState.OutputFull)
            {
                return s.Plant == GoldPlantState.Off ? Bottleneck.PlantOff : Bottleneck.PlantSlow;
            }
            if (s.Crusher == CrusherState.Off)
            {
                return Bottleneck.CrusherOff;
            }
            if (s.HopperCapacityKilograms > 0 && s.HopperKilograms >= s.HopperCapacityKilograms)
            {
                return Bottleneck.CrusherFull;
            }
            if (s.Crusher == CrusherState.NoOre)
            {
                return s.OreStorageKilograms >= HaulableKilograms ? Bottleneck.Hauling : Bottleneck.Mining;
            }
            return s.Plant == GoldPlantState.Off ? Bottleneck.PlantOff : Bottleneck.None;
        }

        /// <summary>The stage a bottleneck belongs to (None → Mining, not used for display).</summary>
        public static ProductionStage StageOf(Bottleneck b)
        {
            switch (b)
            {
                case Bottleneck.Hauling: return ProductionStage.Hauling;
                case Bottleneck.CrusherFull:
                case Bottleneck.CrusherOff: return ProductionStage.Crushing;
                case Bottleneck.PlantSlow:
                case Bottleneck.PlantOff:
                case Bottleneck.VaultFull: return ProductionStage.Gold;
                default: return ProductionStage.Mining;
            }
        }
    }
}
