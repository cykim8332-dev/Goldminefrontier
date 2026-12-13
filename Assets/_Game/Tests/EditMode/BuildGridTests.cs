using GoldMineFrontier.Construction;
using GoldMineFrontier.Core;
using NUnit.Framework;
using UnityEngine;

namespace GoldMineFrontier.Tests.EditMode
{
    /// <summary>
    /// STEP 091: the hidden build grid — size and bounds of the 60 m mine (30 × 30 cells from (-15, -15)), world ↔ cell, the cells of a
    /// turned building, marking what takes a cell (first owner kept), and the cells under straight and turned rectangles.
    /// (숨겨진 건설 격자: 크기·경계·좌표 변환·회전 점유 칸·점유 표시·사각형 아래 칸)
    /// </summary>
    public class BuildGridTests
    {
        [Test]
        public void MineGrid_Is30By30_FromMinus15()
        {
            BuildGrid grid = BuildGrid.Centered(60f);
            Assert.AreEqual(new Vector2Int(30, 30), grid.Size);
            Assert.AreEqual(new Vector2Int(-15, -15), grid.MinCell);
            Assert.AreEqual(new Vector2Int(14, 14), grid.MaxCell);
            Assert.AreEqual(900, grid.CellCount);
            Assert.AreEqual(900, grid.CountOf(CellUse.Free));
            Assert.IsTrue(grid.IsInside(new Vector2Int(-15, 14)));
            Assert.IsFalse(grid.IsInside(new Vector2Int(15, 0)));
            Assert.IsFalse(grid.IsInside(new Vector2Int(0, -16)));
            Assert.IsTrue(grid.IsInside(new Vector2Int(13, 13), new Vector2Int(2, 2)), "touches the north-east wall");
            Assert.IsFalse(grid.IsInside(new Vector2Int(14, 13), new Vector2Int(2, 2)), "one cell past the wall");
            Assert.AreEqual(CellUse.OutOfBounds, grid.Get(new Vector2Int(20, 0)).Use);
            Assert.Throws<System.ArgumentOutOfRangeException>(() => new BuildGrid(Vector2Int.zero, new Vector2Int(0, 3)));
        }

        [Test]
        public void WorldPositions_AndCells_ConvertBothWays()
        {
            Assert.AreEqual(new Vector2Int(0, 0), BuildGrid.WorldToCell(new Vector3(0.1f, 5f, 0.1f)));
            Assert.AreEqual(new Vector2Int(-1, -1), BuildGrid.WorldToCell(new Vector3(-0.1f, 0f, -0.1f)));
            Assert.AreEqual(new Vector2Int(1, 0), BuildGrid.WorldToCell(new Vector3(2f, 0f, 0f)), "a point on a line belongs to the cell north-east of it");
            Assert.AreEqual(new Vector2Int(14, -15), BuildGrid.WorldToCell(new Vector3(29.9f, 0f, -29.9f)));
            Assert.AreEqual(new Vector3(1f, 0f, 1f), BuildGrid.CellCenter(Vector2Int.zero));
            Assert.AreEqual(new Vector3(-29f, 0f, 29f), BuildGrid.CellCenter(new Vector2Int(-15, 14)));
            for (int x = -15; x <= 14; x += 7)
            {
                for (int z = -15; z <= 14; z += 5)
                {
                    var cell = new Vector2Int(x, z);
                    Assert.AreEqual(cell, BuildGrid.WorldToCell(BuildGrid.CellCenter(cell)));
                }
            }
        }

        [Test]
        public void TurnedBuilding_CoversItsTurnedRectangle()
        {
            var footprint = new Vector2Int(4, 3);
            var straight = BuildGrid.FootprintCells(new Vector2Int(-3, -9), footprint, BuildingRotation.Deg0);
            Assert.AreEqual(12, straight.Count);
            CollectionAssert.Contains(straight, new Vector2Int(0, -7), "top-right of 4 × 3");
            CollectionAssert.DoesNotContain(straight, new Vector2Int(-3, -6));
            var turned = BuildGrid.FootprintCells(new Vector2Int(-3, -9), footprint, BuildingRotation.Deg90);
            Assert.AreEqual(12, turned.Count);
            CollectionAssert.Contains(turned, new Vector2Int(-1, -6), "top-right of 3 × 4");
            CollectionAssert.DoesNotContain(turned, new Vector2Int(0, -9), "no longer 4 wide");
            CollectionAssert.AreEquivalent(straight, BuildGrid.FootprintCells(new Vector2Int(-3, -9), footprint, BuildingRotation.Deg180));
            CollectionAssert.AreEquivalent(turned, BuildGrid.FootprintCells(new Vector2Int(-3, -9), footprint, BuildingRotation.Deg270));
        }

