using System.Collections;
using System.Collections.Generic;
using System.Linq;
using GoldMineFrontier.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GoldMineFrontier.Tests.PlayMode
{
    /// <summary>
    /// STEP 029: the test mine map (ground, boundary, 2 veins, 5 temporary buildings, test space, lighting).
    /// Sizes are temporary until STEP 030 fixes the world scale.
    /// (테스트 광산 맵 구성 검사: 지면·경계·광맥 2·임시 건물 5·테스트 공간·조명)
    /// </summary>
    public class TestMineSceneTests
    {
        private const string SceneName = "TestMine";
        private const float MineHalfSize = 30f; // mine area is 60 m x 60 m

        private static readonly string[] VeinNames = { "Vein_TestA", "Vein_TestB" };
        private static readonly string[] BuildingNames = { "OreStorage", "Crusher", "GoldProcessing", "GoldVault", "GuardPost" };

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            yield return SceneManager.LoadSceneAsync(SceneName, LoadSceneMode.Single);
        }

        private static Transform Find(string path)
        {
            GameObject go = GameObject.Find(path);
            Assert.IsNotNull(go, "Missing object: " + path);
            return go.transform;
        }

        private static Bounds RendererBounds(Transform t)
        {
            Renderer[] renderers = t.GetComponentsInChildren<Renderer>();
            Assert.IsNotEmpty(renderers, t.name + " has no renderer");
            Bounds b = renderers[0].bounds;
            foreach (Renderer r in renderers)
            {
                b.Encapsulate(r.bounds);
            }
            return b;
        }

        private static bool InsideMine(Bounds b)
        {
            return b.min.x > -MineHalfSize && b.max.x < MineHalfSize && b.min.z > -MineHalfSize && b.max.z < MineHalfSize;
        }

        [Test]
        public void Scene_IsActive_AndBootstrapIsReady()
        {
            Assert.AreEqual(SceneName, SceneManager.GetActiveScene().name);
            Assert.IsNotNull(GameBootstrap.Instance);
            Assert.AreEqual(SystemInitializer.InitState.Ready, GameBootstrap.Instance.State);
        }

        [Test]
        public void Ground_CoversWholeMine_AndHasCollider()
        {
            Transform ground = Find("TestMine/Map/Ground");
            Assert.IsNotNull(ground.GetComponent<Collider>(), "Ground needs a collider for later tap/raycast selection");
            Bounds b = RendererBounds(ground);
            Assert.AreEqual(0f, b.center.y, 0.01f, "ground height is y = 0");
            Assert.Greater(b.size.x, MineHalfSize * 2);
            Assert.Greater(b.size.z, MineHalfSize * 2);
        }

        [Test]
        public void Boundary_HasFourWalls_EnclosingMineArea()
        {
            Transform boundary = Find("TestMine/Map/Boundary");
            Assert.AreEqual(4, boundary.childCount);
            Bounds all = RendererBounds(boundary);
            Assert.AreEqual(MineHalfSize * 2, all.size.x, 1f);
            Assert.AreEqual(MineHalfSize * 2, all.size.z, 1f);
            Assert.AreEqual(0f, all.center.x, 0.01f);
            Assert.AreEqual(0f, all.center.z, 0.01f);
        }

        [Test]
        public void TwoOreVeins_ExistInsideMine_WithColliders()
        {
            Transform veins = Find("TestMine/OreVeins");
            CollectionAssert.AreEquivalent(VeinNames, veins.Cast<Transform>().Select(t => t.name).ToArray());
            foreach (Transform vein in veins)
            {
                Assert.IsNotNull(vein.GetComponentInChildren<Collider>(), vein.name + " needs a collider");
                Assert.IsTrue(InsideMine(RendererBounds(vein)), vein.name + " must be inside the mine boundary");
            }
        }

        [Test]
        public void FiveTemporaryBuildings_ExistInsideMine_WithColliders()
        {
            Transform buildings = Find("TestMine/Buildings");
            CollectionAssert.AreEquivalent(BuildingNames, buildings.Cast<Transform>().Select(t => t.name).ToArray());
            foreach (Transform building in buildings)
            {
                Assert.IsNotNull(building.GetComponentInChildren<Collider>(), building.name + " needs a collider");
                Bounds b = RendererBounds(building);
                Assert.IsTrue(InsideMine(b), building.name + " must be inside the mine boundary");
                Assert.AreEqual(0f, b.min.y, 0.01f, building.name + " must stand on the ground");
            }
        }

        [Test]
        public void VeinsBuildingsAndTestSpace_DoNotOverlap()
        {
            var areas = new List<KeyValuePair<string, Bounds>>();
            foreach (Transform t in Find("TestMine/OreVeins"))
            {
                areas.Add(new KeyValuePair<string, Bounds>(t.name, RendererBounds(t)));
            }
            foreach (Transform t in Find("TestMine/Buildings"))
            {
                areas.Add(new KeyValuePair<string, Bounds>(t.name, RendererBounds(t)));
            }
            Bounds testSpace = RendererBounds(Find("TestMine/Map/TestSpace"));
            Assert.IsTrue(InsideMine(testSpace), "test space must be inside the mine");
            areas.Add(new KeyValuePair<string, Bounds>("TestSpace", testSpace));

            for (int i = 0; i < areas.Count; i++)
            {
                for (int j = i + 1; j < areas.Count; j++)
                {
                    Bounds a = areas[i].Value, b = areas[j].Value;
                    bool overlapXZ = a.min.x < b.max.x && b.min.x < a.max.x && a.min.z < b.max.z && b.min.z < a.max.z;
                    Assert.IsFalse(overlapXZ, areas[i].Key + " overlaps " + areas[j].Key);
                }
            }
        }

        [Test]
        public void Lighting_And_Camera_ArePresent()
        {
            Light sun = Object.FindObjectsByType<Light>(FindObjectsSortMode.None).FirstOrDefault(l => l.type == LightType.Directional);
            Assert.IsNotNull(sun, "directional light");
            Assert.AreNotEqual(LightShadows.None, sun.shadows, "shadows help read height in quarter view");
            Assert.IsNotNull(Camera.main, "main camera");
        }

        [Test]
        public void AllRenderers_HaveMaterials()
        {
            foreach (Renderer r in Find("TestMine").GetComponentsInChildren<Renderer>())
            {
                Assert.IsNotNull(r.sharedMaterial, r.name + " has no material");
            }
        }
    }
}
