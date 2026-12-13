using GoldMineFrontier.Core;
using UnityEngine;

namespace GoldMineFrontier.Construction
{
    /// <summary>
    /// Grid maths of a building (STEP 090): the cells it covers and its entrance once turned. Cells are construction grid cells of
    /// <see cref="WorldScale.CellSize"/> m; a building stands on the rectangle that starts at its lower-left cell. Turning 90° swaps
    /// width and depth; the entrance (outside the footprint, touching one side) turns with it. The grid itself comes in STEP 091.
    /// (건물 격자 계산: 회전한 점유 크기·입구 칸·세계 좌표 변환)
    /// </summary>
    public static class BuildingFootprint
    {
        /// <summary>Size in cells after turning (x = east-west, y = north-south).</summary>
        public static Vector2Int Size(Vector2Int footprint, BuildingRotation rotation) =>
            rotation == BuildingRotation.Deg90 || rotation == BuildingRotation.Deg270 ? new Vector2Int(footprint.y, footprint.x) : footprint;

        /// <summary>
        /// A cell given relative to the unturned footprint's lower-left cell, turned with the building (it may lie outside the footprint,
        /// like the entrance). The result is relative to the turned footprint's lower-left cell.
        /// </summary>
        public static Vector2Int Turn(Vector2Int footprint, Vector2Int local, BuildingRotation rotation)
        {
            int w = footprint.x;
            int h = footprint.y;
            switch (rotation)
            {
                case BuildingRotation.Deg90: return new Vector2Int(local.y, w - 1 - local.x);
                case BuildingRotation.Deg180: return new Vector2Int(w - 1 - local.x, h - 1 - local.y);
                case BuildingRotation.Deg270: return new Vector2Int(h - 1 - local.y, local.x);
                default: return local;
            }
        }

        /// <summary>True when <paramref name="cell"/> is one of the cells covered by a building at <paramref name="origin"/>.</summary>
        public static bool Covers(Vector2Int origin, Vector2Int size, Vector2Int cell) =>
            cell.x >= origin.x && cell.x < origin.x + size.x && cell.y >= origin.y && cell.y < origin.y + size.y;

        /// <summary>The quarter turn nearest to a heading in degrees (any value, e.g. a transform's yaw).</summary>
        public static BuildingRotation FromDegrees(float degrees)
        {
            int quarter = Mathf.RoundToInt(degrees / 90f) % 4;
            if (quarter < 0)
            {
                quarter += 4;
            }
            return (BuildingRotation)quarter;
        }

        /// <summary>The heading of a quarter turn, degrees.</summary>
        public static float ToDegrees(BuildingRotation rotation) => (int)rotation * 90f;

        /// <summary>
        /// The lower-left cell of a building centred at a world position (x, z) with the given turned size (cells counted from world 0, 0;
        /// STEP 091 adds the grid origin and map bounds).
        /// </summary>
        public static Vector2Int OriginCellAt(Vector2 centerXZ, Vector2Int size) => new Vector2Int(
            Mathf.RoundToInt((centerXZ.x - WorldScale.CellsToMeters(size.x) / 2f) / WorldScale.CellSize),
            Mathf.RoundToInt((centerXZ.y - WorldScale.CellsToMeters(size.y) / 2f) / WorldScale.CellSize));

        /// <summary>The world position (x, z) of the centre of a building at <paramref name="origin"/> with the turned size.</summary>
        public static Vector2 CenterOf(Vector2Int origin, Vector2Int size) => new Vector2(
            WorldScale.CellsToMeters(origin.x) + WorldScale.CellsToMeters(size.x) / 2f,
            WorldScale.CellsToMeters(origin.y) + WorldScale.CellsToMeters(size.y) / 2f);

        /// <summary>The world position (x, z) of the centre of a cell.</summary>
        public static Vector2 CellCenter(Vector2Int cell) => new Vector2(
            WorldScale.CellsToMeters(cell.x) + WorldScale.CellSize / 2f,
            WorldScale.CellsToMeters(cell.y) + WorldScale.CellSize / 2f);
    }
}
