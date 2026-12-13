using System;
using System.Collections.Generic;
using GoldMineFrontier.Data;
using UnityEngine;

namespace GoldMineFrontier.Construction
{
    /// <summary>
    /// A building being placed but not built yet (STEP 092): its card, lower-left cell and facing, kept on the build grid. After every
    /// move or turn it asks its checker whether it can be placed (STEP 093: in game every placement rule — cells, entrance, road
    /// access, other buildings' ways, money). Nothing in the game changes until it is built (STEP 094, ConstructionSystem.TryBuild).
    /// (건설 미리보기: 카드·칸·방향, 움직일 때마다 설치 검사)
    /// </summary>
    public sealed class BuildPreview
    {
        /// <summary>Answers the placement check for a card, lower-left cell and facing.</summary>
        public delegate PlacementCheck Checker(BuildingDefinition card, Vector2Int origin, BuildingRotation rotation);

        private readonly Checker _check;
        private List<Vector2Int> _cells = new List<Vector2Int>();

        /// <summary>A preview checked by the grid cells only (inside the mine, every cell free — STEP 092).</summary>
        public BuildPreview(BuildGrid grid, BuildingDefinition card, Vector2Int originCell, BuildingRotation rotation = BuildingRotation.Deg0)
            : this(CellsOnly(grid), card, originCell, rotation)
        {
        }

        /// <summary>A preview checked by the given checker (in game: every placement rule, <see cref="ConstructionSystem.CheckPlacement"/>).</summary>
        public BuildPreview(Checker check, BuildingDefinition card, Vector2Int originCell, BuildingRotation rotation = BuildingRotation.Deg0)
        {
            _check = check ?? throw new ArgumentNullException(nameof(check));
            Card = card != null ? card : throw new ArgumentNullException(nameof(card));
            Rotation = rotation;
            MoveTo(originCell);
        }

        private static Checker CellsOnly(BuildGrid grid)
        {
            if (grid == null)
            {
                throw new ArgumentNullException(nameof(grid));
            }
            return (card, origin, rotation) => PlacementRules.CheckCells(grid, card, origin, rotation);
        }

        /// <summary>The last answer of the placement check (STEP 093).</summary>
        public PlacementCheck Check { get; private set; }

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

        /// <summary>True when the placement check passes.</summary>
        public bool CanPlace => Check.IsOk;

        /// <summary>What takes the cell the check is about (OutOfBounds outside the mine); Free when not about a cell.</summary>
        public CellOccupant Blocker => Check.Blocker;

        /// <summary>The cell the check is about (meaningless when it can be placed).</summary>
        public Vector2Int BlockedCell => Check.Cell;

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
            Check = _check(Card, OriginCell, Rotation);
        }

        public override string ToString() => Card.DisplayName + " at " + OriginCell + ", " + (int)Rotation * 90 + "°: " + Check;
    }
}
