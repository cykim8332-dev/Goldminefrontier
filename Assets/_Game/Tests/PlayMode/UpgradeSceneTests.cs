using System.Collections;
using GoldMineFrontier.Construction;
using GoldMineFrontier.Core;
using GoldMineFrontier.Data;
using GoldMineFrontier.Economy;
using GoldMineFrontier.Processing;
using GoldMineFrontier.UI;
using GoldMineFrontier.Vehicles;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GoldMineFrontier.Tests.PlayMode
{
    /// <summary>
    /// STEP 097 in the real scene: starting storages keep their capacity at level 0; upgrading the vault from its window costs $1,000,
    /// gives 50% more room and raises the daily cost; the crusher and gold plant work 25% faster per level up to "Max level"; a built
    /// building says "Not working yet"; a truck upgrade costs half its price and carries 20% more; and building, moving and demolishing
    /// many times leaves money, list, cells, objects and daily cost where the arithmetic says.
    /// (장면 업그레이드: 시작 용량, 금고 창 업그레이드·용량·운영비, 쇄석기·처리장 속도·최고 단계, 새 건물 잠김, 트럭 적재량, 짓기·이동·철거 반복)
    /// </summary>
    public class UpgradeSceneTests
    {
        private static readonly Vector2Int SouthWest = new Vector2Int(-13, -13);

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            yield return SceneManager.LoadSceneAsync("TestMine", LoadSceneMode.Single);
            yield return null;
            PutTheMineBack();
        }

        [TearDown]
        public void PutTheMineBack()
        {
            Object.FindAnyObjectByType<SelectionController>()?.SetSelection(null);
            VehicleSystem.Current?.Fleet?.ResetToNewGame();
            InventorySystem.Current?.Inventory?.ResetToNewGame();
            ConstructionSystem.Current?.Buildings?.ResetToNewGame();
            ConstructionSystem.Current?.RebuildGrid();
            ConstructionSystem.Current?.ApplyAllLevels();
            EconomySystem.Current?.Wallet?.ResetToNewGame();
        }

        private static BuildingState Starting(BuildingCategory category)
        {
            foreach (BuildingState b in ConstructionSystem.Current.Buildings.Buildings)
            {
                if (b.Card.Category == category && ConstructionSystem.Current.Buildings.IsStarting(b.Id))
                {
                    return b;
                }
            }
            Assert.Fail("no starting " + category);
            return null;
        }

        private static T RowIn<T>(string panelName) where T : Component
        {
            foreach (T row in Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (row.transform.parent != null && row.transform.parent.name == panelName)
                {
                    return row;
                }
            }
            Assert.Fail("no upgrade row in " + panelName);
            return null;
        }

        [Test]
        public void StartingStorages_KeepTheirCapacityAtLevelZero()
        {
            Inventory stock = InventorySystem.Current.Inventory;
            int checkedStorages = 0;
            foreach (BuildingState b in ConstructionSystem.Current.Buildings.Buildings)
            {
                if (!b.StorageId.IsValid)
                {
                    continue;
                }
                checkedStorages++;
                Assert.AreEqual(0, b.UpgradeLevel);
                foreach (ResourceType type in b.Card.StoredResources)
                {
                    if (stock.Holds(b.StorageId, type))
                    {
                        Assert.AreEqual(b.Card.StorageCapacityAt(0), stock.GetCapacity(b.StorageId, type), b.Card.DisplayName + " " + type);
                    }
                }
            }
            Assert.GreaterOrEqual(checkedStorages, 4, "vault, ore storage, crusher, fuel tank");
        }

        [Test]
        public void VaultWindow_UpgradeCostsOnce_GivesHalfAgainTheRoom_AndRaisesTheDailyCost()
        {
            Wallet wallet = EconomySystem.Current.Wallet;
            Inventory stock = InventorySystem.Current.Inventory;
            BuildingCostSource costs = InventorySystem.Current.BuildingCosts;
            BuildNotice notice = Object.FindAnyObjectByType<BuildNotice>();
            BuildingState vault = Starting(BuildingCategory.GoldVault);
            long money = wallet.Balance;
            long room = stock.GetCapacity(vault.StorageId, ResourceType.Gold);
            long upkeep = costs.CostPerDay;

            GoldVaultPanel window = Object.FindAnyObjectByType<GoldVaultPanel>();
            Object.FindAnyObjectByType<SelectionController>().SetSelection(window.Vault);
            window.Refresh();
            BuildingUpgradeRow row = RowIn<BuildingUpgradeRow>("GoldVaultPanel");
            row.Refresh();
            Assert.IsTrue(row.gameObject.activeInHierarchy, "the vault window shows the upgrade row");
            Assert.AreEqual("0 / 3", row.LevelText.text);
            Assert.AreEqual("Upgrade $1,000", row.ButtonText.text);
            Assert.IsTrue(row.Button.interactable);

            row.Button.onClick.Invoke();
            Assert.AreEqual(BuildingUpgradeResult.Success, row.LastResult);
            Assert.AreEqual(money - 1000, wallet.Balance);
            Assert.AreEqual(1, vault.UpgradeLevel);
            Assert.AreEqual(room * 3 / 2, stock.GetCapacity(vault.StorageId, ResourceType.Gold), "50% more room");
            Assert.AreEqual(upkeep + vault.Card.OperatingCostPerDay / 4, costs.CostPerDay, "the vault costs 25% more a day");
            Assert.AreEqual("1 / 3 (+50% space)", row.LevelText.text);
            Assert.AreEqual("Upgrade $2,000", row.ButtonText.text);
            Assert.IsTrue(notice.IsShowing);
            Assert.AreEqual("Upgraded Basic Gold Vault to level 1 (-$1,000)", notice.Text.text);
        }

        [Test]
        public void CrusherAndPlant_Work25PercentFasterPerLevel_UpToMaxLevel()
        {
            ConstructionSystem construction = ConstructionSystem.Current;
            CrusherWork crusher = ProcessingSystem.Current.Crusher;
            GoldPlantWork plant = ProcessingSystem.Current.GoldPlant;
            long crush = crusher.KilogramsPerMinute;
            long process = plant.KilogramsPerMinute;
            BuildingState crusherBuilding = Starting(BuildingCategory.Crusher);
            BuildingState plantBuilding = Starting(BuildingCategory.GoldProcessing);
            Wallet wallet = EconomySystem.Current.Wallet;
            Assert.AreEqual(MoneyResult.Success, wallet.TryAdd(EconomySystem.Current.NewTransactionId(), 100_000, "test.money"));

            Assert.AreEqual(BuildingUpgradeResult.Success, construction.TryUpgrade(crusherBuilding.Id, out long cost));
            Assert.AreEqual(3000, cost);
            Assert.AreEqual(crush * 125 / 100, crusher.KilogramsPerMinute);
            Assert.AreEqual(BuildingUpgradeResult.Success, construction.TryUpgrade(plantBuilding.Id, out cost));
            Assert.AreEqual(4000, cost);
            Assert.AreEqual(process * 125 / 100, plant.KilogramsPerMinute);
            Assert.AreEqual(BuildingUpgradeResult.Success, construction.TryUpgrade(plantBuilding.Id, out _));
            Assert.AreEqual(BuildingUpgradeResult.Success, construction.TryUpgrade(plantBuilding.Id, out _));
            Assert.AreEqual(process * 175 / 100, plant.KilogramsPerMinute, "level 3: 75% faster");
            Assert.AreEqual(BuildingUpgradeResult.MaxLevel, construction.TryUpgrade(plantBuilding.Id, out _));

            GoldPlantPanel window = Object.FindAnyObjectByType<GoldPlantPanel>();
            Object.FindAnyObjectByType<SelectionController>().SetSelection(window.Plant);
            window.Refresh();
            BuildingUpgradeRow row = RowIn<BuildingUpgradeRow>("GoldPlantPanel");
            row.Refresh();
            Assert.AreEqual("3 / 3 (+75% speed)", row.LevelText.text);
            Assert.AreEqual("Max level", row.ButtonText.text);
            Assert.IsFalse(row.Button.interactable);

            PutTheMineBack();
            Assert.AreEqual(crush, crusher.KilogramsPerMinute, "a new game is back to the base speed");
            Assert.AreEqual(process, plant.KilogramsPerMinute);
        }

        [Test]
        public void BuiltBuilding_SaysNotWorkingYet()
        {
            ConstructionSystem construction = ConstructionSystem.Current;
            Assert.AreEqual(BuildResult.Success, construction.TryBuild(construction.Cards["building.gold_plant_basic"], SouthWest, BuildingRotation.Deg0, out GameId id, out _));
            Object.FindAnyObjectByType<SelectionController>().SetSelection(construction.FindPlaced(id).GetComponent<SelectableObject>());
            BuildingInfoPanel window = Object.FindAnyObjectByType<BuildingInfoPanel>();
            window.Refresh();
            BuildingUpgradeRow row = RowIn<BuildingUpgradeRow>("BuildingPanel");
            row.Refresh();
            Assert.AreEqual(id, row.ShownId);
            Assert.AreEqual("Not working yet", row.ButtonText.text);
            Assert.IsFalse(row.Button.interactable);
            Assert.AreEqual(BuildingUpgradeResult.NotWorking, construction.TryUpgrade(id, out _));
        }

        [Test]
        public void TruckUpgrade_CostsHalfItsPrice_AndCarries20PercentMore()
        {
            VehicleSystem vehicles = VehicleSystem.Current;
            Wallet wallet = EconomySystem.Current.Wallet;
            Assert.AreEqual(MoneyResult.Success, wallet.TryAdd(EconomySystem.Current.NewTransactionId(), 100_000, "test.money"));
            Assert.AreEqual(BuyResult.Success, vehicles.Purchase.TryBuy(MineSetup.Truck, out GameId truck));
            Assert.IsTrue(vehicles.Fleet.TryGet(truck, out EquipmentState state));
            long price = state.Model.PurchasePrice;
            long load = vehicles.Fleet.LoadCapacityKilograms(truck);
            long money = wallet.Balance;

            Object.FindAnyObjectByType<SelectionController>().SetSelection(FindSelectable(truck));
            EquipmentUpgradeRow row = RowIn<EquipmentUpgradeRow>("EquipmentPanel");
            row.Refresh();
            Assert.AreEqual(truck, row.ShownId);
            Assert.AreEqual("0 / 3", row.LevelText.text);
            Assert.AreEqual(UpgradeFormat.ButtonText(price / 2), row.ButtonText.text);
            row.OnUpgradeClicked();
            Assert.AreEqual(EquipmentUpgradeResult.Success, row.LastResult);
            Assert.AreEqual(money - price / 2, wallet.Balance, "half the price for level 1");
            Assert.AreEqual(1, state.UpgradeLevel);
            Assert.AreEqual(load * 120 / 100, vehicles.Fleet.LoadCapacityKilograms(truck), "20% more load space");
            Assert.AreEqual("1 / 3 (+20% load)", row.LevelText.text);
            Assert.AreEqual(price, vehicles.Upgrades.NextCost(truck), "level 2: half the price × 2");

            Assert.AreEqual(EquipmentUpgradeResult.Success, vehicles.Upgrades.TryUpgrade(truck, out _));
            Assert.AreEqual(EquipmentUpgradeResult.Success, vehicles.Upgrades.TryUpgrade(truck, out _));
            Assert.AreEqual(EquipmentUpgradeResult.MaxLevel, vehicles.Upgrades.TryUpgrade(truck, out _));
            Assert.AreEqual(load * 160 / 100, vehicles.Fleet.LoadCapacityKilograms(truck));
        }

        private static SelectableObject FindSelectable(GameId id)
        {
            foreach (SelectableObject s in Object.FindObjectsByType<SelectableObject>(FindObjectsSortMode.None))
            {
                if (s.Id == id)
                {
                    return s;
                }
            }
            Assert.Fail("no object for " + id);
            return null;
        }

        [UnityTest]
        public IEnumerator BuildMoveDemolish_ManyTimes_KeepsMoneyListCellsAndCostsInStep()
        {
            ConstructionSystem construction = ConstructionSystem.Current;
            Wallet wallet = EconomySystem.Current.Wallet;
            BuildingCostSource costs = InventorySystem.Current.BuildingCosts;
            BuildingDefinition plant = construction.Cards["building.gold_plant_basic"];
            Assert.AreEqual(MoneyResult.Success, wallet.TryAdd(EconomySystem.Current.NewTransactionId(), 100_000, "test.money"));
            long money = wallet.Balance;
            int count = construction.Buildings.Count;
            int buildingCells = construction.Grid.CountOf(CellUse.Building);
            int free = construction.Grid.CountOf(CellUse.Free);
            long upkeep = costs.CostPerDay;
            int objects = Object.FindObjectsByType<PlacedBuilding>(FindObjectsSortMode.None).Length;
            int width = BuildingFootprint.Size(plant.FootprintCells, BuildingRotation.Deg0).x;
            const int Rounds = 8;

            for (int round = 0; round < Rounds; round++)
            {
                Assert.AreEqual(BuildResult.Success, construction.TryBuild(plant, SouthWest, BuildingRotation.Deg0, out GameId id, out PlacementCheck check), "round " + round + ": " + check);
                Assert.AreEqual(upkeep + plant.OperatingCostPerDay, costs.CostPerDay);
                BuildingRotation turn = round % 2 == 0 ? BuildingRotation.Deg0 : BuildingRotation.Deg90;
                Vector2Int to = SouthWest + new Vector2Int(width, 0);
                Assert.AreEqual(BuildingChangeResult.Success, construction.TryMove(id, to, turn, out PlacementCheck moved), "round " + round + ": " + moved);
                Assert.IsEmpty(construction.FindCutOff(), "round " + round + ": every building reaches the road");
                Assert.AreEqual(BuildingChangeResult.Success, construction.TryDemolish(id, out long refund));
                Assert.AreEqual(plant.BuildCost / 2, refund);
                Assert.AreEqual(money - (round + 1) * (plant.BuildCost - plant.BuildCost / 2), wallet.Balance, "round " + round);
                Assert.AreEqual(count, construction.Buildings.Count);
                Assert.AreEqual(buildingCells, construction.Grid.CountOf(CellUse.Building));
                Assert.AreEqual(free, construction.Grid.CountOf(CellUse.Free));
                Assert.AreEqual(upkeep, costs.CostPerDay);
                yield return null;
            }
            Assert.AreEqual(objects, Object.FindObjectsByType<PlacedBuilding>(FindObjectsSortMode.None).Length, "no objects left behind");
            Assert.AreEqual(money - Rounds * 2000, wallet.Balance);
        }
    }
}
