using System.Collections.Generic;
using GoldMineFrontier.Data;
using UnityEngine;

namespace GoldMineFrontier.Construction
{
    /// <summary>
    /// The placement rules (STEP 093, developer decisions), checked in this order and answered with the first one broken:
    /// inside the mine → every cell free → nobody stands there (STEP 095, a miner or a machine; given by the caller) → the cell in front of the entrance can be walked on → a way from there to the truck road →
    /// no other building loses the way it had from its entrance to the road → enough money. Buildings may touch; only the entrance
    /// cells must stay open. Pure calculation: nothing in the game changes. Use <see cref="ConstructionSystem.CheckPlacement"/> in game.
    /// (설치 규칙: 광산 안 → 빈칸 → 사람·차 없음 → 입구 앞 → 도로까지 길 → 다른 건물 길 막지 않음 → 돈)
    /// </summary>
    public static class PlacementRules
    {
        /// <summary>Only the first two rules: inside the mine and every cell free.</summary>
        public static PlacementCheck CheckCells(BuildGrid grid, BuildingDefinition card, Vector2Int origin, BuildingRotation rotation)
        {
            if (grid == null || card == null)
            {
                return new PlacementCheck(PlacementResult.NotReady);
            }
            List<Vector2Int> cells = BuildGrid.FootprintCells(origin, card.FootprintCells, rotation);
            if (grid.FirstTaken(cells, out Vector2Int cell, out CellOccupant what))
            {
                return new PlacementCheck(what.Use == CellUse.OutOfBounds ? PlacementResult.OutOfBounds : PlacementResult.Blocked, cell, what);
            }
            return PlacementCheck.Ok;
        }

        /// <summary>Every rule. <paramref name="existing"/> are the buildings already in the mine; <paramref name="balance"/> the money; <paramref name="isOccupied"/> answers whether a miner or machine stands on the cells (null = nobody).</summary>
        public static PlacementCheck Check(BuildGrid grid, IEnumerable<BuildingState> existing, BuildingDefinition card, Vector2Int origin,
            BuildingRotation rotation, long balance, System.Func<IReadOnlyList<Vector2Int>, bool> isOccupied = null)
        {
            PlacementCheck cellsCheck = CheckCells(grid, card, origin, rotation);
            if (!cellsCheck.IsOk)
            {
                return cellsCheck;
            }
            if (isOccupied != null && isOccupied(BuildGrid.FootprintCells(origin, card.FootprintCells, rotation)))
            {
                return new PlacementCheck(PlacementResult.Occupied, origin);
            }
            var cells = new HashSet<Vector2Int>(BuildGrid.FootprintCells(origin, card.FootprintCells, rotation));
            Vector2Int entrance = origin + BuildingFootprint.Turn(card.FootprintCells, card.EntranceCell, rotation);
            CellOccupant atEntrance = grid.Get(entrance);
            if (!RoadAccess.IsPassable(atEntrance.Use))
            {
                return new PlacementCheck(PlacementResult.EntranceBlocked, entrance, atEntrance);
            }
            if (!RoadAccess.ReachesRoad(grid, entrance, cells))
            {
                return new PlacementCheck(PlacementResult.NoRoadAccess, entrance);
            }
            if (existing != null)
            {
                foreach (BuildingState other in existing)
                {
                    Vector2Int door = other.EntranceCell;
                    if (RoadAccess.ReachesRoad(grid, door) && !RoadAccess.ReachesRoad(grid, door, cells))
                    {
                        return new PlacementCheck(PlacementResult.BlocksEntrance, door, grid.Get(door), other);
                    }
                }
            }
            if (balance < card.BuildCost)
            {
                return new PlacementCheck(PlacementResult.NotEnoughMoney, shortfall: card.BuildCost - balance);
            }
            return PlacementCheck.Ok;
        }
    }
}