        [Test]
        public void Marking_KeepsTheFirstOwner_AndTellsWhatBlocks()
        {
            BuildGrid grid = BuildGrid.Centered(60f);
            var vault = new GameId(EntityKind.Building, 4);
            var vein = new GameId(EntityKind.OreVein, 2);
            var cells = BuildGrid.FootprintCells(new Vector2Int(5, -10), new Vector2Int(2, 2), BuildingRotation.Deg0);
            Assert.IsTrue(grid.AreFree(cells));
            Assert.AreEqual(4, grid.Mark(cells, CellUse.Building, vault));
            Assert.AreEqual(0, grid.Mark(cells, CellUse.Vein, vein), "taken cells keep their first owner");
            Assert.AreEqual(new CellOccupant(CellUse.Building, vault).ToString(), grid.Get(new Vector2Int(6, -9)).ToString());
            Assert.AreEqual(4, grid.CountOwnedBy(vault));
            Assert.AreEqual(4, grid.CountOf(CellUse.Building));

            var overlapping = BuildGrid.FootprintCells(new Vector2Int(6, -11), new Vector2Int(2, 2), BuildingRotation.Deg0);
            Assert.IsFalse(grid.AreFree(overlapping));
            Assert.IsTrue(grid.FirstTaken(overlapping, out Vector2Int at, out CellOccupant what));
            Assert.AreEqual(new Vector2Int(6, -10), at);
            Assert.AreEqual(CellUse.Building, what.Use);
            Assert.AreEqual(vault, what.Owner);
            Assert.IsTrue(grid.FirstTaken(new[] { new Vector2Int(14, 0), new Vector2Int(15, 0) }, out at, out what), "outside the mine");
            Assert.AreEqual(CellUse.OutOfBounds, what.Use);

            Assert.AreEqual(1, grid.Mark(new[] { new Vector2Int(14, 14), new Vector2Int(15, 15) }, CellUse.Road, GameId.None), "outside cells are skipped");
            Assert.Throws<System.ArgumentException>(() => grid.Mark(cells, CellUse.Free, GameId.None));
            grid.Clear();
            Assert.AreEqual(900, grid.CountOf(CellUse.Free));
        }

        [Test]
        public void Rectangles_MarkTheCellsTheyTouch_StraightOrTurned()
        {
            BuildGrid grid = BuildGrid.Centered(60f);
            Assert.AreEqual(4, grid.CellsUnderRectangle(new Vector2(2f, 2f), new Vector2(4f, 4f), 0f).Count, "on the lines: exactly 2 × 2 cells");
            Assert.AreEqual(9, grid.CellsUnderRectangle(new Vector2(1f, 1f), new Vector2(4f, 4f), 0f).Count, "half a cell off: 3 × 3");

            var lying = grid.CellsUnderRectangle(Vector2.zero, new Vector2(2f, 10f), 90f); // 10 m long, turned east-west
            Assert.AreEqual(12, lying.Count);
            CollectionAssert.Contains(lying, new Vector2Int(-3, 0));
            CollectionAssert.Contains(lying, new Vector2Int(2, -1));
            CollectionAssert.DoesNotContain(lying, new Vector2Int(0, 1));
            var standing = grid.CellsUnderRectangle(Vector2.zero, new Vector2(2f, 10f), 0f);
            Assert.AreEqual(12, standing.Count);
            CollectionAssert.Contains(standing, new Vector2Int(0, -3));
            CollectionAssert.DoesNotContain(standing, new Vector2Int(1, 0));

            var diagonal = grid.CellsUnderRectangle(Vector2.zero, new Vector2(2f, 10f), 45f);
            CollectionAssert.Contains(diagonal, new Vector2Int(1, 1), "north-east along the diagonal");
            CollectionAssert.Contains(diagonal, new Vector2Int(-2, -2));
            CollectionAssert.DoesNotContain(diagonal, new Vector2Int(2, -3), "far off the diagonal");

            Assert.AreEqual(0, grid.CellsUnderRectangle(new Vector2(100f, 100f), new Vector2(4f, 4f), 0f).Count, "outside the mine");
            Assert.AreEqual(9, grid.MarkRectangle(new Vector2(1f, 1f), new Vector2(4f, 4f), 0f, CellUse.TestSpace, GameId.None));
        }
    }
}
