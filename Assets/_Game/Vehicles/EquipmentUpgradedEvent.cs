using GoldMineFrontier.Core;

namespace GoldMineFrontier.Vehicles
{
    /// <summary>A machine was upgraded (STEP 097): published once by <see cref="EquipmentUpgrades"/> after paying and applying the new level. (장비 업그레이드 알림)</summary>
    public readonly struct EquipmentUpgradedEvent : IGameEvent
    {
        public EquipmentUpgradedEvent(GameId equipmentId, string displayName, int level, long cost, GameId transactionId)
        {
            EquipmentId = equipmentId;
            DisplayName = displayName;
            Level = level;
            Cost = cost;
            TransactionId = transactionId;
        }

        public GameId EquipmentId { get; }
        public string DisplayName { get; }

        /// <summary>The new upgrade level (1..3).</summary>
        public int Level { get; }

        /// <summary>Money paid, $.</summary>
        public long Cost { get; }

        public GameId TransactionId { get; }

        public override string ToString() => "Upgraded " + DisplayName + " " + EquipmentId + " to level " + Level + " for $" + Cost;
    }
}
