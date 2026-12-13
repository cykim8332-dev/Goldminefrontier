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
    /// STEP 093: the placement rules in their order — outside, taken cells, the entrance cell, a way from the entrance to the road,
    /// not cutting another building's way (only a way it had), and money (exact money is enough) — plus touching buildings, a turned
    /// entrance, the texts, and that checking changes nothing. (설치 규칙 6가지와 순서, 붙여 짓기, 회전 입구, 글자, 검사는 아무것도 안 바꿈)
    /// </summary>
    public class PlacementRulesTests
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

        /// <summary>A 2 × 2 card costing $1,000 with its entrance in front of the south side's middle (0, -1) → cell (1, -1).</summary>
        private BuildingDefinition Card(long cost = 1000, string name = "Test Post")
        {
            var card = ScriptableObject.CreateInstance<BuildingDefinition>();
            _made.Add(card);
            var so = new SerializedObject(card);
            so.FindProperty("_definitionId").stringValue = "building.test";
            so.FindProperty("_displayName").stringValue = name;
            so.FindProperty("_category").intValue = (int)BuildingCategory.GuardPost;
            so.FindProperty("_footprintCells").vector2IntValue = new Vector2Int(2, 2);
            so.FindProperty("_entranceCell").vector2IntValue = new Vector2Int(1, -1);
            so.FindProperty("_buildCost").longValue = cost;
            so.ApplyModifiedPropertiesWithoutUndo();
            return card;
        }

        /// <summary>A 30 × 30 mine with an east-west road on row z = 0.</summary>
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
        public void FreeSpotNearTheRoad_WithEnoughMoney_CanBePlaced_AndCheckingChangesNothing()
        {
            BuildGrid grid = MineWithRoad();
            BuildingDefinition card = Card();
            int free = grid.CountOf(CellUse.Free);
            PlacementCheck check = PlacementRules.Check(grid, None, card, new Vector2Int(0, 2), BuildingRotation.Deg0, 1000);
            Assert.IsTrue(check.IsOk, check.ToString());
            Assert.AreEqual(free, grid.CountOf(CellUse.Free), "a check marks nothing");
            Assert.IsTrue(PlacementRules.Check(grid, None, card, new Vector2Int(0, -12), BuildingRotation.Deg0, 1000).IsOk,
                "far from the road is fine while free ground leads there");
        }

        [Test]
        public void Rules_AnswerTheFirstOneBroken()
        {
            BuildGrid grid = MineWithRoad();
            BuildingDefinition card = Card();
            var vault = new GameId(EntityKind.Building, 4);
            grid.Mark(BuildGrid.FootprintCells(new Vector2Int(5, 5), new Vector2Int(2, 2), BuildingRotation.Deg0), CellUse.Building, vault);

            PlacementCheck outside = PlacementRules.Check(grid, None, card, new Vector2Int(14, 5), BuildingRotation.Deg0, 0);
            Assert.AreEqual(PlacementResult.OutOfBounds, outside.Result, "outside comes before money");

            PlacementCheck taken = PlacementRules.Check(grid, None, card, new Vector2Int(6, 6), BuildingRotation.Deg0, 1000);
            Assert.AreEqual(PlacementResult.Blocked, taken.Result);
            Assert.AreEqual(vault, taken.Blocker.Owner);

            PlacementCheck onRoad = PlacementRules.Check(grid, None, card, new Vector2Int(0, -1), BuildingRotation.Deg0, 1000);
            Assert.AreEqual(PlacementResult.Blocked, onRoad.Result);
            Assert.AreEqual(CellUse.Road, onRoad.Blocker.Use);

            // Right above the vault: its entrance (6, 6) is a vault cell.
            PlacementCheck door = PlacementRules.Check(grid, None, card, new Vector2Int(5, 7), BuildingRotation.Deg0, 1000);
            Assert.AreEqual(PlacementResult.EntranceBlocked, door.Result);
            Assert.AreEqual(new Vector2Int(6, 6), door.Cell);
            Assert.AreEqual(CellUse.Building, door.Blocker.Use);

            // The entrance faces the wall: (1, -16) is outside the mine.
            Assert.AreEqual(PlacementResult.EntranceBlocked,
                PlacementRules.Check(grid, None, card, new Vector2Int(0, -15), BuildingRotation.Deg0, 1000).Result);

            PlacementCheck money = PlacementRules.Check(grid, None, card, new Vector2Int(0, 2), BuildingRotation.Deg0, 999);
            Assert.AreEqual(PlacementResult.NotEnoughMoney, money.Result);
            Assert.AreEqual(1, money.Shortfall, "$1 short");
        }

        [Test]
        public void NoWayToTheRoad_IsRefused_ButTouchingBuildingsAreFine()
        {
            BuildGrid grid = MineWithRoad();
            BuildingDefinition card = Card();
            // A closed pocket north of the road: a ring of building cells around (-10..-7, 6..9).
            var ring = new List<Vector2Int>();
            for (int x = -11; x <= -6; x++)
            {
                ring.Add(new Vector2Int(x, 5));
                ring.Add(new Vector2Int(x, 10));
            }
            for (int z = 6; z <= 9; z++)
            {
                ring.Add(new Vector2Int(-11, z));
                ring.Add(new Vector2Int(-6, z));
            }
            grid.Mark(ring, CellUse.Vein, new GameId(EntityKind.OreVein, 1));
            PlacementCheck pocket = PlacementRules.Check(grid, None, card, new Vector2Int(-9, 8), BuildingRotation.Deg0, 1000);
            Assert.AreEqual(PlacementResult.NoRoadAccess, pocket.Result, pocket.ToString());
            Assert.AreEqual(new Vector2Int(-8, 7), pocket.Cell, "about the entrance");

            // Touching another building wall to wall is fine while the entrances stay open.
            grid.Mark(BuildGrid.FootprintCells(new Vector2Int(0, 2), new Vector2Int(2, 2), BuildingRotation.Deg0), CellUse.Building,
                new GameId(EntityKind.Building, 1));
            Assert.IsTrue(PlacementRules.Check(grid, None, card, new Vector2Int(2, 2), BuildingRotation.Deg0, 1000).IsOk, "east wall on west wall");
        }

        [Test]
        public void CuttingAnotherBuildingsWay_IsRefused_OnlyWhenItHadOne()
        {
            BuildingDefinition card = Card();
            var registry = new BuildingRegistry(id => id == "building.test" ? card : null);
            Assert.AreEqual(BuildingResult.Success, registry.TryAdd(new GameId(EntityKind.Building, 1), card, new Vector2Int(4, 5),
                BuildingRotation.Deg0, GameId.None, out BuildingState other));
            Assert.AreEqual(new Vector2Int(5, 4), other.EntranceCell);

            // The other building (4..5, 5..6) opens into a corridor 2 cells wide (x = 4..5, z = 1..4) between walls at x = 3 and x = 6.
            BuildGrid grid = CorridorMine(other);
            Assert.IsTrue(RoadAccess.ReachesRoad(grid, other.EntranceCell));

            // A new building filling the corridor at (4..5, 2..3): its own entrance (5, 1) is on the road side, but the other one is cut off.
            PlacementCheck cut = PlacementRules.Check(grid, registry.Buildings, card, new Vector2Int(4, 2), BuildingRotation.Deg0, 1000);
            Assert.AreEqual(PlacementResult.BlocksEntrance, cut.Result, cut.ToString());
            Assert.AreSame(other, cut.BlockedBuilding);
            Assert.AreEqual(new Vector2Int(5, 4), cut.Cell);

            // A building that never had a way is not blamed.
            BuildGrid sealedOff = CorridorMine(other);
            sealedOff.Mark(new[] { new Vector2Int(5, 4) }, CellUse.Vein, new GameId(EntityKind.OreVein, 3));
            Assert.IsFalse(RoadAccess.ReachesRoad(sealedOff, other.EntranceCell));
            Assert.IsTrue(PlacementRules.Check(sealedOff, registry.Buildings, card, new Vector2Int(4, 2), BuildingRotation.Deg0, 1000).IsOk);
        }

        private static BuildGrid CorridorMine(BuildingState other)
        {
            BuildGrid grid = MineWithRoad();
            grid.Mark(BuildGrid.FootprintCells(other.Cell, other.Card.FootprintCells, other.Rotation), CellUse.Building, other.Id);
            var walls = new List<Vector2Int>();
            for (int z = 1; z <= 6; z++)
            {
                walls.Add(new Vector2Int(3, z));
                walls.Add(new Vector2Int(6, z));
            }
            grid.Mark(walls, CellUse.Vein, new GameId(EntityKind.OreVein, 2));
            return grid;
        }

        [Test]
        public void TurnedBuilding_IsCheckedAtItsTurnedEntrance()
        {
            BuildGrid grid = MineWithRoad();
            BuildingDefinition card = Card();
            // Turned 90°: the entrance is west of the lower-left cell's row 0 → cell (origin.x - 1, origin.y + 0).
            Vector2Int origin = new Vector2Int(0, 5);
            Assert.AreEqual(new Vector2Int(-1, 5), origin + BuildingFootprint.Turn(card.FootprintCells, card.EntranceCell, BuildingRotation.Deg90));
            grid.Mark(new[] { new Vector2Int(-1, 5) }, CellUse.Vein, new GameId(EntityKind.OreVein, 1));
            Assert.AreEqual(PlacementResult.EntranceBlocked, PlacementRules.Check(grid, None, card, origin, BuildingRotation.Deg90, 1000).Result);
            Assert.IsTrue(PlacementRules.Check(grid, None, card, origin, BuildingRotation.Deg0, 1000).IsOk, "facing south it is fine");
        }

        [Test]
        public void Texts_TellTheReason()
        {
            BuildingDefinition card = Card(name: "Basic Gold Vault");
            var registry = new BuildingRegistry(id => card);
            registry.TryAdd(new GameId(EntityKind.Building, 4), card, Vector2Int.zero, BuildingRotation.Deg0, GameId.None, out BuildingState other);
            Assert.AreEqual("can be placed here", BuildFormat.ReasonText(PlacementCheck.Ok));
            Assert.AreEqual("the entrance is blocked", BuildFormat.ReasonText(new PlacementCheck(PlacementResult.EntranceBlocked)));
            Assert.AreEqual("no way to the road", BuildFormat.ReasonText(new PlacementCheck(PlacementResult.NoRoadAccess)));
            Assert.AreEqual("blocks the way to Basic Gold Vault",
                BuildFormat.ReasonText(new PlacementCheck(PlacementResult.BlocksEntrance, blockedBuilding: other)));
            Assert.AreEqual("not enough money ($1,200 more)",
                BuildFormat.ReasonText(new PlacementCheck(PlacementResult.NotEnoughMoney, shortfall: 1200)));
            Assert.AreEqual("outside the mine",
                BuildFormat.ReasonText(new PlacementCheck(PlacementResult.OutOfBounds, blocker: new CellOccupant(CellUse.OutOfBounds, GameId.None))));
        }
    }
}
