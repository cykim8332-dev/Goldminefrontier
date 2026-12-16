using System.Collections;
using GoldMineFrontier.Construction;
using GoldMineFrontier.Economy;
using GoldMineFrontier.Input;
using GoldMineFrontier.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GoldMineFrontier.Tests.PlayMode
{
    /// <summary>
    /// STEP 092 in the real scene: Build opens the six building cards, choosing one starts the see-through preview (grid shown, other
    /// buttons hidden, taps no longer select, the box can be grabbed), it is red on a building and green on free ground, turns, follows
    /// a drag, and Cancel puts everything back — with no money spent and no building added (Build is used in BuildSceneTests, STEP 094).
    /// (장면 건설 미리보기: 메뉴·반투명 상자·빨강/초록·회전·끌기·취소, 돈·건물 그대로)
    /// </summary>
    public class BuildPreviewSceneTests
    {
        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            yield return SceneManager.LoadSceneAsync("TestMine", LoadSceneMode.Single);
            yield return null;
            Camera.main.GetComponent<QuarterViewCamera>().FitWholeArea(); // the game opens closer (STEP 111); these tests use the whole-mine view
        }

        private static int IndexOf(BuildMenuPanel menu, string definitionId)
        {
            for (int i = 0; i < menu.Cards.Count; i++)
            {
                if (menu.Cards[i].Card != null && menu.Cards[i].Card.DefinitionId == definitionId)
                {
                    return i;
                }
            }
            return -1;
        }

        private static void AssertColor(Color want, Color got, string message)
        {
            Assert.AreEqual(want.r, got.r, 0.01f, message);
            Assert.AreEqual(want.g, got.g, 0.01f, message);
        }

        [UnityTest]
        public IEnumerator BuildMenu_StartsThePreview_RedOnABuilding_GreenOnFreeGround_AndCancelPutsEverythingBack()
        {
            BuildMenuPanel menu = Object.FindAnyObjectByType<BuildMenuPanel>();
            BuildPreviewController preview = Object.FindAnyObjectByType<BuildPreviewController>();
            GridOverlay grid = Object.FindAnyObjectByType<GridOverlay>();
            SelectionController selection = Object.FindAnyObjectByType<SelectionController>();
            GameObject hire = GameObject.Find("HUD/SafeArea/HireButton");
            long money = EconomySystem.Current.Wallet.Balance;
            int buildings = ConstructionSystem.Current.Buildings.Count;
            Assert.IsTrue(menu.OpenButton.gameObject.activeInHierarchy, "Build button shown");
            Assert.IsFalse(preview.IsActive);

            menu.OpenButton.onClick.Invoke();
            Assert.IsTrue(menu.IsOpen);
            int shown = 0;
            foreach (BuildingCardView card in menu.Cards)
            {
                if (card.gameObject.activeSelf)
                {
                    shown++;
                    StringAssert.StartsWith("Cost $", card.InfoText.text);
                }
            }
            Assert.AreEqual(6, shown, "one card per building");
            Assert.IsFalse(hire.activeSelf, "other buttons hidden while the menu is open");

            int plant = IndexOf(menu, "building.gold_plant_basic");
            Assert.GreaterOrEqual(plant, 0);
            menu.Cards[plant].ChooseButton.onClick.Invoke();
            Assert.IsFalse(menu.IsOpen);
            Assert.IsTrue(preview.IsActive);
            Assert.IsNotNull(preview.Box);
            Assert.IsNull(preview.Box.GetComponent<Collider>(), "the box is never in the way of taps");
            Assert.IsTrue(grid.IsShown, "the coloured grid is shown while previewing");
            Assert.IsTrue(selection.IsPaused);
            Assert.IsTrue(GameInput.Current.HasGrabTest);
            Assert.IsFalse(hire.activeSelf);
            Assert.IsFalse(menu.OpenButton.gameObject.activeSelf);
            Assert.IsTrue(preview.RotateButton.gameObject.activeInHierarchy);
            Assert.IsFalse(preview.BuildButton.interactable, "red on the ore storage: Build cannot be pressed");
            Assert.AreEqual(BuildFormat.BuildButtonText(preview.Preview.Card), preview.BuildButton.GetComponentInChildren<TMPro.TMP_Text>().text);

            // On the gold vault: red, and the text says why.
            BuildingState vault = null;
            foreach (BuildingState b in ConstructionSystem.Current.Buildings.Buildings)
            {
                if (b.Card.DefinitionId == "building.gold_vault_basic")
                {
                    vault = b;
                }
            }
            Vector2 vaultCenter = BuildingFootprint.CenterOf(vault.Cell, vault.Size);
            preview.MoveCenterTo(new Vector3(vaultCenter.x, 0f, vaultCenter.y));
            Assert.IsFalse(preview.Preview.CanPlace);
            AssertColor(BuildPreviewController.BlockedColor, preview.BoxColor, "red on a building");
            StringAssert.Contains("a building is in the way", preview.StatusText.text);

            // On the empty south-west: green.
            preview.MoveCenterTo(new Vector3(-22f, 0f, -22f));
            Assert.IsTrue(preview.Preview.CanPlace, preview.Preview.ToString());
            AssertColor(BuildPreviewController.CanPlaceColor, preview.BoxColor, "green on free ground");
            StringAssert.Contains("can be placed here", preview.StatusText.text);
            Assert.AreEqual(preview.Preview.WorldCenter.x, preview.Box.position.x, 0.01f, "the box sits on the cells");

            // Turn: 4 x 3 becomes 3 x 4, and the box with it.
            preview.RotateButton.onClick.Invoke();
            Assert.AreEqual(BuildingRotation.Deg90, preview.Preview.Rotation);
            Assert.AreEqual(new Vector2Int(3, 4), preview.Preview.Size);
            Assert.AreEqual(6f, preview.Box.localScale.x, 0.01f);
            Assert.AreEqual(8f, preview.Box.localScale.z, 0.01f);

            // Grab the box on screen and drag it: it follows the finger cell by cell; a point far away cannot be grabbed.
            Camera cam = Camera.main;
            Vector2 onBox = cam.WorldToScreenPoint(preview.Preview.WorldCenter);
            Assert.IsTrue(preview.IsOnPreview(onBox));
            Assert.IsFalse(preview.IsOnPreview(cam.WorldToScreenPoint(new Vector3(20f, 0f, 20f))));
            Vector3 before = preview.Preview.WorldCenter;
            Vector2 target = cam.WorldToScreenPoint(before + new Vector3(6f, 0f, 4f));
            preview.OnDrag(target, target - onBox);
            preview.ReleaseDrag();
            Vector3 moved = preview.Preview.WorldCenter - before;
            Assert.AreEqual(6f, moved.x, 1.01f, "east about 6 m");
            Assert.AreEqual(4f, moved.z, 1.01f, "north about 4 m");

            preview.CancelButton.onClick.Invoke();
            yield return null;
            Assert.IsFalse(preview.IsActive);
            Assert.IsNull(GameObject.Find("BuildPreview"), "the box is gone");
            Assert.IsFalse(grid.IsShown, "the grid is hidden again (it was hidden before)");
            Assert.IsFalse(selection.IsPaused);
            Assert.IsFalse(GameInput.Current.HasGrabTest);
            Assert.IsFalse(preview.RotateButton.gameObject.activeInHierarchy);
            Assert.IsTrue(hire.activeSelf, "buttons back");
            Assert.IsTrue(menu.OpenButton.gameObject.activeSelf);
            Assert.IsTrue(grid.ToggleButton.gameObject.activeSelf, "the development Grid button back as it was");
            Assert.AreEqual(money, EconomySystem.Current.Wallet.Balance, "no money spent");
            Assert.AreEqual(buildings, ConstructionSystem.Current.Buildings.Count, "no building added");
        }

        [Test]
        public void GridShownBeforeThePreview_StaysShownAfterCancel()
        {
            BuildMenuPanel menu = Object.FindAnyObjectByType<BuildMenuPanel>();
            BuildPreviewController preview = Object.FindAnyObjectByType<BuildPreviewController>();
            GridOverlay grid = Object.FindAnyObjectByType<GridOverlay>();
            grid.SetShown(true);
            menu.OpenButton.onClick.Invoke();
            menu.Choose(0);
            Assert.IsTrue(preview.IsActive);
            preview.Cancel();
            Assert.IsTrue(grid.IsShown);
            grid.SetShown(false);
        }
    }
}
