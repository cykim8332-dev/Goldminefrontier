using GoldMineFrontier.Core;

namespace GoldMineFrontier.Construction
{
    /// <summary>A building was upgraded (STEP 097): published once by <see cref="BuildingUpgrades"/> after paying and applying the new level. (건물 업그레이드 알림)</summary>
    public readonly struct BuildingUpgradedEvent : IGameEvent
    {
        public BuildingUpgradedEvent(GameId buildingId, string displayName, int level, long cost, GameId transactionId)
        {
            BuildingId = buildingId;
            DisplayName = displayName;
            Level = level;
            Cost = cost;
            TransactionId = transactionId;
        }

        public GameId BuildingId { get; }
        public string DisplayName { get; }

        /// <summary>The new upgrade level (1..max).</summary>
        public int Level { get; }

        /// <summary>Money paid, $.</summary>
        public long Cost { get; }

        public GameId TransactionId { get; }

        public override string ToString() => "Upgraded " + DisplayName + " " + BuildingId + " to level " + Level + " for $" + Cost;
    }
}
