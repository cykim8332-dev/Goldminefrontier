using GoldMineFrontier.Core;
using GoldMineFrontier.Data;
using UnityEngine;

namespace GoldMineFrontier.Construction
{
    /// <summary>
    /// One building standing in the mine (STEP 090): its id, its card (what kind it is — fixed values), and its current state — the
    /// lower-left grid cell, which way it faces, its upgrade level and the inventory storage it owns (None if it stores nothing).
    /// Changed only by <see cref="BuildingRegistry"/>. (건물 한 동의 현재 상태: ID·카드·칸 위치·방향·업그레이드 단계·저장소)
    /// </summary>
    public sealed class BuildingState
    {
        internal BuildingState(GameId id, BuildingDefinition card, Vector2Int cell, BuildingRotation rotation, int upgradeLevel, GameId storageId)
        {
            Id = id;
            Card = card;
            Cell = cell;
            Rotation = rotation;
            UpgradeLevel = upgradeLevel;
            StorageId = storageId;
        }

        public GameId Id { get; }

        /// <summary>The building card (fixed values: cost, size, operating cost, capacity, upgrades).</summary>
        public BuildingDefinition Card { get; }

        /// <summary>The lower-left grid cell of the covered rectangle.</summary>
        public Vector2Int Cell { get; internal set; }

        public BuildingRotation Rotation { get; internal set; }

        /// <summary>0 = not upgraded (STEP 097 raises it).</summary>
        public int UpgradeLevel { get; internal set; }

        /// <summary>The inventory storage of this building (gold vault, ore storage, fuel tank, crusher), or None.</summary>
        public GameId StorageId { get; internal set; }

        /// <summary>Covered size in cells after turning.</summary>
        public Vector2Int Size => BuildingFootprint.Size(Card.FootprintCells, Rotation);

        /// <summary>The entrance cell (outside the building, in front of one side) in grid cells.</summary>
        public Vector2Int EntranceCell => Cell + BuildingFootprint.Turn(Card.FootprintCells, Card.EntranceCell, Rotation);

        /// <summary>True when the building covers <paramref name="cell"/>.</summary>
        public bool Covers(Vector2Int cell) => BuildingFootprint.Covers(Cell, Size, cell);

        public override string ToString() => Card.DisplayName + " (" + Id + ") at cell " + Cell + ", " + (int)Rotation * 90 + "°, level " + UpgradeLevel;
    }
}
