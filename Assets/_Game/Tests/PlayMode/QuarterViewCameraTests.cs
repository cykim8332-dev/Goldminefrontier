using System.Collections;
using GoldMineFrontier.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GoldMineFrontier.Tests.PlayMode
{
    /// <summary>
    /// STEP 031: the real game camera in the test mine shows the whole mine and every building.
    /// (실제 게임 카메라가 광산 전체와 모든 건물을 화면에 담는지)
    /// </summary>
    public class QuarterViewCameraTests
    {
        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            yield return SceneManager.LoadSceneAsync("TestMine", LoadSceneMode.Single);
            yield return null; // let LateUpdate run once
            Rig().FitWholeArea(); // the game opens closer (STEP 111, see StartViewTests); these tests check the whole-mine view
        }

        private static QuarterViewCamera Rig()
        {
            Assert.IsNotNull(Camera.main, "main camera");
            var rig = Camera.main.GetComponent<QuarterViewCamera>();
            Assert.IsNotNull(rig, "Main Camera needs QuarterViewCamera");
            return rig;
        }

        [Test]
        public void MainCamera_IsPerspectiveQuarterView()
        {
            QuarterViewCamera rig = Rig();
            Camera cam = Camera.main;
            Assert.IsFalse(cam.orthographic, "developer choice: perspective");
            Assert.AreEqual(rig.VerticalFov, cam.fieldOfView, 0.01f);
            Assert.AreEqual(50f, cam.transform.eulerAngles.x, 0.01f);
            Assert.AreEqual(45f, cam.transform.eulerAngles.y, 0.01f);
            Assert.AreEqual(rig.FitDistance, rig.Distance, 0.01f, "whole-mine view");
            Assert.Less(cam.nearClipPlane, 1f);
            Assert.Greater(cam.farClipPlane, rig.Distance + 60f);
        }

        [Test]
        public void WholeMineBoundary_IsOnScreen()
        {
            Camera cam = Camera.main;
            foreach (string wall in new[] { "Boundary_North", "Boundary_South", "Boundary_East", "Boundary_West" })
            {
                AssertBoundsOnScreen(cam, GameObject.Find("TestMine/Map/Boundary/" + wall).GetComponent<Renderer>().bounds, wall);
            }
        }

        [Test]
        public void EveryVeinAndBuilding_IsOnScreen()
        {
            Camera cam = Camera.main;
            foreach (string group in new[] { "TestMine/OreVeins", "TestMine/Buildings" })
            {
                foreach (Transform t in GameObject.Find(group).transform)
                {
                    AssertBoundsOnScreen(cam, t.GetComponentInChildren<Renderer>().bounds, t.name);
                }
            }
        }

        [UnityTest]
        public IEnumerator Refit_AfterAspectChange_KeepsMineOnScreen()
        {
            Camera cam = Camera.main;
            QuarterViewCamera rig = Rig();
            float originalAspect = cam.aspect;
            try
            {
                foreach (float aspect in new[] { 16f / 9f, 20f / 9f, 4f / 3f })
                {
                    cam.aspect = aspect; // simulates a different phone screen
                    yield return null;   // LateUpdate notices and refits
                    WholeMineBoundary_IsOnScreen();
                    Assert.AreEqual(rig.FitDistance, rig.Distance, 0.01f);
                }
            }
            finally
            {
                cam.aspect = originalAspect;
                cam.ResetAspect();
            }
        }

        private static void AssertBoundsOnScreen(Camera cam, Bounds b, string name)
        {
            Vector3 min = b.min, max = b.max;
            for (int i = 0; i < 8; i++)
            {
                var corner = new Vector3((i & 1) == 0 ? min.x : max.x, (i & 2) == 0 ? min.y : max.y, (i & 4) == 0 ? min.z : max.z);
                Vector3 v = cam.WorldToViewportPoint(corner);
                Assert.Greater(v.z, 0f, name + " behind camera");
                Assert.That(v.x, Is.InRange(0f, 1f), name + " off screen (x) at aspect " + cam.aspect);
                Assert.That(v.y, Is.InRange(0f, 1f), name + " off screen (y) at aspect " + cam.aspect);
            }
        }
    }
}
