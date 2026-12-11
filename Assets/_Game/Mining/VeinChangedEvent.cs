using GoldMineFrontier.Core;

namespace GoldMineFrontier.Mining
{
    /// <summary>
    /// An ore vein changed. Published only by <see cref="OreVeins"/> (STEP 046) after the change is final.
    /// Taking the last ore publishes OreTaken and then Depleted.
    /// (광맥 변경 알림: 어느 광맥에 무슨 일이 있었고, 지금 남은 양·캔 양·인원은 얼마인지)
    /// </summary>
    public readonly struct VeinChangedEvent : IGameEvent
    {
        public VeinChangedEvent(GameId veinId, VeinChange change, long amountKilograms, long remainingKilograms,
            long producedKilograms, int workerCount, GameId workerId, GameId equipmentId = default)
        {
            VeinId = veinId;
            Change = change;
            AmountKilograms = amountKilograms;
            RemainingKilograms = remainingKilograms;
            ProducedKilograms = producedKilograms;
            WorkerCount = workerCount;
            WorkerId = workerId;
            EquipmentId = equipmentId;
        }

        /// <summary>The vein that changed (EntityKind.OreVein).</summary>
        public GameId VeinId { get; }
        public VeinChange Change { get; }
        /// <summary>Ore taken by this change in kg (OreTaken only, otherwise 0).</summary>
        public long AmountKilograms { get; }
        /// <summary>Ore left in the vein after the change, kg.</summary>
        public long RemainingKilograms { get; }
        /// <summary>All ore taken from the vein so far, kg.</summary>
        public long ProducedKilograms { get; }
        /// <summary>Workers on the vein after the change.</summary>
        public int WorkerCount { get; }
        /// <summary>The worker added or removed (WorkerAdded / WorkerRemoved only, otherwise None).</summary>
        public GameId WorkerId { get; }

        /// <summary>
        /// STEP 071: the excavator added or removed (EquipmentAdded / EquipmentRemoved), or the excavator that dug the ore
        /// (OreTaken — None when miners dug it, so miners are credited only for their own ore). Otherwise None.
        /// </summary>
        public GameId EquipmentId { get; }

        public override string ToString() => VeinId + " " + Change + " amount " + AmountKilograms + " kg, left " + RemainingKilograms
            + " kg, produced " + ProducedKilograms + " kg, workers " + WorkerCount;
    }
}
