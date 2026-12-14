using GoldMineFrontier.Core;
using UnityEngine;

namespace GoldMineFrontier.Construction
{
    /// <summary>A building was moved (STEP 096): published once by <see cref="BuildingChanges"/> after its cells and object moved. (건물 이동 알림)</summary>
    public readonly struct BuildingMovedEvent : IGameEvent
    {
        public BuildingMovedEvent(GameId buildingId, string displayName, Vector2Int fromCell, Vector2Int toCell, BuildingRotation rotation)
        {
            BuildingId = buildingId;
            DisplayName = displayName;
            FromCell = fromCell;
            ToCell = toCell;
            Rotation = rotation;
        }

        public GameId BuildingId { get; }
        public string DisplayName { get; }

        /// <summary>The lower-left cell before and after.</summary>
        public Vector2Int FromCell { get; }
        public Vector2Int ToCell { get; }

        public BuildingRotation Rotation { get; }

        public override string ToString() => "Moved " + DisplayName + " " + BuildingId + " from " + FromCell + " to " + ToCell;
    }
}
