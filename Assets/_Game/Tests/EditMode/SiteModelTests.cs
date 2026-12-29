using System.Linq;
using GoldMineFrontier.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace GoldMineFrontier.Tests.EditMode
{
    /// <summary>
    /// STEP 119-A: the ore storage, guard post, fuel tank and ore vein models (made in Blender, ArtSource/Buildings/site_buildings.py)
    /// fit their cells, stand on the ground, keep the triangle budget of ART_GUIDE.md 4 and carry no colliders; the vein prefab draws the
    /// model while its rock still marks the grid and takes taps; gold streaks are only for gold-rich veins.
    /// (현장 건물·광맥 모델: 칸 크기·바닥·삼각형 예산·충돌체 없음, 광맥 프리팹 연결, 금 줄무늬는 금 많은 광맥만)
    /// </summary>
    public class SiteModelTests
    {
        private const string Models = "Assets/_Game/Art/Models/";

        private static GameObject Load(string path)
        {
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Assert.IsNotNull(go, path);
            return go;
        }

        private static Bounds Close(GameObject model)
        {
            Renderer[] close = model.GetComponentsInChildren<Renderer>(true).Where(r => r.name.EndsWith("_LOD0")).ToArray();
            Assert.Greater(close.Length, 0, model.name + " close version");
            Bounds b = close[0].bounds;
            foreach (Renderer r in close)
            {
                b.Encapsulate(r.bounds);
            }
            return b;
        }

        private static int Triangles(GameObject model, string suffix) =>
            model.GetComponentsInChildren<MeshFilter>(true).Where(f => f.name.EndsWith(suffix)).Sum(f => f.sharedMesh.triangles.Length / 3);

        [TestCase("Buildings/OreStorage.fbx", 8f, 6f, 3f)]
        [TestCase("Buildings/GuardPost.fbx", 4f, 4f, 4f)]
        [TestCase("Buildings/FuelTank.fbx", 4f, 4f, 4f)]
        public void Building_FitsItsCells_StandsOnTheGround_AndKeepsTheBudget(string file, float width, float length, float height)
        {
            GameObject model = Load(Models + file);
            Bounds b = Close(model);
            Assert.LessOrEqual(b.size.x, width + 0.01f, "width");
            Assert.LessOrEqual(b.size.z, length + 0.01f, "length");
            Assert.LessOrEqual(b.size.y, height + 0.01f, "height");
            Assert.AreEqual(0f, b.min.y, 0.02f, "on the ground");
            Assert.AreEqual(0f, b.center.x, 0.05f, "pivot in the middle");
            Assert.AreEqual(0f, b.center.z, 0.05f, "pivot in the middle");
            int close = Triangles(model, "_LOD0"), far = Triangles(model, "_LOD1");
            Assert.LessOrEqual(close, 10000, "close version within the building budget");
            Assert.LessOrEqual(far, 2400, "far version within the budget");
            Assert.Less(far, close / 2, "the far version is much lighter");
            Assert.AreEqual(1, model.GetComponentsInChildren<LODGroup>(true).Length, "one close/far switch");
            Assert.AreEqual(0, model.GetComponentsInChildren<Collider>(true).Length, "no colliders in the model");
            Assert.AreEqual(1, model.GetComponentsInChildren<Renderer>(true).SelectMany(r => r.sharedMaterials).Distinct().Count(), "one material");
        }

        [Test]
        public void Vein_KeepsTheVeinBudget_AndHasGoldStreaks()
        {
            GameObject model = Load(SiteModelSetup.VeinModel);
            int close = Triangles(model, "_LOD0"), far = Triangles(model, "_LOD1");
            Assert.That(close, Is.InRange(1500, 3000), "close rock and streaks (ART_GUIDE 4: 1,500 to 3,000)");
            Assert.LessOrEqual(far, 700, "far version about 500");
            Assert.IsNotNull(model.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "OreVeinGold_LOD0"));
            Assert.IsNotNull(model.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "OreVeinGold_LOD1"));
            Assert.AreEqual(0, model.GetComponentsInChildren<Collider>(true).Length, "no colliders in the model");
            Assert.AreEqual(0f, Close(model).min.y, 0.1f, "sits on the ground (sunk a few centimetres)");
        }

        [Test]
        public void VeinPrefab_DrawsTheModel_TheRockStillMarksTheGrid_AndTakesTaps()
        {
            GameObject prefab = Load(SiteModelSetup.VeinPrefab);
            Transform rock = prefab.transform.Find("Rock");
            Assert.IsFalse(rock.GetComponent<MeshRenderer>().enabled, "the grey rock is not drawn");
            Assert.IsTrue(rock.GetComponent<Collider>().enabled, "the rock still takes taps");
            Transform model = prefab.transform.Find(SiteModelSetup.ModelName);
            Assert.IsNotNull(model, "the vein model");
            Assert.IsTrue(model.GetComponentsInChildren<Renderer>().Any(r => r.name == "OreVein_LOD0"));
            Assert.IsFalse(model.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("OreVeinGold_")).Any(t => t.gameObject.activeSelf),
                "no gold streaks unless the vein is gold-rich");

            SiteModelSetup.Fit(rock, model, out Vector3 position, out Vector3 scale);
            Assert.Less(Vector3.Distance(position, model.localPosition), 0.001f, "fitted to the rock");
            Assert.Less(Vector3.Distance(scale, model.localScale), 0.001f, "fitted to the rock");
            Bounds drawn = Close(model.gameObject);
            Bounds grey = rock.GetComponent<Renderer>().bounds;
            Assert.AreEqual(grey.size.x, drawn.size.x, 0.05f, "covers the rock across");
            Assert.AreEqual(grey.size.z, drawn.size.z, 0.05f, "covers the rock along");
            Assert.AreEqual(grey.max.y, drawn.max.y, 0.05f, "as high as the rock");
        }
    }
}
