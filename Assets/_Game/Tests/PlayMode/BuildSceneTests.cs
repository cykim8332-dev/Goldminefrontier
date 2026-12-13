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
    /// STEP 094 in the real scene: building a gold plant in the empty south-west takes $4,000 once, adds it to the list with its cells
    /// and daily cost, and makes a copy of the plant's look without its working parts; the same spot is then refused. Through the preview
    /// the Build button shows the price, builds, closes the preview and shows the notice. (장면 건설: 돈·목록·칸·운영비·모양, 같은 자리 거절, 미리보기 짓기·알림)
    /// </summary>
    public class BuildSceneTests
    {
        private static readonly Vector2Int SouthWest = new Vector2Int(-13, -13);

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            yield return SceneManager.LoadSceneAsync("TestMine", LoadSceneMode.Single);
            yield return null;
        }

        [TearDown]
        public void PutTheMineBack()
        {
            // The systems live on across scene loads: take the built buildings off and give the money back for the next tests.
            ConstructionSystem.Current?.Buildings?.ResetToNewGame();
            ConstructionSystem.Current?.RebuildGrid();
            EconomySystem.Current?.Wallet?.ResetToNewGame();
        }

        private static BuildingDefinition Plant => ConstructionSystem.Current.Cards["building.gold_plant_basic"];

        [Test]
        public void BuildingAPlant_PaysOnce_Lists_TakesTheCells_CostsUpkeep_AndLooksLikeAPlant()
        {
            ConstructionSystem construction = ConstructionSystem.Current;
            Wallet wallet = EconomySystem.Current.Wallet;
            BuildingCostSource costs = InventorySystem.Current.BuildingCosts;
            long money = wallet.Balance;
            int count = construction.Buildings.Count;
            long upkeep = costs.CostPerDay;
            int buildingCells = construction.Grid.CountOf(CellUse.Building);
            int objects = Object.FindObjectsByType<PlacedBuilding>(FindObjectsSortMode.None).Length;

            BuildResult result = construction.TryBuild(Plant, SouthWest, BuildingRotation.Deg0, out GameId id, out PlacementCheck check);
            Assert.AreEqual(BuildResult.Success, result, check.ToString());
            Assert.AreEqual(money - Plant.BuildCost, wallet.Balance);
            Assert.AreEqual(count + 1, construction.Buildings.Count);
            Assert.AreEqual(upkeep + Plant.OperatingCostPerDay, costs.CostPerDay, "its daily cost counts from now");
            int cells = Plant.FootprintCells.x * Plant.FootprintCells.y;
            Assert.AreEqual(buildingCells + cells, construction.Grid.CountOf(CellUse.Building));
            Assert.AreEqual(cells, construction.Grid.CountOwnedBy(id));

            PlacedBuilding placed = construction.FindPlaced(id);
            Assert.IsNotNull(placed, "its object stands in the mine");
            Assert.AreEqual(objects + 1, Object.FindObjectsByType<PlacedBuilding>(FindObjectsSortMode.None).Length);
            Assert.AreEqual(SouthWest, placed.OriginCell);
            Assert.AreEqual(BuildingRotation.Deg0, placed.Rotation);
            Assert.AreEqual(Plant, placed.Card);
            Assert.IsNull(placed.GetComponent("GoldPlantView"), "the copy has no working parts yet (STEP 095–097)");
            Assert.IsNotNull(placed.GetComponentInChildren<Collider>(), "it keeps its body");
            Assert.AreEqual(id, placed.GetComponent<SelectableObject>().Id);
            // Static batching would leave a copy without a mesh of its own (seen on the phone): buildings are never batched.
            foreach (PlacedBuilding any in Object.FindObjectsByType<PlacedBuilding>(FindObjectsSortMode.None))
            {
                foreach (MeshRenderer r in any.GetComponentsInChildren<MeshRenderer>(true))
                {
                    Assert.IsFalse(r.isPartOfStaticBatch, any.name + "/" + r.name + " is statically batched");
                    Assert.IsFalse(r.GetComponent<MeshFilter>().sharedMesh.name.StartsWith("Combined Mesh"), any.name + "/" + r.name + " has its own mesh");
                }
            }

            BuildResult again = construction.TryBuild(Plant, SouthWest, BuildingRotation.Deg0, out _, out PlacementCheck twice);
            Assert.AreEqual(BuildResult.NotAllowed, again);
            Assert.AreEqual(PlacementResult.Blocked, twice.Result);
            Assert.AreEqual(money - Plant.BuildCost, wallet.Balance, "paid once");
            Assert.AreEqual(count + 1, construction.Buildings.Count);
        }

        [UnityTest]
        public IEnumerator BuildButton_ShowsThePrice_Builds_Closes_AndTellsWhatWasBuilt()
        {
            BuildPreviewController preview = Object.FindAnyObjectByType<BuildPreviewController>();
            BuildNotice notice = Object.FindAnyObjectByType<BuildNotice>();
            Assert.IsNotNull(notice, "the HUD has the build notice");
            Wallet wallet = EconomySystem.Current.Wallet;
            long money = wallet.Balance;

            Assert.IsTrue(preview.Begin(Plant));
            preview.MoveCenterTo(new Vector3(-22f, 0f, -22f));
            Assert.IsTrue(preview.Preview.CanPlace, preview.Preview.ToString());
            Assert.IsTrue(preview.BuildButton.interactable);
            Assert.AreEqual("Build $4,000", preview.BuildButton.GetComponentInChildren<TMPro.TMP_Text>().text);

            preview.BuildButton.onClick.Invoke();
            yield return null;
            Assert.AreEqual(BuildResult.Success, preview.LastBuildResult);
            Assert.IsFalse(preview.IsActive, "the preview closes");
            Assert.IsFalse(preview.RotateButton.gameObject.activeInHierarchy);
            Assert.AreEqual(money - 4000, wallet.Balance);
            Assert.IsTrue(notice.IsShowing);
            Assert.AreEqual("Built Basic Gold Plant (-$4,000)", notice.Text.text);

            // The same spot again: red, Build cannot be pressed, and pressing anyway builds nothing.
            Assert.IsTrue(preview.Begin(Plant));
            preview.MoveCenterTo(new Vector3(-22f, 0f, -22f));
            Assert.IsFalse(preview.Preview.CanPlace);
            Assert.IsFalse(preview.BuildButton.interactable);
            Assert.AreEqual(BuildResult.NotAllowed, preview.Build());
            Assert.IsTrue(preview.IsActive, "a refused build keeps the preview open");
            Assert.AreEqual(money - 4000, wallet.Balance);
            preview.Cancel();
        }
    }
}
