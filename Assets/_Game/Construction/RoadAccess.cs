using System.Collections.Generic;
using UnityEngine;

namespace GoldMineFrontier.Construction
{
    /// <summary>
    /// Is there a way on the build grid from a cell to the truck road (STEP 093, developer decision)? Steps go to the four neighbouring
    /// cells; free cells, road, parking, loading spots, vein work room and the test space can be walked on — buildings, vein rocks,
    /// outside the mine and the extra cells given (a building being placed) cannot. (격자에서 입구 칸부터 트럭 도로까지 길 찾기)
    /// </summary>
    public static class RoadAccess
    {
        private static readonly Vector2Int[] Steps = { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down };

        /// <summary>True for the kinds of cell a way can go over.</summary>
        public static bool IsPassable(CellUse use)
        {
            switch (use)
            {
                case CellUse.Free:
                case CellUse.Road:
                case CellUse.Parking:
                case CellUse.TransportSpot:
                case CellUse.VeinWork:
                case CellUse.TestSpace:
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>True when a way leads from <paramref name="start"/> to a road cell, not crossing <paramref name="alsoBlocked"/>.</summary>
        public static bool ReachesRoad(BuildGrid grid, Vector2Int start, ICollection<Vector2Int> alsoBlocked = null)
        {
            if (!CanStep(grid, start, alsoBlocked))
            {
                return false;
            }
            var seen = new HashSet<Vector2Int> { start };
            var open = new Queue<Vector2Int>();
            open.Enqueue(start);
            while (open.Count > 0)
            {
                Vector2Int cell = open.Dequeue();
                if (grid.Get(cell).Use == CellUse.Road)
                {
                    return true;
                }
                foreach (Vector2Int step in Steps)
                {
                    Vector2Int next = cell + step;
                    if (!seen.Contains(next) && CanStep(grid, next, alsoBlocked))
                    {
                        seen.Add(next);
                        open.Enqueue(next);
                    }
                }
            }
            return false;
        }

        /// <summary>The buildings whose entrance has no way to the road (STEP 095; empty when all can be reached).</summary>
        public static List<BuildingState> CutOff(BuildGrid grid, IEnumerable<BuildingState> buildings)
        {
            var cutOff = new List<BuildingState>();
            if (grid == null || buildings == null)
            {
                return cutOff;
            }
            foreach (BuildingState b in buildings)
            {
                if (!ReachesRoad(grid, b.EntranceCell))
                {
                    cutOff.Add(b);
                }
            }
            return cutOff;
        }

        private static bool CanStep(BuildGrid grid, Vector2Int cell, ICollection<Vector2Int> alsoBlocked) =>
            grid.IsInside(cell) && IsPassable(grid.Get(cell).Use) && (alsoBlocked == null || !alsoBlocked.Contains(cell));
    }
}
