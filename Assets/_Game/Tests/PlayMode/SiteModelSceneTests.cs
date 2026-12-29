using System.Collections;
using System.Linq;
using GoldMineFrontier.Construction;
using GoldMineFrontier.Core;
using GoldMineFrontier.Economy;
using GoldMineFrontier.Mining;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GoldMineFrontier.Tests.PlayMode
{
    /// <summary>
    /// STEP 119-A: in the mine the ore storage, guard post and fuel tank show their models while taps still use the hidden box; the veins
    /// show the rock model (gold streaks only on the gold-rich Test Vein B) while the hidden grey rock still marks the grid; and a newly
    /// built guard post or fuel tank looks the same as the first.
    /// (현장 건물·광맥 모델이 보이고, 누르기·칸 표시는 숨겨진 원래 모양이 그대로 맡음, 새로 지은 건물도 같은 모습)
    /// </summary>
    public class SiteModelSceneTests
    {
        private static readonly Vector2Int SouthWest = new Vector2Int(-13, -13);

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            yield return SceneManager.LoadSceneAsync("TestMine", LoadSceneMode.Single);
            yield return null;
            EconomySystem.Current.Wallet.ResetToNewGame();
        }

        [TearDown]
        public void PutTheMineBack()
        {
            ConstructionSystem.Current?.Buildings?.ResetToNewGame();
            ConstructionSystem.Current?.RebuildGrid();
            EconomySystem.Current?.Wallet?.ResetToNewGame();
        }

        private static Renderer[] Shown(GameObject go) => go.GetComponentsInChildren<Renderer>().Where(r => r.enabled).ToArray();

        [TestCase("OreStorage")]
        [TestCase("GuardPost")]
        [TestCase("FuelTank")]
        public void Building_ShowsItsModel_TapsStillUseTheHiddenBox(string name)
        {
            GameObject building = GameObject.Find("TestMine/Buildings/" + name);
            Assert.IsNotNull(building, name);
            Transform body = building.transform.Find("Body");
            Assert.IsFalse(body.GetComponent<MeshRenderer>().enabled, "the temporary box is not drawn");
            Assert.IsTrue(body.GetComponent<Collider>().enabled, "but it still takes taps");
            Transform model = building.transform.Find("Model");
            Assert.IsNotNull(model, "the model");
            Assert.IsTrue(model.gameObject.activeInHierarchy);
            Assert.Greater(Shown(building).Length, 0, "something is drawn");
            Assert.IsTrue(Shown(building).All(r => r.transform.IsChildOf(model)), "only the model is drawn");
            Assert.AreEqual(0, model.GetComponentsInChildren<Collider>(true).Length, "the model adds no colliders");
            Assert.AreEqual(180f, model.localEulerAngles.y, 0.01f, "front to the camera side, like the gold vault");
        }

        [Test]
        public void Veins_ShowTheRockModel_GoldOnlyOnTheRichVein_GreyRockStillMarksTheGrid()
        {
            foreach (OreVeinView vein in Object.FindObjectsByType<OreVeinView>(FindObjectsSortMode.None))
            {
                Transform rock = vein.transform.Find("Rock");
                Assert.IsFalse(rock.GetComponent<MeshRenderer>().enabled, vein.name + ": grey rock hidden");
                Transform model = vein.transform.Find("Model");
                Assert.IsNotNull(model, vein.name + " model");
                Assert.IsTrue(model.GetComponentsInChildren<Renderer>().Any(r => r.name.StartsWith("OreVein_")), vein.name + " rock drawn");
                bool rich = vein.Definition.GoldGradeGramsPerTon >= 8f;
                bool streaks = model.GetComponentsInChildren<Renderer>().Any(r => r.name.StartsWith("OreVeinGold_"));
                Assert.AreEqual(rich, streaks, vein.name + " (" + vein.Definition.GoldGradeGramsPerTon + " g/t) gold streaks");

                Vector2Int cell = BuildGrid.WorldToCell(rock.GetComponent<Renderer>().bounds.center);
                Assert.AreEqual(CellUse.Vein, ConstructionSystem.Current.Grid.Get(cell).Use, vein.name + ": its cells are still taken");
            }
            Assert.IsTrue(GameObject.Find("TestMine/OreVeins/Vein_TestB").GetComponentsInChildren<Renderer>().Any(r => r.name.StartsWith("OreVeinGold_")),
                "Test Vein B (9 g/t) shows gold");
        }

        [UnityTest]
        public IEnumerator NewGuardPost_LooksLikeTheFirst() => NewBuilding_LooksLikeTheFirst("building.guard_post_basic", "GuardPost");

        [UnityTest]
        public IEnumerator NewFuelTank_LooksLikeTheFirst() => NewBuilding_LooksLikeTheFirst("building.fuel_tank_basic", "FuelTank");

        private static IEnumerator NewBuilding_LooksLikeTheFirst(string card, string name)
        {
            ConstructionSystem construction = ConstructionSystem.Current;
            BuildResult result = construction.TryBuild(construction.Cards[card], SouthWest, BuildingRotation.Deg0, out GameId id, out PlacementCheck check);
            Assert.AreEqual(BuildResult.Success, result, check.ToString());
            yield return null;
            GameObject first = GameObject.Find("TestMine/Buildings/" + name);
            GameObject built = construction.FindPlaced(id).gameObject;
            Assert.AreEqual(Shown(first).Length, Shown(built).Length, "same look");
            Assert.IsNotNull(built.transform.Find("Model"), "the copy has the model");
            Assert.IsFalse(built.transform.Find("Body").GetComponent<MeshRenderer>().enabled, "the copy hides its box too");
        }
    }
}
