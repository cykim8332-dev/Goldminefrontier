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
        private static readonly string[] BuildingNames = { "OreStorage", "Crusher", "GoldProcessing", "GoldVault", "GuardPost", "FuelTank" }; // FuelTank: STEP 075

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
        public void TemporaryBuildings_ExistInsideMine_WithColliders()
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

        // ---------- STEP 030: grid and scale ----------

        [Test]
        public void Buildings_SnapToBuildGrid()
        {
            var gridOrigin = new Vector2(-MineHalfSize, -MineHalfSize);
            Assert.AreEqual(0f, (MineHalfSize * 2) % WorldScale.CellSize, "mine edge must be whole cells");
            foreach (Transform building in Find("TestMine/Buildings"))
            {
                Bounds b = RendererBounds(building);
                float cellsX = b.size.x / WorldScale.CellSize, cellsZ = b.size.z / WorldScale.CellSize;
                Assert.AreEqual(Mathf.Round(cellsX), cellsX, 0.001f, building.name + " width must be whole cells");
                Assert.AreEqual(Mathf.Round(cellsZ), cellsZ, 0.001f, building.name + " depth must be whole cells");
                var cells = new Vector2Int(Mathf.RoundToInt(cellsX), Mathf.RoundToInt(cellsZ));
                Assert.IsTrue(WorldScale.IsOnGrid(new Vector2(b.center.x, b.center.z), cells, gridOrigin),
                    building.name + " must sit on grid lines");
            }
        }

        [Test]
        public void GoldVault_MatchesItsDefinitionFootprint()
        {
            // building.gold_vault_basic has a 2 x 2 cell footprint.
            Bounds b = RendererBounds(Find("TestMine/Buildings/GoldVault"));
            Assert.AreEqual(WorldScale.CellsToMeters(2), b.size.x, 0.01f);
            Assert.AreEqual(WorldScale.CellsToMeters(2), b.size.z, 0.01f);
        }

        [Test]
        public void ScaleReferences_MatchWorldScale()
        {
            Transform refs = Find("TestMine/ScaleReference");
            foreach (Transform t in refs)
            {
                t.gameObject.SetActive(true); // the two machine boxes are switched off in the game since STEP 119-B (KI-024)
            }
            Bounds testSpace = RendererBounds(Find("TestMine/Map/TestSpace"));
            foreach (Transform t in refs)
            {
                Bounds b = RendererBounds(t);
                Assert.AreEqual(WorldScale.GroundHeight, b.min.y, 0.01f, t.name + " must stand on the ground");
                Assert.IsTrue(b.min.x >= testSpace.min.x && b.max.x <= testSpace.max.x && b.min.z >= testSpace.min.z && b.max.z <= testSpace.max.z,
                    t.name + " must be inside the test space");
                if (t.name.StartsWith("Miner"))
                {
                    Assert.AreEqual(WorldScale.MinerHeight, b.size.y, 0.01f, t.name);
                }
            }
            // Compare with a 1 cm tolerance (Vector3.Equals is exact and fails on float rounding).
            Vector3 truck = RendererBounds(refs.Find("DumpTruck_2.6x3x7m")).size;
            Vector3 excavator = RendererBounds(refs.Find("Excavator_3x3.2x5m")).size;
            Assert.Less(Vector3.Distance(WorldScale.DumpTruckSize, truck), 0.01f, "truck size " + truck);
            Assert.Less(Vector3.Distance(WorldScale.ExcavatorSize, excavator), 0.01f, "excavator size " + excavator);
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
