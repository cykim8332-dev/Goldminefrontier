using System.Collections.Generic;
using GoldMineFrontier.Construction;
using GoldMineFrontier.Core;
using GoldMineFrontier.Data;
using GoldMineFrontier.Economy;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace GoldMineFrontier.Tests.EditMode
{
    /// <summary>
    /// STEP 090: building cards (entrance, upgrade fields) and the building list kept apart from them — turned size and entrance,
    /// grid cells, adding, refusing, saving and the new-game list, and the daily building costs from the list.
    /// (건물 설정·현재 상태 분리: 회전·입구·격자, 목록 추가·거절, 저장, 새 게임, 시설 운영비)
    /// </summary>
    public class BuildingTests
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

        private BuildingDefinition Card(string id, Vector2Int footprint, Vector2Int entrance, long costPerDay = 10, int maxLevel = 0,
            BuildingCategory category = BuildingCategory.GuardPost)
        {
            var card = ScriptableObject.CreateInstance<BuildingDefinition>();
            _made.Add(card);
            var so = new SerializedObject(card);
            so.FindProperty("_definitionId").stringValue = id;
            so.FindProperty("_displayName").stringValue = id;
            so.FindProperty("_category").intValue = (int)category;
            so.FindProperty("_footprintCells").vector2IntValue = footprint;
            so.FindProperty("_entranceCell").vector2IntValue = entrance;
            so.FindProperty("_operatingCostPerDay").longValue = costPerDay;
            so.FindProperty("_maxUpgradeLevel").intValue = maxLevel;
            so.FindProperty("_storageCapacity").floatValue = 100f; // storing kinds need some
            so.ApplyModifiedPropertiesWithoutUndo();
            return card;
        }

        private static GameId B(long n) => new GameId(EntityKind.Building, n);

        private BuildingRegistry Registry(params BuildingDefinition[] cards)
        {
            var byId = new Dictionary<string, BuildingDefinition>();
            foreach (BuildingDefinition c in cards)
            {
                byId[c.DefinitionId] = c;
            }
            return new BuildingRegistry(id => byId.TryGetValue(id, out BuildingDefinition c) ? c : null);
        }

        [Test]
        public void Card_Entrance_MustTouchOneSideFromOutside_AndUpgradeEntriesMatchTheMaxLevel()
        {
            Assert.IsEmpty(Card("building.a", new Vector2Int(4, 3), new Vector2Int(2, -1)).Validate());
            Assert.IsEmpty(Card("building.b", new Vector2Int(4, 3), new Vector2Int(4, 1)).Validate(), "east side");
            StringAssert.Contains("Entrance", string.Join(" ", Card("building.c", new Vector2Int(4, 3), new Vector2Int(1, 1)).Validate()), "inside");
            StringAssert.Contains("Entrance", string.Join(" ", Card("building.d", new Vector2Int(4, 3), new Vector2Int(-1, -1)).Validate()), "corner");
            StringAssert.Contains("Entrance", string.Join(" ", Card("building.e", new Vector2Int(4, 3), new Vector2Int(2, -2)).Validate()), "not touching");

            BuildingDefinition upgradable = Card("building.f", new Vector2Int(2, 2), new Vector2Int(0, -1), maxLevel: 2);
            Assert.IsEmpty(upgradable.Validate(), "no upgrade entries yet is fine (values come in STEP 097)");
            var so = new SerializedObject(upgradable);
            so.FindProperty("_upgradeLevels").arraySize = 1;
            so.ApplyModifiedPropertiesWithoutUndo();
            StringAssert.Contains("Upgrade levels", string.Join(" ", upgradable.Validate()), "one entry for two levels");
            so.FindProperty("_upgradeLevels").arraySize = 2;
            so.ApplyModifiedPropertiesWithoutUndo();
            Assert.IsEmpty(upgradable.Validate());
            Assert.AreEqual(2, upgradable.UpgradeLevels.Count);
        }

        [Test]
        public void Turning_SwapsTheSize_AndTheEntranceGoesRoundWithIt()
        {
            var footprint = new Vector2Int(4, 3);
            var entrance = new Vector2Int(2, -1); // south side
            Assert.AreEqual(new Vector2Int(4, 3), BuildingFootprint.Size(footprint, BuildingRotation.Deg0));
            Assert.AreEqual(new Vector2Int(3, 4), BuildingFootprint.Size(footprint, BuildingRotation.Deg90));
            Assert.AreEqual(new Vector2Int(4, 3), BuildingFootprint.Size(footprint, BuildingRotation.Deg180));
            Assert.AreEqual(new Vector2Int(3, 4), BuildingFootprint.Size(footprint, BuildingRotation.Deg270));

            Assert.AreEqual(new Vector2Int(2, -1), BuildingFootprint.Turn(footprint, entrance, BuildingRotation.Deg0), "south");
            Assert.AreEqual(new Vector2Int(-1, 1), BuildingFootprint.Turn(footprint, entrance, BuildingRotation.Deg90), "clockwise: west");
            Assert.AreEqual(new Vector2Int(1, 3), BuildingFootprint.Turn(footprint, entrance, BuildingRotation.Deg180), "north");
            Assert.AreEqual(new Vector2Int(3, 2), BuildingFootprint.Turn(footprint, entrance, BuildingRotation.Deg270), "east");

            foreach (BuildingRotation r in new[] { BuildingRotation.Deg0, BuildingRotation.Deg90, BuildingRotation.Deg180, BuildingRotation.Deg270 })
            {
                Vector2Int size = BuildingFootprint.Size(footprint, r);
                Assert.IsTrue(BuildingDefinition.IsValidEntrance(size, BuildingFootprint.Turn(footprint, entrance, r)), r + ": still in front of a side");
                var seen = new HashSet<Vector2Int>();
                for (int x = 0; x < footprint.x; x++)
                {
                    for (int z = 0; z < footprint.y; z++)
                    {
                        Vector2Int c = BuildingFootprint.Turn(footprint, new Vector2Int(x, z), r);
                        Assert.IsTrue(BuildingFootprint.Covers(Vector2Int.zero, size, c), r + ": a covered cell stays inside");
                        Assert.IsTrue(seen.Add(c), r + ": no two cells land on the same place");
                    }
                }
            }
        }

        [Test]
        public void Headings_And_WorldPositions_MapToTheGrid()
        {
            Assert.AreEqual(BuildingRotation.Deg0, BuildingFootprint.FromDegrees(0f));
            Assert.AreEqual(BuildingRotation.Deg90, BuildingFootprint.FromDegrees(89f));
            Assert.AreEqual(BuildingRotation.Deg180, BuildingFootprint.FromDegrees(180f));
            Assert.AreEqual(BuildingRotation.Deg270, BuildingFootprint.FromDegrees(-90f));
            Assert.AreEqual(BuildingRotation.Deg0, BuildingFootprint.FromDegrees(360f));
            Assert.AreEqual(BuildingRotation.Deg90, BuildingFootprint.FromDegrees(450f));
            Assert.AreEqual(270f, BuildingFootprint.ToDegrees(BuildingRotation.Deg270));

            // The scene's gold vault: 2×2 cells centred at (12, -18) m → cells 5..6 × -10..-9.
            Vector2Int origin = BuildingFootprint.OriginCellAt(new Vector2(12f, -18f), new Vector2Int(2, 2));
            Assert.AreEqual(new Vector2Int(5, -10), origin);
            Assert.AreEqual(new Vector2(12f, -18f), BuildingFootprint.CenterOf(origin, new Vector2Int(2, 2)));
            Assert.AreEqual(new Vector2(11f, -19f), BuildingFootprint.CellCenter(origin));
        }

        [Test]
        public void Registry_AddsBuildings_WithTheirOwnState_AndRefusesBadRequests()
        {
            BuildingDefinition plant = Card("building.plant", new Vector2Int(4, 3), new Vector2Int(2, -1), maxLevel: 1);
            BuildingRegistry list = Registry(plant);
            var storage = new GameId(EntityKind.Storage, 3);
            Assert.AreEqual(BuildingResult.Success, list.TryAdd(B(1), plant, new Vector2Int(-3, -9), BuildingRotation.Deg90, storage, out BuildingState b));
            Assert.AreSame(plant, b.Card);
            Assert.AreEqual(new Vector2Int(-3, -9), b.Cell);
            Assert.AreEqual(BuildingRotation.Deg90, b.Rotation);
            Assert.AreEqual(0, b.UpgradeLevel);
            Assert.AreEqual(storage, b.StorageId);
            Assert.AreEqual(new Vector2Int(3, 4), b.Size);
            Assert.AreEqual(new Vector2Int(-4, -8), b.EntranceCell, "west side once turned");
            Assert.AreSame(b, list.FindAt(new Vector2Int(-1, -6)), "top-right covered cell");
            Assert.IsNull(list.FindAt(new Vector2Int(0, -9)), "just outside");
            Assert.AreEqual(4, plant.FootprintCells.x, "the card is not changed by turning a building");

            Assert.AreEqual(BuildingResult.DuplicateId, list.TryAdd(B(1), plant, Vector2Int.zero, BuildingRotation.Deg0, GameId.None, out _));
            Assert.AreEqual(BuildingResult.InvalidId, list.TryAdd(new GameId(EntityKind.Worker, 2), plant, Vector2Int.zero, BuildingRotation.Deg0, GameId.None, out _));
            Assert.AreEqual(BuildingResult.InvalidId, list.TryAdd(GameId.None, plant, Vector2Int.zero, BuildingRotation.Deg0, GameId.None, out _));
            Assert.AreEqual(BuildingResult.UnknownCard, list.TryAdd(B(2), null, Vector2Int.zero, BuildingRotation.Deg0, GameId.None, out _));
            Assert.AreEqual(BuildingResult.InvalidRotation, list.TryAdd(B(2), plant, Vector2Int.zero, (BuildingRotation)4, GameId.None, out _));
            Assert.AreEqual(BuildingResult.InvalidLevel, list.TryAdd(B(2), plant, Vector2Int.zero, BuildingRotation.Deg0, GameId.None, out _, 2));
            Assert.AreEqual(BuildingResult.InvalidCell, list.TryAdd(B(2), plant, new Vector2Int(20_000, 0), BuildingRotation.Deg0, GameId.None, out _));
            Assert.AreEqual(1, list.Count, "refused requests add nothing");

            Assert.AreEqual(BuildingResult.Success, list.TryRemove(B(1)));
            Assert.AreEqual(BuildingResult.NotFound, list.TryRemove(B(1)));
            Assert.AreEqual(0, list.Count);
        }

        [Test]
        public void Save_RoundTrips_RefusesBrokenData_AndNewGameGoesBackToTheStartingBuildings()
        {
            BuildingDefinition vault = Card("building.vault", new Vector2Int(2, 2), new Vector2Int(1, -1), maxLevel: 3, category: BuildingCategory.GoldVault);
            BuildingDefinition post = Card("building.post", new Vector2Int(2, 2), new Vector2Int(1, -1));
            BuildingRegistry list = Registry(vault, post);
            Assert.AreEqual("construction.buildings", list.SaveKey);
            list.TryAdd(B(4), vault, new Vector2Int(5, -10), BuildingRotation.Deg0, new GameId(EntityKind.Storage, 1), out _);
            list.TryAdd(B(5), post, new Vector2Int(11, -13), BuildingRotation.Deg0, GameId.None, out _);
            list.RememberAsNewGame();
            list.TryAdd(B(9), post, new Vector2Int(0, 0), BuildingRotation.Deg270, GameId.None, out _, 0);

            string json = list.CaptureJson();
            BuildingRegistry loaded = Registry(vault, post);
            Assert.IsTrue(loaded.TryValidateJson(json, 1, out string error), error);
            loaded.RestoreJson(json, 1);
            Assert.AreEqual(3, loaded.Count);
            Assert.IsTrue(loaded.TryGet(B(9), out BuildingState nine));
            Assert.AreEqual(BuildingRotation.Deg270, nine.Rotation);
            Assert.IsTrue(loaded.TryGet(B(4), out BuildingState four));
            Assert.AreEqual(new GameId(EntityKind.Storage, 1), four.StorageId);
            Assert.IsTrue(loaded.TryGet(B(5), out BuildingState five));
            Assert.AreEqual(GameId.None, five.StorageId);

            Assert.IsFalse(loaded.TryValidateJson(json, 2, out _), "unknown version");
            Assert.IsFalse(loaded.TryValidateJson("{", 1, out _), "not readable");
            Assert.IsFalse(Registry(vault).TryValidateJson(json, 1, out error), "a card the game does not know");
            StringAssert.Contains("UnknownCard", error);
            Assert.IsFalse(loaded.TryValidateJson(json.Replace("\"id\":9", "\"id\":4"), 1, out error), "two buildings with one id");
            StringAssert.Contains("DuplicateId", error);
            Assert.IsFalse(loaded.TryValidateJson(json.Replace("\"upgradeLevel\":0,\"storageId\":1", "\"upgradeLevel\":4,\"storageId\":1"), 1, out error), "above the max level");
            StringAssert.Contains("InvalidLevel", error);
            Assert.IsFalse(loaded.TryValidateJson(json.Replace("\"rotation\":3", "\"rotation\":7"), 1, out error));
            Assert.AreEqual(3, loaded.Count, "checking changes nothing");

            list.ResetToNewGame();
            Assert.AreEqual(2, list.Count, "a new game has the starting buildings only");
            Assert.IsFalse(list.TryGet(B(9), out _));
            Assert.IsTrue(list.TryGet(B(4), out _));
        }

        [Test]
        public void BuildingCosts_ComeFromTheBuildingList_OncePlugged()
        {
            BuildingDefinition vault = Card("building.vault", new Vector2Int(2, 2), new Vector2Int(1, -1), costPerDay: 10, category: BuildingCategory.GoldVault);
            BuildingDefinition plant = Card("building.plant", new Vector2Int(4, 3), new Vector2Int(2, -1), costPerDay: 15);
            var costs = new BuildingCostSource(() => new[] { vault });
            Assert.AreEqual(10, costs.CostPerDay, "before: the starting storages' cards");

            BuildingRegistry list = Registry(vault, plant);
            list.TryAdd(B(1), vault, Vector2Int.zero, BuildingRotation.Deg0, GameId.None, out _);
            list.TryAdd(B(2), plant, new Vector2Int(5, 5), BuildingRotation.Deg0, GameId.None, out _);
            list.TryAdd(B(3), plant, new Vector2Int(10, 5), BuildingRotation.Deg90, GameId.None, out _);
            costs.Buildings = () => list.Cards;
            Assert.AreEqual(40, costs.CostPerDay, "one card per building: $10 + $15 + $15");
            Assert.AreEqual(120, costs.TakeDueCost(3));
            costs.Buildings = null;
            Assert.AreEqual(10, costs.CostPerDay);
        }
    }
}
