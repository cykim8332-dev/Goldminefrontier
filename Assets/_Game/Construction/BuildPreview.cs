using System;
using System.Collections.Generic;
using GoldMineFrontier.Data;
using UnityEngine;

namespace GoldMineFrontier.Construction
{
    /// <summary>
    /// A building being placed but not built yet (STEP 092): its card, lower-left cell and facing, kept on the build grid. It only tells
    /// whether its cells are free and inside the mine (developer decision: the grid alone decides green / red now; money, roads and
    /// access are checked in STEP 093). Nothing in the game changes until it is built (STEP 094).
    /// (건설 미리보기: 카드·칸·방향, 격자 칸이 모두 비어 있고 광산 안이면 설치 가능)
    /// </summary>
    public sealed class BuildPreview
    {
        private readonly BuildGrid _grid;
        private List<Vector2Int> _cells = new List<Vector2Int>();

        public BuildPreview(BuildGrid grid, BuildingDefinition card, Vector2Int originCell, BuildingRotation rotation = BuildingRotation.Deg0)
        {
            _grid = grid ?? throw new ArgumentNullException(nameof(grid));
            Card = card != null ? card : throw new ArgumentNullException(nameof(card));
            Rotation = rotation;
            MoveTo(originCell);
        }

        /// <summary>The building card being placed.</summary>
        public BuildingDefinition Card { get; }

        /// <summary>The lower-left cell of the turned building.</summary>
        public Vector2Int OriginCell { get; private set; }

        /// <summary>The facing (quarter turns).</summary>
        public BuildingRotation Rotation { get; private set; }

        /// <summary>Size in cells after turning.</summary>
        public Vector2Int Size => BuildingFootprint.Size(Card.FootprintCells, Rotation);

        /// <summary>The cell just outside the entrance side.</summary>
        public Vector2Int EntranceCell => OriginCell + BuildingFootprint.Turn(Card.FootprintCells, Card.EntranceCell, Rotation);

        /// <summary>The cells the building would take.</summary>
        public IReadOnlyList<Vector2Int> Cells => _cells;

        /// <summary>True when every cell is inside the mine and free.</summary>
        public bool CanPlace { get; private set; }

        /// <summary>What blocks the first blocked cell (OutOfBounds outside the mine); Free when it can be placed.</summary>
        public CellOccupant Blocker { get; private set; }

        /// <summary>The first blocked cell (meaningless when it can be placed).</summary>
        public Vector2Int BlockedCell { get; private set; }

        /// <summary>World position (x, 0, z) of the building's centre.</summary>
        public Vector3 WorldCenter
        {
            get
            {
                Vector2 c = BuildingFootprint.CenterOf(OriginCell, Size);
                return new Vector3(c.x, 0f, c.y);
            }
        }

        /// <summary>Puts the lower-left corner on a cell. Returns true if the place changed.</summary>
        public bool MoveTo(Vector2Int originCell)
        {
            bool changed = originCell != OriginCell || _cells.Count == 0;
            OriginCell = originCell;
            Refresh();
            return changed;
        }

        /// <summary>Puts the building's centre as near as the cells allow to a world point (x, z).</summary>
        public bool MoveCenterTo(Vector3 world) => MoveTo(BuildingFootprint.OriginCellAt(new Vector2(world.x, world.z), Size));

        /// <summary>Turns a quarter turn clockwise (seen from above), keeping the centre where it was as far as the cells allow.</summary>
        public void Rotate()
        {
            Vector3 center = WorldCenter;
            Rotation = (BuildingRotation)(((int)Rotation + 1) % 4);
            MoveCenterTo(center);
        }

        /// <summary>Checks the cells again (call after the grid changed).</summary>
        public void Refresh()
        {
            _cells = BuildGrid.FootprintCells(OriginCell, Card.FootprintCells, Rotation);
            if (_grid.FirstTaken(_cells, out Vector2Int cell, out CellOccupant what))
            {
                CanPlace = false;
                BlockedCell = cell;
                Blocker = what;
            }
            else
            {
                CanPlace = true;
                BlockedCell = OriginCell;
                Blocker = CellOccupant.Free;
            }
        }

        public override string ToString() => Card.DisplayName + " at " + OriginCell + ", " + (int)Rotation * 90 + "°: "
            + (CanPlace ? "can be placed" : "blocked by " + Blocker + " at " + BlockedCell);
    }
}
