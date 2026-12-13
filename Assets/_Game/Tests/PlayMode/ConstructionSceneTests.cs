using System.Collections;
using System.Collections.Generic;
using GoldMineFrontier.Construction;
using GoldMineFrontier.Core;
using GoldMineFrontier.Data;
using GoldMineFrontier.Economy;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GoldMineFrontier.Tests.PlayMode
{
    /// <summary>
    /// STEP 090 in the real scene: the six buildings of the test mine are on the building list at start with their own ids (also on
    /// the tap targets), cells from where they stand, their storages linked, and the daily building costs come from the list ($65).
    /// (장면의 건물 6동 등록·ID·칸 위치·저장소 연결·시설 운영비 $65)
    /// </summary>
    public class ConstructionSceneTests
    {
        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            yield return SceneManager.LoadSceneAsync("TestMine", LoadSceneMode.Single);
            yield return null;
        }

        [Test]
        public void SceneBuildings_AreOnTheList_WithIds_Cells_AndStorages()
        {
            ConstructionSystem construction = ConstructionSystem.Current;
            Assert.IsNotNull(construction, "the construction system started");
            BuildingRegistry list = construction.Buildings;
            Assert.AreEqual(6, list.Count);

            var expected = new Dictionary<string, (string card, Vector2Int cell, ResourceType? stores)>
            {
                { "OreStorage", ("building.ore_storage_basic", new Vector2Int(-3, -1), ResourceType.RawOre) },
                { "Crusher", ("building.crusher_basic", new Vector2Int(-9, -7), ResourceType.CrushedOre) },
                { "GoldProcessing", ("building.gold_plant_basic", new Vector2Int(-3, -9), null) },
                { "GoldVault", ("building.gold_vault_basic", new Vector2Int(5, -10), ResourceType.Gold) },
                { "GuardPost", ("building.guard_post_basic", new Vector2Int(11, -13), null) },
                { "FuelTank", ("building.fuel_tank_basic", new Vector2Int(-6, 4), ResourceType.Fuel) },
            };
            Inventory stock = InventorySystem.Current.Inventory;
            var storages = new HashSet<GameId>();
            foreach (PlacedBuilding placed in Object.FindObjectsByType<PlacedBuilding>(FindObjectsSortMode.None))
            {
                Assert.IsTrue(expected.TryGetValue(placed.name, out var want), "unexpected building " + placed.name);
                Assert.IsTrue(placed.Id.IsValid && placed.Id.Kind == EntityKind.Building, placed.name + " has a building id");
                Assert.AreEqual(placed.Id, placed.GetComponent<SelectableObject>().Id, placed.name + ": the tap target knows the id");
                Assert.AreSame(placed, construction.FindPlaced(placed.Id));
                Assert.IsTrue(list.TryGet(placed.Id, out BuildingState b));
                Assert.AreEqual(want.card, b.Card.DefinitionId, placed.name);
                Assert.AreEqual(want.cell, b.Cell, placed.name + " cell");
                Assert.AreEqual(BuildingRotation.Deg0, b.Rotation);
                Assert.AreEqual(0, b.UpgradeLevel);
                Assert.IsFalse(b.Covers(b.EntranceCell), placed.name + ": the entrance is outside the building");
                if (want.stores.HasValue)
                {
                    Assert.IsTrue(b.StorageId.IsValid, placed.name + " has its storage");
                    Assert.IsTrue(stock.Holds(b.StorageId, want.stores.Value), placed.name + " storage holds " + want.stores.Value);
                    Assert.IsTrue(storages.Add(b.StorageId), "each storage belongs to one building");
                }
                else
                {
                    Assert.AreEqual(GameId.None, b.StorageId, placed.name + " stores nothing");
                }
                expected.Remove(placed.name);
            }
            CollectionAssert.IsEmpty(expected, "every scene building is placed");
            Assert.IsTrue(list.TryGet(construction.FindPlaced(list.Buildings[0].Id).Id, out _));
        }

        [Test]
        public void BuildingCosts_AreTheCardsOfTheListedBuildings()
        {
            Assert.AreEqual(65, InventorySystem.Current.BuildingCosts.CostPerDay,
                "crusher $20 + vault $10 + ore storage $10 + fuel tank $5 + gold plant $15 + guard post $5");
            long sum = 0;
            foreach (BuildingDefinition card in ConstructionSystem.Current.Buildings.Cards)
            {
                sum += card.OperatingCostPerDay;
            }
            Assert.AreEqual(65, sum);
        }

        [Test]
        public void NewGame_GoesBackToTheSceneBuildings()
        {
            BuildingRegistry list = ConstructionSystem.Current.Buildings;
            BuildingDefinition post = list.Buildings[0].Card;
            Assert.AreEqual(BuildingResult.Success, list.TryAdd(GameBootstrap.Instance.Ids.Next(EntityKind.Building), post,
                new Vector2Int(0, 10), BuildingRotation.Deg90, GameId.None, out _));
            Assert.AreEqual(7, list.Count);
            InventorySystem.Current.Inventory.ResetToNewGame(); // new storages with new ids
            list.ResetToNewGame();
            Assert.AreEqual(6, list.Count);
            Assert.AreEqual(65, InventorySystem.Current.BuildingCosts.CostPerDay);
            Inventory stock = InventorySystem.Current.Inventory;
            int storing = 0;
            foreach (BuildingState b in list.Buildings)
            {
                if (b.Card.StoredResources.Count > 0)
                {
                    storing++;
                    Assert.IsTrue(stock.HasStorage(b.StorageId), b.Card.DisplayName + " is linked to the new storage");
                    Assert.IsTrue(stock.Holds(b.StorageId, b.Card.StoredResources[0]));
                }
            }
            Assert.AreEqual(4, storing, "vault, ore storage, crusher, fuel tank");
        }
    }
}
