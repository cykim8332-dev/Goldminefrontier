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
    /// STEP 095: nobody may be built over (the "someone is in the way" rule comes right after free cells and is asked about exactly
    /// the building's cells), the access point is the middle of the cell in front of the entrance, and buildings cut off from the
    /// road are found. (사람·차 위에 짓기 금지와 순서, 접근 지점, 도로와 끊긴 건물 찾기)
    /// </summary>
    public class AccessRulesTests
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

        private BuildingDefinition Card()
        {
            var card = ScriptableObject.CreateInstance<BuildingDefinition>();
            _made.Add(card);
            var so = new SerializedObject(card);
            so.FindProperty("_definitionId").stringValue = "building.test";
            so.FindProperty("_displayName").stringValue = "Test Post";
            so.FindProperty("_category").intValue = (int)BuildingCategory.GuardPost;
            so.FindProperty("_footprintCells").vector2IntValue = new Vector2Int(2, 2);
            so.FindProperty("_entranceCell").vector2IntValue = new Vector2Int(1, -1);
            so.FindProperty("_buildCost").longValue = 1000;
            so.ApplyModifiedPropertiesWithoutUndo();
            return card;
        }

        private static BuildGrid MineWithRoad()
        {
            BuildGrid grid = BuildGrid.Centered(60f);
            var road = new List<Vector2Int>();
            for (int x = -15; x <= 14; x++)
            {
                road.Add(new Vector2Int(x, 0));
            }
            grid.Mark(road, CellUse.Road, GameId.None);
            return grid;
        }

        private static readonly BuildingState[] None = new BuildingState[0];

        [Test]
        public void SomeoneInTheWay_IsRefused_AfterFreeCells_BeforeTheEntrance_ForExactlyTheBuildingsCells()
        {
            BuildGrid grid = MineWithRoad();
            BuildingDefinition card = Card();
            IReadOnlyList<Vector2Int> asked = null;
            PlacementCheck check = PlacementRules.Check(grid, None, card, new Vector2Int(0, 2), BuildingRotation.Deg0, 1000,
                cells => { asked = cells; return true; });
            Assert.AreEqual(PlacementResult.Occupied, check.Result);
            Assert.AreEqual(new Vector2Int(0, 2), check.Cell);
            CollectionAssert.AreEquivalent(new[] { new Vector2Int(0, 2), new Vector2Int(1, 2), new Vector2Int(0, 3), new Vector2Int(1, 3) }, asked);

            Assert.AreEqual(PlacementResult.Blocked,
                PlacementRules.Check(grid, None, card, new Vector2Int(0, -1), BuildingRotation.Deg0, 1000, _ => true).Result, "taken cells come first");
            Assert.AreEqual(PlacementResult.OutOfBounds,
                PlacementRules.Check(grid, None, card, new Vector2Int(14, 2), BuildingRotation.Deg0, 1000, _ => true).Result);
            // Entrance (1, 1)… blocked by a rock: with someone standing there the answer is still "someone is in the way".
            grid.Mark(new[] { new Vector2Int(1, 1) }, CellUse.Vein, GameId.None);
            Assert.AreEqual(PlacementResult.Occupied,
                PlacementRules.Check(grid, None, card, new Vector2Int(0, 2), BuildingRotation.Deg0, 0, _ => true).Result);
            Assert.AreEqual(PlacementResult.EntranceBlocked,
                PlacementRules.Check(grid, None, card, new Vector2Int(0, 2), BuildingRotation.Deg0, 0, _ => false).Result, "nobody there");
            Assert.AreEqual(PlacementResult.EntranceBlocked,
                PlacementRules.Check(grid, None, card, new Vector2Int(0, 2), BuildingRotation.Deg0, 0).Result, "no occupancy check = nobody");

            Assert.AreEqual("someone is in the way", BuildFormat.ReasonText(new PlacementCheck(PlacementResult.Occupied, new Vector2Int(0, 2))));
        }

        [Test]
        public void AccessPoint_IsTheMiddleOfTheCellInFrontOfTheEntrance_AndCutOffBuildingsAreFound()
        {
            BuildGrid grid = MineWithRoad();
            BuildingDefinition card = Card();
            var registry = new BuildingRegistry(id => card);
            Assert.AreEqual(BuildingResult.Success,
                registry.TryAdd(new GameId(EntityKind.Building, 1), card, new Vector2Int(4, 4), BuildingRotation.Deg0, GameId.None, out BuildingState near));
            Assert.AreEqual(BuildingResult.Success,
                registry.TryAdd(new GameId(EntityKind.Building, 2), card, new Vector2Int(-10, 8), BuildingRotation.Deg180, GameId.None, out BuildingState far));
            foreach (BuildingState b in registry.Buildings)
            {
                grid.Mark(BuildGrid.FootprintCells(b.Cell, card.FootprintCells, b.Rotation), CellUse.Building, b.Id);
            }

            Vector3 access = ConstructionSystem.AccessPointOf(near);
            Assert.AreEqual(new Vector2Int(5, 3), near.EntranceCell);
            Assert.AreEqual(BuildGrid.CellCenter(new Vector2Int(5, 3)), access);
            Assert.AreEqual(0f, access.y, "on the ground");

            Assert.IsEmpty(RoadAccess.CutOff(grid, registry.Buildings), "both reach the road");

            // Wall the far building's entrance in: a ring of rock around the cell in front of it.
            Vector2Int door = far.EntranceCell;
            var ring = new List<Vector2Int>();
            foreach (Vector2Int step in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
            {
                Vector2Int c = door + step;
                if (grid.Get(c).IsFree)
                {
                    ring.Add(c);
                }
            }
            grid.Mark(ring, CellUse.Vein, GameId.None);
            List<BuildingState> cut = RoadAccess.CutOff(grid, registry.Buildings);
            Assert.AreEqual(1, cut.Count);
            Assert.AreEqual(far.Id, cut[0].Id);
            Assert.IsEmpty(RoadAccess.CutOff(null, registry.Buildings));
        }
    }
}
