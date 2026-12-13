using GoldMineFrontier.Core;
using UnityEngine;

namespace GoldMineFrontier.Construction
{
    /// <summary>A building was built (STEP 094): published once by <see cref="BuildingConstruction"/> after paying, listing and placing it. (건설 완료 알림)</summary>
    public readonly struct BuildingBuiltEvent : IGameEvent
    {
        public BuildingBuiltEvent(GameId buildingId, string cardId, string displayName, Vector2Int cell, BuildingRotation rotation, long cost,
            GameId transactionId)
        {
            BuildingId = buildingId;
            CardId = cardId;
            DisplayName = displayName;
            Cell = cell;
            Rotation = rotation;
            Cost = cost;
            TransactionId = transactionId;
        }

        public GameId BuildingId { get; }
        public string CardId { get; }
        public string DisplayName { get; }

        /// <summary>The lower-left grid cell.</summary>
        public Vector2Int Cell { get; }
        public BuildingRotation Rotation { get; }

        /// <summary>Dollars paid.</summary>
        public long Cost { get; }

        /// <summary>The wallet transaction of the payment.</summary>
        public GameId TransactionId { get; }

        public override string ToString() => "Built " + DisplayName + " as " + BuildingId + " at " + Cell + " for $" + Cost;
    }
}
