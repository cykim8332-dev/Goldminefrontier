using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GoldMineFrontier.Tests.PlayMode
{
    /// <summary>
    /// STEP 119-B: the mine is drawn with a log fence instead of the yellow walls (the walls' colliders stay), the trees, rocks and mountains
    /// stand outside the fence without colliders, the ground, road and gravel yard have their textures, the sun and haze are set and the two
    /// machine scale boxes are switched off.
    /// (울타리·주변 숲과 산·땅/도로/자갈 마당 재질·햇빛과 안개·크기 비교 상자 꺼짐)
    /// </summary>
    public class SurroundingsSceneTests
    {
        private const float MineHalfSize = 30f;

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            yield return SceneManager.LoadSceneAsync("TestMine", LoadSceneMode.Single);
            yield return null;
        }

        private static Transform Find(string path)
        {
            GameObject go = GameObject.Find(path);
            Assert.IsNotNull(go, "Missing object: " + path);
            return go.transform;
        }

        [Test]
        public void Fence_ReplacesTheWalls_WhoseCollidersStay()
        {
            Transform fence = Find("TestMine/Map/BoundaryFence");
            CollectionAssert.AreEquivalent(new[] { "Fence_North", "Fence_South", "Fence_East", "Fence_West" }, fence.Cast<Transform>().Select(t => t.name).ToArray());
            foreach (Transform side in fence)
            {
                Assert.IsTrue(side.GetComponentsInChildren<Renderer>().Any(r => r.enabled), side.name + " is drawn");
                Assert.IsEmpty(side.GetComponentsInChildren<Collider>(), side.name + " adds no collider");
                Vector3 p = side.position;
                Assert.AreEqual(MineHalfSize, Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.z)), 0.01f, side.name + " stands on the boundary");
            }
            foreach (Transform wall in Find("TestMine/Map/Boundary"))
            {
                Assert.IsFalse(wall.GetComponent<Renderer>().enabled, wall.name + " is not drawn");
                Assert.IsTrue(wall.GetComponent<Collider>().enabled, wall.name + " still keeps things inside");
            }
        }

        [Test]
        public void Surroundings_StandOutsideTheFence_WithoutColliders()
        {
            Transform surroundings = Find("TestMine/Map/Surroundings");
            Assert.IsNotNull(surroundings.Find("Mountains"), "mountain ring");
            Assert.GreaterOrEqual(surroundings.childCount, 200, "trees, rocks, stumps and logs");
            Assert.IsEmpty(surroundings.GetComponentsInChildren<Collider>(true), "the surroundings never block taps or paths");
            foreach (Transform t in surroundings)
            {
                if (t.name == "Mountains")
                {
                    continue;
                }
                Vector3 p = t.position;
                Assert.Greater(Mathf.Max(Mathf.Abs(p.x), Mathf.Abs(p.z)), MineHalfSize + 1f, t.name + " stands outside the fence");
            }
        }

        [Test]
        public void GroundRoadAndYard_HaveTheirTextures()
        {
            Assert.AreEqual("M_Ground", Find("TestMine/Map/Ground").GetComponent<Renderer>().sharedMaterial.name);
            Assert.AreEqual("M_GravelYard", Find("TestMine/Map/TestSpace").GetComponent<Renderer>().sharedMaterial.name);
            Renderer[] road = Find("TestMine/TruckRoute_Test/Road").GetComponentsInChildren<Renderer>(); // the drawn road pieces (TruckRoute)
            Assert.IsNotEmpty(road, "road pieces");
            Assert.IsTrue(road.All(r => r.sharedMaterial.name == "M_Road"), "the truck road is gravel");
        }

        [Test]
        public void SunAndHaze_AreSet()
        {
            Light sun = Object.FindObjectsByType<Light>(FindObjectsSortMode.None).First(l => l.type == LightType.Directional);
            Assert.Greater(sun.color.r, sun.color.b, "warm sunlight");
            Assert.AreNotEqual(LightShadows.None, sun.shadows);
            Assert.IsTrue(RenderSettings.fog, "light haze far away");
            Assert.Greater(RenderSettings.fogStartDistance, 100f, "the haze starts beyond the mine");
        }

        [Test]
        public void MachineScaleBoxes_AreSwitchedOff()
        {
            Transform refs = Find("TestMine/ScaleReference");
            Assert.IsFalse(refs.Find("DumpTruck_2.6x3x7m").gameObject.activeSelf);
            Assert.IsFalse(refs.Find("Excavator_3x3.2x5m").gameObject.activeSelf);
            Assert.IsTrue(refs.Find("Miner_1.75m").gameObject.activeSelf, "the miners stay");
        }
    }
}
