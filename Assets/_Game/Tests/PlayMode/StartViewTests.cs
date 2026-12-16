using System.Collections;
using System.Collections.Generic;
using GoldMineFrontier.Input;
using GoldMineFrontier.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GoldMineFrontier.Tests.PlayMode
{
    /// <summary>
    /// STEP 111: the game opens close enough to see people, and zooming out still shows the whole mine.
    /// (게임을 켜면 가까운 화면에서 시작하고, 축소하면 광산 전체가 보이는지)
    /// </summary>
    public class StartViewTests
    {
        private QuarterViewCamera _rig;
        private QuarterViewCameraController _controller;
        private Camera _cam;

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            yield return SceneManager.LoadSceneAsync("TestMine", LoadSceneMode.Single);
            yield return null;
            _cam = Camera.main;
            _rig = _cam.GetComponent<QuarterViewCamera>();
            _controller = _cam.GetComponent<QuarterViewCameraController>();
            _controller.enabled = false; // real mouse input must not interfere
        }

        [Test]
        public void GameOpens_CloseToTheWorkingArea()
        {
            Assert.Greater(_rig.StartDistance, 0f);
            Assert.AreEqual(_rig.StartDistance, _rig.Distance, 0.01f);
            Assert.Less(_rig.Distance, _rig.FitDistance * 0.6f, "clearly closer than the whole-mine view");
            Assert.Greater(_rig.Distance, _rig.MinDistance, "the player can still zoom in");
            Assert.AreEqual(_rig.StartFocus.x, _rig.Focus.x, 0.01f);
            Assert.AreEqual(_rig.StartFocus.z, _rig.Focus.z, 0.01f);
        }

        [UnityTest]
        public IEnumerator StartView_ShowsTheFirstWorkplaces_OnEveryPhoneShape()
        {
            try
            {
                foreach (float aspect in new[] { 16f / 9f, 20f / 9f })
                {
                    _cam.aspect = aspect;
                    yield return null; // LateUpdate notices the new shape
                    Assert.AreEqual(_rig.StartDistance, _rig.Distance, 0.01f, "a new screen shape keeps the close view");
                    foreach (string path in new[] { "TestMine/OreVeins/Vein_TestA", "TestMine/Buildings/OreStorage" })
                    {
                        Vector3 v = _cam.WorldToViewportPoint(GameObject.Find(path).transform.position);
                        Assert.That(v.x, Is.InRange(0.05f, 0.95f), path + " left/right at aspect " + aspect);
                        Assert.That(v.y, Is.InRange(0.1f, 0.9f), path + " top/bottom at aspect " + aspect);
                    }
                }
            }
            finally
            {
                _cam.ResetAspect();
            }
        }

        [Test]
        public void ZoomingOut_FromTheStart_ReachesTheWholeMineView()
        {
            var center = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            for (int i = 0; i < 10; i++)
            {
                _controller.ProcessFrame(new List<InputCommand> { InputCommand.Zoom(center, 0.7f) }, 2, true, 1f / 30f);
            }
            Assert.AreEqual(_rig.FitDistance, _rig.Distance, 0.02f);
        }
    }
}
