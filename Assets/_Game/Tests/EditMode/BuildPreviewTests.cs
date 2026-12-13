using System.Collections.Generic;
using GoldMineFrontier.Construction;
using GoldMineFrontier.Core;
using GoldMineFrontier.Data;
using GoldMineFrontier.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace GoldMineFrontier.Tests.EditMode
{
    /// <summary>
    /// STEP 092: the building preview on the build grid — it snaps to cells, turns (size and entrance turn with it, centre kept), and is
    /// green only when every cell is free and inside the mine (buildings, veins, roads, parking … or the wall make it red), and the texts.
    /// (건설 미리보기: 칸 맞춤·회전·설치 가능 판단·글자)
    /// </summary>
    public class BuildPreviewTests
    {
        private readonly List<Object> _made = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (Object o in _made)
            {
                Object.DestroyImmediate(o);
            }
            _made.Clear();
        }

        private BuildingDefinition Card(Vector2Int footprint)
        {
            var card = ScriptableObject.CreateInstance<BuildingDefinition>();
            _made.Add(card);
            var so = new SerializedObject(card);
            so.FindProperty("_definitionId").stringValue = "building.test";
            so.FindProperty("_displayName").stringValue = "Test Plant";
            so.FindProperty("_category").intValue = (int)BuildingCategory.GoldProcessing;
            so.FindProperty("_footprintCells").vector2IntValue = footprint;
            so.FindProperty("_entranceCell").vector2IntValue = new Vector2Int(footprint.x / 2, -1);
            so.FindProperty("_buildCost").longValue = 4000;
            so.FindProperty("_operatingCostPerDay").longValue = 15;
            so.ApplyModifiedPropertiesWithoutUndo();
            return card;
        }

        [Test]
        public void Preview_SnapsToCells_AndKeepsItsCentreWhenTurned()
        {
            BuildGrid grid = BuildGrid.Centered(60f);
            var preview = new BuildPreview(grid, Card(new Vector2Int(4, 3)), new Vector2Int(0, 0));
            Assert.AreEqual(new Vector2Int(4, 3), preview.Size);
            Assert.AreEqual(12, preview.Cells.Count);
            Assert.AreEqual(new Vector3(4f, 0f, 3f), preview.WorldCenter);
            Assert.AreEqual(new Vector2Int(2, -1), preview.EntranceCell, "south side, middle");

            Assert.IsTrue(preview.MoveCenterTo(new Vector3(10.7f, 0f, -5.2f)));
            Assert.AreEqual(new Vector2Int(3, -4), preview.OriginCell, "centre (10.7, -5.2) → 8 × 6 m box from (6, -8)");
            Assert.IsFalse(preview.MoveCenterTo(new Vector3(10.4f, 0f, -5.4f)), "a little move inside the same cell changes nothing");

            Vector3 before = preview.WorldCenter;
            preview.Rotate();
            Assert.AreEqual(BuildingRotation.Deg90, preview.Rotation);
            Assert.AreEqual(new Vector2Int(3, 4), preview.Size);
            Assert.LessOrEqual(Vector3.Distance(before, preview.WorldCenter), 1.5f, "about where it was");
            Assert.AreEqual(-1, preview.EntranceCell.x - preview.OriginCell.x, "the entrance turned to the west side");
            preview.Rotate();
            preview.Rotate();
            preview.Rotate();
            Assert.AreEqual(BuildingRotation.Deg0, preview.Rotation, "four turns are a full circle");
        }

        [Test]
        public void Preview_IsGreenOnlyOnFreeCellsInsideTheMine()
        {
            BuildGrid grid = BuildGrid.Centered(60f);
            var vault = new GameId(EntityKind.Building, 4);
            grid.Mark(BuildGrid.FootprintCells(new Vector2Int(5, -10), new Vector2Int(2, 2), BuildingRotation.Deg0), CellUse.Building, vault);
            grid.Mark(new[] { new Vector2Int(0, 5) }, CellUse.Road, GameId.None);
            var preview = new BuildPreview(grid, Card(new Vector2Int(2, 2)), new Vector2Int(-12, -12));
            Assert.IsTrue(preview.CanPlace, preview.ToString());
            Assert.IsTrue(preview.Blocker.IsFree);

            preview.MoveTo(new Vector2Int(4, -11)); // overlaps the vault by one cell
            Assert.IsFalse(preview.CanPlace);
            Assert.AreEqual(CellUse.Building, preview.Blocker.Use);
            Assert.AreEqual(vault, preview.Blocker.Owner);
            Assert.AreEqual(new Vector2Int(5, -10), preview.BlockedCell);

            preview.MoveTo(new Vector2Int(-1, 4));
            Assert.AreEqual(CellUse.Road, preview.Blocker.Use);

            preview.MoveTo(new Vector2Int(13, 13)); // touches the north-east wall from inside
            Assert.IsTrue(preview.CanPlace);
            preview.MoveTo(new Vector2Int(14, 13));
            Assert.IsFalse(preview.CanPlace);
            Assert.AreEqual(CellUse.OutOfBounds, preview.Blocker.Use);

            preview.MoveTo(new Vector2Int(0, 0));
            grid.Mark(new[] { new Vector2Int(1, 1) }, CellUse.Vein, new GameId(EntityKind.OreVein, 1));
            Assert.IsTrue(preview.CanPlace, "not checked again until asked");
            preview.Refresh();
            Assert.IsFalse(preview.CanPlace);
            Assert.AreEqual(CellUse.Vein, preview.Blocker.Use);
        }

        [Test]
        public void Texts_SayWhatIsInTheWay()
        {
            BuildGrid grid = BuildGrid.Centered(60f);
            BuildingDefinition card = Card(new Vector2Int(4, 3));
            Assert.AreEqual("Cost $4,000\nSize 4 x 3 cells\nUpkeep $15 / day", BuildFormat.InfoText(card));
            var preview = new BuildPreview(grid, card, new Vector2Int(0, 0));
            Assert.AreEqual("Test Plant: can be placed here", BuildFormat.StatusText(preview));
            preview.MoveTo(new Vector2Int(20, 0));
            Assert.AreEqual("Test Plant: outside the mine", BuildFormat.StatusText(preview));
            Assert.AreEqual("the truck road is in the way", BuildFormat.BlockerText(CellUse.Road));
            Assert.AreEqual("too close to a vein's work spots", BuildFormat.BlockerText(CellUse.VeinWork));
        }
    }
}
