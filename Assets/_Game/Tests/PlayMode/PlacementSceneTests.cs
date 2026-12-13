using System.Collections;
using GoldMineFrontier.Construction;
using GoldMineFrontier.Core;
using GoldMineFrontier.Data;
using GoldMineFrontier.Economy;
using GoldMineFrontier.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GoldMineFrontier.Tests.PlayMode
{
    /// <summary>
    /// STEP 093 in the real scene: every starting building has a way from its entrance to the road; the one placement check refuses an
    /// entrance that opens onto the gold vault and a building that covers the vault's entrance, allows the empty south-west, and turns
    /// red with the missing money when there is not enough — back to green when the money returns (the preview checks again by itself).
    /// (장면 설치 검사: 시작 건물 도로 연결, 입구 막힘·다른 건물 길 막음 거절, 남서쪽 허용, 돈 부족 빨강 → 돈이 돌아오면 초록)
    /// </summary>
    public class PlacementSceneTests
    {
        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            yield return SceneManager.LoadSceneAsync("TestMine", LoadSceneMode.Single);
            yield return null;
        }

        private static BuildingDefinition CardOf(string definitionId) => ConstructionSystem.Current.Cards[definitionId];

        [Test]
        public void StartingBuildings_ReachTheRoad_AndTheCheckRefusesWhatBreaksTheRules()
        {
            ConstructionSystem construction = ConstructionSystem.Current;
            BuildGrid grid = construction.Grid;
            foreach (BuildingState b in construction.Buildings.Buildings)
            {
                Assert.IsTrue(RoadAccess.ReachesRoad(grid, b.EntranceCell), b + " has a way to the road");
            }
            BuildingDefinition post = CardOf("building.guard_post_basic");
            long money = EconomySystem.Current.Wallet.Balance;
            int buildings = construction.Buildings.Count;
            int free = grid.CountOf(CellUse.Free);

            // Just north of the gold vault (5..6, -10..-9): the guard post's entrance (6, -9) is a vault cell.
            PlacementCheck door = construction.CheckPlacement(post, new Vector2Int(5, -8), BuildingRotation.Deg0);
            Assert.AreEqual(PlacementResult.EntranceBlocked, door.Result, door.ToString());

            // On the vault's entrance (6, -11): the vault would lose its way.
            PlacementCheck cut = construction.CheckPlacement(post, new Vector2Int(6, -12), BuildingRotation.Deg0);
            Assert.AreEqual(PlacementResult.BlocksEntrance, cut.Result, cut.ToString());
            Assert.AreEqual("building.gold_vault_basic", cut.BlockedBuilding.Card.DefinitionId);

            // The empty south-west: every card fits.
            foreach (BuildingDefinition card in construction.CardList)
            {
                PlacementCheck check = construction.CheckPlacement(card, new Vector2Int(-13, -13), BuildingRotation.Deg0);
                Assert.IsTrue(check.IsOk, card.DisplayName + ": " + check);
            }

            Assert.AreEqual(money, EconomySystem.Current.Wallet.Balance, "checking spends nothing");
            Assert.AreEqual(buildings, construction.Buildings.Count, "checking builds nothing");
            Assert.AreEqual(free, grid.CountOf(CellUse.Free), "checking takes no cells");
        }

        [UnityTest]
        public IEnumerator Preview_TurnsRedWithoutMoney_AndGreenWhenItComesBack()
        {
            BuildMenuPanel menu = Object.FindAnyObjectByType<BuildMenuPanel>();
            BuildPreviewController preview = Object.FindAnyObjectByType<BuildPreviewController>();
            EconomySystem economy = EconomySystem.Current;
            BuildingDefinition plant = CardOf("building.gold_plant_basic");
            Assert.IsTrue(preview.Begin(plant));
            preview.MoveCenterTo(new Vector3(-22f, 0f, -22f));
            Assert.IsTrue(preview.Preview.CanPlace, preview.Preview.ToString());

            long spend = economy.Wallet.Balance - (plant.BuildCost - 1200);
            Assert.AreEqual(MoneyResult.Success, economy.Wallet.TrySpend(economy.NewTransactionId(), spend, "test.spend"));
            yield return null; // the preview sees the money change by itself
            Assert.IsFalse(preview.Preview.CanPlace);
            Assert.AreEqual(PlacementResult.NotEnoughMoney, preview.Preview.Check.Result);
            Assert.AreEqual(1200, preview.Preview.Check.Shortfall);
            StringAssert.Contains("not enough money ($1,200 more)", preview.StatusText.text);
            Assert.AreEqual(BuildPreviewController.BlockedColor.r, preview.BoxColor.r, 0.01f);

            Assert.AreEqual(MoneyResult.Success, economy.Wallet.TryAdd(economy.NewTransactionId(), 1200, "test.add"));
            yield return null;
            Assert.IsTrue(preview.Preview.CanPlace, "exactly enough money");
            StringAssert.Contains("can be placed here", preview.StatusText.text);

            // Next to the vault's entrance the reason names the vault.
            preview.Cancel();
            Assert.IsTrue(preview.Begin(CardOf("building.guard_post_basic")));
            preview.Preview.MoveTo(new Vector2Int(6, -12));
            preview.RefreshCheck();
            StringAssert.Contains("blocks the way to Basic Gold Vault", preview.StatusText.text);
            preview.Cancel();
            Assert.IsNotNull(menu);
        }
    }
}
