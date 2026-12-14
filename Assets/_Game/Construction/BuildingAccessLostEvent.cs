using GoldMineFrontier.Core;
using UnityEngine;

namespace GoldMineFrontier.Construction
{
    /// <summary>
    /// A building has no way from its entrance to the truck road any more (STEP 095, checked after every build). The placement
    /// rules should never allow this; it is a watch for mistakes. (접근 불가 시설 감지 알림)
    /// </summary>
    public readonly struct BuildingAccessLostEvent : IGameEvent
    {
        public BuildingAccessLostEvent(GameId buildingId, string displayName, Vector2Int entranceCell)
        {
            BuildingId = buildingId;
            DisplayName = displayName;
            EntranceCell = entranceCell;
        }

        public GameId BuildingId { get; }
        public string DisplayName { get; }
        public Vector2Int EntranceCell { get; }

        public override string ToString() => DisplayName + " " + BuildingId + " has no way from " + EntranceCell + " to the road";
    }
}
