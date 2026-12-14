using System;
using System.Collections.Generic;
using GoldMineFrontier.Core;
using UnityEngine;

namespace GoldMineFrontier.Construction
{
    /// <summary>
    /// The hidden construction grid (STEP 091, developer decision: the whole mine inside the boundary, 30 × 30 cells of
    /// <see cref="WorldScale.CellSize"/> m). Cells are numbered from world 0, 0 as in STEP 090 (cell (0, 0) covers 0..2 m × 0..2 m), so the
    /// test mine runs from cell (-15, -15) to (14, 14). Converts world positions and cells, lists the cells a turned building covers,
    /// and remembers what takes up each cell (<see cref="CellOccupant"/>). The first thing marked on a cell keeps it. No game state is
    /// changed here; building checks come in STEP 093.
    /// (숨겨진 건설 격자: 좌표 변환·경계·회전한 점유 칸·칸마다 점유 종류와 주인)
    /// </summary>
    public sealed class BuildGrid
    {
        private readonly CellOccupant[] _cells;

        /// <param name="minCell">The lowest cell (south-west corner).</param>
        /// <param name="size">Number of cells east-west (x) and north-south (y).</param>
        public BuildGrid(Vector2Int minCell, Vector2Int size)
        {
            if (size.x <= 0 || size.y <= 0 || size.x > 1000 || size.y > 1000)
            {
                throw new ArgumentOutOfRangeException(nameof(size), "Grid size must be 1..1000 cells each way.");
            }
            MinCell = minCell;
            Size = size;
            _cells = new CellOccupant[size.x * size.y];
        }

        /// <summary>A grid covering a square area centred on world 0, 0, <paramref name="sideMeters"/> wide (e.g. 60 m → 30 × 30 cells).</summary>
        public static BuildGrid Centered(float sideMeters)
        {
            int cells = Mathf.RoundToInt(sideMeters / WorldScale.CellSize);
            return new BuildGrid(new Vector2Int(-cells / 2, -cells / 2), new Vector2Int(cells, cells));
        }

        public Vector2Int MinCell { get; }

        public Vector2Int Size { get; }

        /// <summary>The highest cell (north-east corner).</summary>
        public Vector2Int MaxCell => MinCell + Size - Vector2Int.one;

        public int CellCount => _cells.Length;

        // ---------- Positions ----------

        /// <summary>The cell holding a world position (x, z); cells are half-open, so a point on a line belongs to the cell north-east of it.</summary>
        public static Vector2Int WorldToCell(Vector3 world) => new Vector2Int(
            Mathf.FloorToInt(world.x / WorldScale.CellSize), Mathf.FloorToInt(world.z / WorldScale.CellSize));

        /// <summary>The world position of a cell's centre on the ground.</summary>
        public static Vector3 CellCenter(Vector2Int cell)
        {
            Vector2 c = BuildingFootprint.CellCenter(cell);
            return new Vector3(c.x, WorldScale.GroundHeight, c.y);
        }

        public bool IsInside(Vector2Int cell) =>
            cell.x >= MinCell.x && cell.y >= MinCell.y && cell.x <= MaxCell.x && cell.y <= MaxCell.y;

        /// <summary>True when every cell of a building at <paramref name="origin"/> with the turned <paramref name="size"/> is inside.</summary>
        public bool IsInside(Vector2Int origin, Vector2Int size) => IsInside(origin) && IsInside(origin + size - Vector2Int.one);

        /// <summary>The cells a building covers: its card footprint turned, from the lower-left cell <paramref name="origin"/>.</summary>
        public static List<Vector2Int> FootprintCells(Vector2Int origin, Vector2Int footprint, BuildingRotation rotation)
        {
            Vector2Int size = BuildingFootprint.Size(footprint, rotation);
            var cells = new List<Vector2Int>(size.x * size.y);
            for (int z = 0; z < size.y; z++)
            {
                for (int x = 0; x < size.x; x++)
                {
                    cells.Add(origin + new Vector2Int(x, z));
                }
            }
            return cells;
        }

        // ---------- What takes up the cells ----------

        /// <summary>What takes up a cell (OutOfBounds outside the grid).</summary>
        public CellOccupant Get(Vector2Int cell) =>
            IsInside(cell) ? _cells[Index(cell)] : new CellOccupant(CellUse.OutOfBounds, GameId.None);

        /// <summary>True when every given cell is inside and free.</summary>
        public bool AreFree(IEnumerable<Vector2Int> cells) => FirstTaken(cells, out _, out _) == false;

        /// <summary>The first cell that is outside or taken, and what is there. False when all are inside and free.</summary>
        public bool FirstTaken(IEnumerable<Vector2Int> cells, out Vector2Int cell, out CellOccupant occupant)
        {
            foreach (Vector2Int c in cells)
            {
                CellOccupant o = Get(c);
                if (!o.IsFree)
                {
                    cell = c;
                    occupant = o;
                    return true;
                }
            }
            cell = default;
            occupant = CellOccupant.Free;
            return false;
        }

