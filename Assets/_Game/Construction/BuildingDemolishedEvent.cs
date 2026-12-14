using GoldMineFrontier.Core;
using UnityEngine;

namespace GoldMineFrontier.Construction
{
    /// <summary>A building was demolished (STEP 096): published once by <see cref="BuildingChanges"/> after it left the list, its cells were freed and the refund was paid. (건물 철거 알림)</summary>
    public readonly struct BuildingDemolishedEvent : IGameEvent
    {
        public BuildingDemolishedEvent(GameId buildingId, string cardId, string displayName, Vector2Int cell, long refund, GameId transactionId)
        {
            BuildingId = buildingId;
            CardId = cardId;
            DisplayName = displayName;
            Cell = cell;
            Refund = refund;
            TransactionId = transactionId;
        }

        public GameId BuildingId { get; }
        public string CardId { get; }
        public string DisplayName { get; }

        /// <summary>The lower-left cell it stood on.</summary>
        public Vector2Int Cell { get; }

        /// <summary>Money paid back, $.</summary>
        public long Refund { get; }

        public GameId TransactionId { get; }

        public override string ToString() => "Demolished " + DisplayName + " " + BuildingId + " at " + Cell + ", refund $" + Refund;
    }
}
