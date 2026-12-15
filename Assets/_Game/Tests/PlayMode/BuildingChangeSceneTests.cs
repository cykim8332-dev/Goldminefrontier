using System.Collections;
using GoldMineFrontier.AI;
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
    /// STEP 096 in the real scene: tapping a built gold plant opens the building window; Demolish asks once more, then pays back $2,000,
    /// frees the cells, takes the object away, opens the ground for walking and shows the notice (the spot can be built again); Move
    /// starts the preview at the building ("Move here"), moves cells and object for free and opens the old ground; starting buildings
    /// show the window with both buttons locked, and the plant, vault, crusher, fuel tank and (STEP 100) guard post keep their own windows.
    /// (장면 이동·철거: 건물 창, 철거 확인·50% 환급·칸·모양·길, 이동 미리보기·무료, 시작 건물 잠김)
    /// </summary>
    public class BuildingChangeSceneTests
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
            Object.FindAnyObjectByType<SelectionController>()?.SetSelection(null);
            ConstructionSystem.Current?.Buildings?.ResetToNewGame();
            ConstructionSystem.Current?.RebuildGrid();
            EconomySystem.Current?.Wallet?.ResetToNewGame();
        }

        private static BuildingDefinition Plant => ConstructionSystem.Current.Cards["building.gold_plant_basic"];

        private static Vector3 MiddleOf(Vector2Int origin)
        {
            Vector2 c = BuildingFootprint.CenterOf(origin, BuildingFootprint.Size(Plant.FootprintCells, BuildingRotation.Deg0));
            return new Vector3(c.x, 0f, c.y);
        }

        private static IEnumerator WaitForMapUpdate(int before)
        {
            NavMap map = NavMap.Current;
            for (int i = 0; i < 300 && (map.UpdateCount <= before || map.IsUpdating); i++)
            {
                yield return null;
            }
            Assert.Greater(map.UpdateCount, before, "the walkable map was updated");
        }

        private static PlacedBuilding BuildPlant(out GameId id)
        {
            Assert.AreEqual(BuildResult.Success, ConstructionSystem.Current.TryBuild(Plant, SouthWest, BuildingRotation.Deg0, out id, out PlacementCheck check), check.ToString());
            PlacedBuilding placed = ConstructionSystem.Current.FindPlaced(id);
            Assert.IsNotNull(placed);
            return placed;
        }

        private static BuildingInfoPanel Window()
        {
            BuildingInfoPanel window = Object.FindAnyObjectByType<BuildingInfoPanel>();
            Assert.IsNotNull(window, "the HUD has the building window");
            return window;
        }

        private static void Select(SelectableObject target, BuildingInfoPanel window)
        {
            Object.FindAnyObjectByType<SelectionController>().SetSelection(target);
            window.Refresh();
        }

        [UnityTest]
        public IEnumerator Demolish_AsksOnce_PaysBackHalf_FreesTheSpot_AndTells()
        {
            ConstructionSystem construction = ConstructionSystem.Current;
            Wallet wallet = EconomySystem.Current.Wallet;
            BuildNotice notice = Object.FindAnyObjectByType<BuildNotice>();
            BuildingInfoPanel window = Window();
            long money = wallet.Balance;
            int count = construction.Buildings.Count;
            int built = NavMap.Current.UpdateCount;
            PlacedBuilding placed = BuildPlant(out GameId id);
            yield return WaitForMapUpdate(built);
            Assert.IsFalse(NavMap.Current.TrySnap(MiddleOf(SouthWest), out _), "built: no walking there");

            Select(placed.GetComponent<SelectableObject>(), window);
            Assert.IsTrue(window.IsOpen);
            Assert.AreEqual(id, window.ShownId);
            Assert.AreEqual("Basic Gold Plant", window.TitleText.text);
            Assert.AreEqual("can be moved or demolished", window.StatusText.text);
            Assert.IsTrue(window.MoveButton.interactable);
            Assert.IsTrue(window.DemolishButton.interactable);
            Assert.AreEqual("Demolish +$2,000", window.DemolishText.text);

            window.DemolishButton.onClick.Invoke();
            Assert.IsTrue(window.IsAsking, "asks once more");
            Assert.IsTrue(window.ConfirmButton.gameObject.activeInHierarchy);
            Assert.IsFalse(window.DemolishButton.gameObject.activeInHierarchy);
            Assert.AreEqual("Demolish Basic Gold Plant? +$2,000 back", window.ConfirmText.text);
            Assert.AreEqual(count + 1, construction.Buildings.Count, "nothing happens before the second press");

            window.KeepButton.onClick.Invoke();
            Assert.IsFalse(window.IsAsking, "Keep goes back");
            Assert.IsTrue(window.DemolishButton.gameObject.activeInHierarchy);

            int before = NavMap.Current.UpdateCount;
            window.DemolishButton.onClick.Invoke();
            window.ConfirmButton.onClick.Invoke();
            Assert.AreEqual(BuildingChangeResult.Success, window.LastDemolishResult);
            Assert.AreEqual(money - 4000 + 2000, wallet.Balance, "half the build cost back");
            Assert.AreEqual(count, construction.Buildings.Count);
            Assert.AreEqual(0, construction.Grid.CountOwnedBy(id));
            Assert.IsTrue(construction.Grid.Get(SouthWest).IsFree);
            Assert.IsNull(construction.FindPlaced(id));
            Assert.IsFalse(window.IsOpen, "the window closes");
            Assert.IsTrue(notice.IsShowing);
            Assert.AreEqual("Demolished Basic Gold Plant (+$2,000)", notice.Text.text);
            Assert.AreEqual(BuildingChangeResult.NotFound, construction.TryDemolish(id, out _), "no second refund");
            Assert.AreEqual(money - 2000, wallet.Balance);
            yield return null;
            Assert.IsTrue(placed == null, "its object is gone");
            yield return WaitForMapUpdate(before);
            Assert.IsTrue(NavMap.Current.TrySnap(MiddleOf(SouthWest), out _), "the ground can be walked on again");
            Assert.IsEmpty(construction.FindCutOff());

            Assert.AreEqual(BuildResult.Success, construction.TryBuild(Plant, SouthWest, BuildingRotation.Deg0, out _, out PlacementCheck again), "the spot is free again: " + again);
        }

        [UnityTest]
        public IEnumerator Move_StartsAtTheBuilding_MovesItForFree_AndOpensTheOldGround()
        {
            ConstructionSystem construction = ConstructionSystem.Current;
            Wallet wallet = EconomySystem.Current.Wallet;
            BuildNotice notice = Object.FindAnyObjectByType<BuildNotice>();
            BuildPreviewController preview = Object.FindAnyObjectByType<BuildPreviewController>();
            BuildingInfoPanel window = Window();
            int built = NavMap.Current.UpdateCount;
            PlacedBuilding placed = BuildPlant(out GameId id);
            long money = wallet.Balance;
            yield return WaitForMapUpdate(built);

            Select(placed.GetComponent<SelectableObject>(), window);
            window.MoveButton.onClick.Invoke();
            Assert.IsTrue(preview.IsMoving, "Move starts the preview");
            Assert.AreEqual(id, preview.MovingId);
            Assert.IsFalse(window.IsOpen, "the window closes while moving");
            Assert.AreEqual(SouthWest, preview.Preview.OriginCell, "the preview starts where the building stands");
            Assert.IsTrue(preview.Preview.CanPlace, "its own spot is fine: " + preview.Preview);
            Assert.AreEqual("Move here", preview.BuildButton.GetComponentInChildren<TMPro.TMP_Text>().text);

            // The first free spot east of it that does not overlap its old cells.
            int width = BuildingFootprint.Size(Plant.FootprintCells, BuildingRotation.Deg0).x;
            Vector2Int to = SouthWest;
            bool found = false;
            for (int dx = width; dx < width + 8 && !found; dx++)
            {
                to = SouthWest + new Vector2Int(dx, 0);
                found = construction.CheckMove(id, to, BuildingRotation.Deg0).IsOk;
            }
            Assert.IsTrue(found, "a free spot east of the plant");
            preview.MoveCenterTo(MiddleOf(to));
            Assert.AreEqual(to, preview.Preview.OriginCell);
            Assert.IsTrue(preview.BuildButton.interactable);

            int before = NavMap.Current.UpdateCount;
            preview.BuildButton.onClick.Invoke();
            Assert.AreEqual(BuildingChangeResult.Success, preview.LastMoveResult);
            Assert.IsFalse(preview.IsActive, "the preview closes");
            Assert.AreEqual(money, wallet.Balance, "moving is free");
            Assert.IsTrue(construction.Buildings.TryGet(id, out BuildingState moved));
            Assert.AreEqual(to, moved.Cell);
            Assert.AreEqual(to, placed.OriginCell, "the object moved with it");
            Assert.AreEqual(id, construction.Grid.Get(to).Owner);
            Assert.AreNotEqual(id, construction.Grid.Get(SouthWest).Owner, "its old corner is no longer its");
            Assert.AreEqual(Plant.FootprintCells.x * Plant.FootprintCells.y, construction.Grid.CountOwnedBy(id));
            Assert.IsTrue(notice.IsShowing);
            Assert.AreEqual("Moved Basic Gold Plant", notice.Text.text);
            yield return WaitForMapUpdate(before);
            Assert.IsTrue(NavMap.Current.TrySnap(MiddleOf(SouthWest), out _), "the old ground can be walked on");
            Assert.IsFalse(NavMap.Current.TrySnap(MiddleOf(to), out _), "the new ground cannot");
            Assert.IsEmpty(construction.FindCutOff());
        }

        [Test]
        public void StartingBuildings_ShowTheWindowLocked_AndThePlantKeepsItsOwnWindow()
        {
            BuildingInfoPanel window = Window();
            GoldPlantPanel plantWindow = Object.FindAnyObjectByType<GoldPlantPanel>();
            Select(plantWindow.Plant, window);
            Assert.IsFalse(window.IsOpen, "the gold plant opens its own window");
            Select(Object.FindAnyObjectByType<GoldVaultPanel>().Vault, window);
            Assert.IsFalse(window.IsOpen, "the vault opens its own window");
            Select(Object.FindAnyObjectByType<CrusherPanel>().Crusher, window);
            Assert.IsFalse(window.IsOpen, "the crusher opens its own window");
            Select(Object.FindAnyObjectByType<FuelTankPanel>().FuelTank, window);
            Assert.IsFalse(window.IsOpen, "the fuel tank opens its own window (seen overlapping on the phone)");
            Select(Object.FindAnyObjectByType<GuardPostPanel>().Post, window);
            Assert.IsFalse(window.IsOpen, "the guard post opens its own window (STEP 100)");

            int locked = 0;
            foreach (PlacedBuilding placed in Object.FindObjectsByType<PlacedBuilding>(FindObjectsSortMode.None))
            {
                Select(placed.GetComponent<SelectableObject>(), window);
                if (!window.IsOpen)
                {
                    continue;
                }
                locked++;
                Assert.AreEqual(BuildingChangeResult.StartingBuilding, ConstructionSystem.Current.CanMove(placed.Id), placed.name);
                Assert.IsFalse(window.MoveButton.interactable, placed.name);
                Assert.IsFalse(window.DemolishButton.interactable, placed.name);
                Assert.AreEqual("starting buildings can't be moved", window.StatusText.text);
                Assert.AreEqual(BuildingChangeResult.StartingBuilding, ConstructionSystem.Current.TryDemolish(placed.Id, out _));
            }
            Assert.AreEqual(1, locked, "6 starting buildings, 5 with their own window (only the ore storage uses this one; the guard post has its own since STEP 100)");
        }
    }
}
