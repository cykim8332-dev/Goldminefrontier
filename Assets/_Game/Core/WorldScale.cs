using UnityEngine;

namespace GoldMineFrontier.Core
{
    /// <summary>
    /// The one world size standard (STEP 030, ART_GUIDE 3). 1 Unity unit = 1 meter, Y is up,
    /// models face +Z with the pivot at the bottom center, ground is y = 0.
    /// The construction grid (STEP 091~) uses square cells of <see cref="CellSize"/> meters,
    /// counted from the mine's south-west corner.
    /// (게임 세상의 자: 1칸 = 1m, 건설 격자 한 칸 = 2m)
    /// </summary>
    public static class WorldScale
    {
        /// <summary>Meters per Unity unit. Never scale models in the scene to fix size; fix the model.</summary>
        public const float MetersPerUnit = 1f;

        /// <summary>Ground surface height.</summary>
        public const float GroundHeight = 0f;

        /// <summary>Edge length of one construction grid cell, in meters.</summary>
        public const float CellSize = 2f;

        /// <summary>Standard adult miner height in meters (variety allowed in <see cref="MinerHeightRange"/>).</summary>
        public const float MinerHeight = 1.75f;

        /// <summary>Allowed miner height range (body variety), meters.</summary>
        public static readonly Vector2 MinerHeightRange = new Vector2(1.60f, 1.90f);

        /// <summary>Miner walking speed in meters per real second at 1x game speed (STEP 061, developer decision: 2.5 — a bit
        /// faster than a real walk so movement reads well in the quarter view; 2x and 3x speed it up through Time.timeScale).</summary>
        public const float MinerWalkSpeed = 2.5f;

        /// <summary>Basic 10 t dump truck: width (X) x height (Y) x length (Z), meters.</summary>
        public static readonly Vector3 DumpTruckSize = new Vector3(2.6f, 3.0f, 7.0f);

        /// <summary>Basic excavator body incl. tracks, arm folded: width (X) x height (Y) x length (Z), meters.</summary>
        public static readonly Vector3 ExcavatorSize = new Vector3(3.0f, 3.2f, 5.0f);

        /// <summary>Road width for one truck lane (2 cells).</summary>
        public const float RoadWidth = 2 * CellSize;

        /// <summary>Converts a whole number of cells to meters.</summary>
        public static float CellsToMeters(int cells) => cells * CellSize;

        /// <summary>
        /// True if a footprint of <paramref name="cells"/> with this center sits exactly on grid lines,
        /// for a grid starting at <paramref name="gridOrigin"/> (x, z of the south-west corner).
        /// </summary>
        public static bool IsOnGrid(Vector2 center, Vector2Int cells, Vector2 gridOrigin)
        {
            float minX = center.x - CellsToMeters(cells.x) / 2f - gridOrigin.x;
            float minZ = center.y - CellsToMeters(cells.y) / 2f - gridOrigin.y;
            return IsMultipleOfCell(minX) && IsMultipleOfCell(minZ);
        }

        private static bool IsMultipleOfCell(float meters)
        {
            float cells = meters / CellSize;
            return Mathf.Abs(cells - Mathf.Round(cells)) < 0.001f;
        }
    }
}