        /// <summary>Marks free cells inside the grid (cells already taken keep their first owner). Returns how many were marked.</summary>
        public int Mark(IEnumerable<Vector2Int> cells, CellUse use, GameId owner)
        {
            if (use == CellUse.Free || use == CellUse.OutOfBounds)
            {
                throw new ArgumentException("Mark cells with what takes them up.", nameof(use));
            }
            int marked = 0;
            foreach (Vector2Int c in cells)
            {
                if (IsInside(c) && _cells[Index(c)].IsFree)
                {
                    _cells[Index(c)] = new CellOccupant(use, owner);
                    marked++;
                }
            }
            return marked;
        }

        /// <summary>
        /// Marks every cell that a rectangle on the ground touches (centre and size in metres, turned <paramref name="yawDegrees"/>
        /// clockwise seen from above). A cell counts when one of nine points across it (corners pulled in by 5 cm, edge middles, centre)
        /// lies inside the rectangle.
        /// </summary>
        public int MarkRectangle(Vector2 centerXZ, Vector2 sizeMeters, float yawDegrees, CellUse use, GameId owner) =>
            Mark(CellsUnderRectangle(centerXZ, sizeMeters, yawDegrees), use, owner);

        /// <summary>The cells inside the grid that a turned rectangle touches (see <see cref="MarkRectangle"/>).</summary>
        public List<Vector2Int> CellsUnderRectangle(Vector2 centerXZ, Vector2 sizeMeters, float yawDegrees)
        {
            var cells = new List<Vector2Int>();
            float reach = Mathf.Sqrt(sizeMeters.x * sizeMeters.x + sizeMeters.y * sizeMeters.y) / 2f;
            Vector2Int lo = WorldToCell(new Vector3(centerXZ.x - reach, 0f, centerXZ.y - reach));
            Vector2Int hi = WorldToCell(new Vector3(centerXZ.x + reach, 0f, centerXZ.y + reach));
            float rad = yawDegrees * Mathf.Deg2Rad;
            float cos = Mathf.Cos(rad);
            float sin = Mathf.Sin(rad);
            for (int z = Math.Max(lo.y, MinCell.y); z <= Math.Min(hi.y, MaxCell.y); z++)
            {
                for (int x = Math.Max(lo.x, MinCell.x); x <= Math.Min(hi.x, MaxCell.x); x++)
                {
                    if (Touches(new Vector2Int(x, z), centerXZ, sizeMeters / 2f, cos, sin))
                    {
                        cells.Add(new Vector2Int(x, z));
                    }
                }
            }
            return cells;
        }

        /// <summary>How many cells are taken up by <paramref name="use"/>.</summary>
        public int CountOf(CellUse use)
        {
            int n = 0;
            foreach (CellOccupant o in _cells)
            {
                if (o.Use == use)
                {
                    n++;
                }
            }
            return n;
        }

        /// <summary>How many cells belong to <paramref name="owner"/>.</summary>
        public int CountOwnedBy(GameId owner)
        {
            int n = 0;
            foreach (CellOccupant o in _cells)
            {
                if (o.Owner == owner && owner.IsValid)
                {
                    n++;
                }
            }
            return n;
        }

        /// <summary>Frees every cell taken by <paramref name="owner"/> as <paramref name="use"/> (STEP 096: a building moved or demolished). Returns how many.</summary>
        public int Unmark(GameId owner, CellUse use)
        {
            if (!owner.IsValid)
            {
                return 0;
            }
            int freed = 0;
            for (int i = 0; i < _cells.Length; i++)
            {
                if (_cells[i].Owner == owner && _cells[i].Use == use)
                {
                    _cells[i] = CellOccupant.Free;
                    freed++;
                }
            }
            return freed;
        }

        /// <summary>Frees every cell (before marking the mine again).</summary>
        public void Clear() => Array.Clear(_cells, 0, _cells.Length);

        private int Index(Vector2Int cell) => (cell.y - MinCell.y) * Size.x + (cell.x - MinCell.x);

        private static readonly float[] Samples = { 0.05f, 0.5f, 0.95f };

        // One of nine points across the cell inside the turned rectangle (half size h, yaw clockwise from above: local x east, z north).
        private static bool Touches(Vector2Int cell, Vector2 center, Vector2 half, float cos, float sin)
        {
            foreach (float fx in Samples)
            {
                foreach (float fz in Samples)
                {
                    float px = (cell.x + fx) * WorldScale.CellSize - center.x;
                    float pz = (cell.y + fz) * WorldScale.CellSize - center.y;
                    // Into the rectangle's own axes (undo the clockwise turn).
                    float lx = px * cos - pz * sin;
                    float lz = px * sin + pz * cos;
                    if (Mathf.Abs(lx) <= half.x && Mathf.Abs(lz) <= half.y)
                    {
                        return true;
                    }
                }
            }
            return false;
        }
    }
}
