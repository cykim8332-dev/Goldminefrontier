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
    /// STEP 034: camera zoom in the real test mine — wheel (smooth) and pinch (direct), limits, zoom center, and pan together.
    /// (카메라 확대·축소: 휠은 부드럽게, 핀치는 즉시, 최소·최대 거리, 짚은 곳 중심, 이동과 함께 써도 안정)
    /// </summary>
    public class CameraZoomTests
    {
        private const float Dt = 1f / 30f;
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
            _rig.FitWholeArea(); // the game opens closer (STEP 111); these tests start from the whole-mine view
            _controller = _cam.GetComponent<QuarterViewCameraController>();
            _controller.enabled = false; // the test drives it; real mouse input must not interfere
        }

        private Vector2 Center => new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);

        private void Frame(int fingers, params InputCommand[] commands)
        {
            _controller.ProcessFrame(new List<InputCommand>(commands), fingers, true, Dt);
        }

        private void Settle(int frames = 90)
        {
            for (int i = 0; i < frames; i++)
            {
                Frame(0);
            }
        }

        private Vector3 GroundUnder(Vector2 screen)
        {
            Assert.IsTrue(QuarterViewMath.TryRayToGround(_cam.ScreenPointToRay(screen), 0f, out Vector3 p));
            return p;
        }

        [Test]
        public void WholeMineView_IsTheZoomOutLimit_WithSensibleLimits()
        {
            Assert.AreEqual(_rig.FitDistance, _rig.Distance, 0.01f);
            Assert.AreEqual(15f, _rig.MinDistance, 0.01f);
            Assert.Less(_rig.MinDistance, _rig.FitDistance);
        }

        [Test]
        public void Wheel_ZoomsSmoothly_ToTarget()
        {
            float start = _rig.Distance;
            Frame(0, InputCommand.Zoom(Center, 1.15f)); // one notch closer
            float afterOneFrame = _rig.Distance;
            Assert.Less(afterOneFrame, start, "starts moving closer at once");
            Assert.Greater(afterOneFrame, start / 1.15f + 0.01f, "but not in one jump (smooth)");

            Settle();
            Assert.AreEqual(start / 1.15f, _rig.Distance, 0.02f, "arrives at the target");
            Assert.AreEqual(_controller.TargetDistance, _rig.Distance, 0.02f);
        }

        [Test]
        public void Pinch_FollowsFingersDirectly()
        {
            float start = _rig.Distance;
            Frame(2, InputCommand.Zoom(Center, 1.5f));
            Assert.AreEqual(start / 1.5f, _rig.Distance, 0.01f, "pinch applies in the same frame");
            Frame(2, InputCommand.Zoom(Center, 0.8f));
            Assert.AreEqual(start / 1.5f / 0.8f, _rig.Distance, 0.01f, "pinch-in zooms back out");
        }

        [Test]
        public void ZoomStaysWithinLimits()
        {
            for (int i = 0; i < 60; i++)
            {
                Frame(0, InputCommand.Zoom(Center, 1.5f));
            }
            Settle();
            Assert.AreEqual(_rig.MinDistance, _rig.Distance, 0.02f, "cannot zoom in past the minimum");

            for (int i = 0; i < 60; i++)
            {
                Frame(2, InputCommand.Zoom(Center, 0.5f));
            }
            Assert.AreEqual(_rig.FitDistance, _rig.Distance, 0.02f, "cannot zoom out past the whole-mine view");
        }

        [Test]
        public void Zoom_KeepsPointedGroundUnderCursor()
        {
            var cursor = new Vector2(Screen.width * 0.62f, Screen.height * 0.45f); // off-center point inside the mine
            Vector3 pointed = GroundUnder(cursor);

            Frame(0, InputCommand.Zoom(cursor, 1.15f));
            Frame(0, InputCommand.Zoom(cursor, 1.15f));
            Settle();
            Assert.Less(_rig.Distance, _rig.FitDistance - 1f, "zoomed in");
            Assert.Less(Vector3.Distance(pointed, GroundUnder(cursor)), 0.1f, "wheel: the pointed spot stays under the cursor");

            Vector3 pinched = GroundUnder(cursor);
            Frame(2, InputCommand.Zoom(cursor, 1.3f));
            Assert.Less(Vector3.Distance(pinched, GroundUnder(cursor)), 0.1f, "pinch: the spot between the fingers stays");
        }

        [Test]
        public void Zoom_StopsGlide()
        {
            for (int i = 0; i < 5; i++)
            {
                Frame(1, InputCommand.Pan(Center + new Vector2(10, 0), new Vector2(10, 0)));
            }
            Assert.Greater(_controller.Velocity.magnitude, 0.5f);
            Frame(0, InputCommand.Zoom(Center, 1.15f));
            Assert.AreEqual(Vector3.zero, _controller.Velocity, "no drifting while zooming");
        }

        [Test]
        public void ZoomedIn_PanStillFollowsFinger_AndBoundaryHolds()
        {
            Frame(2, InputCommand.Zoom(Center, 4f));
            Assert.Less(_rig.Distance, 40f);

            var delta = new Vector2(40f, -30f);
            Vector3 grabbed = GroundUnder(Center);
            Frame(1, InputCommand.Pan(Center + delta, delta));
            Assert.Less(Vector3.Distance(grabbed, GroundUnder(Center + delta)), 0.05f, "1:1 drag also when close");

            for (int i = 0; i < 200; i++)
            {
                Frame(1, InputCommand.Pan(Center + new Vector2(300, 300), new Vector2(300, 300)));
            }
            Vector3 half = _rig.AreaSize * 0.5f;
            Assert.That(_rig.Focus.x, Is.InRange(-half.x - 1e-3f, half.x + 1e-3f));
            Assert.That(_rig.Focus.z, Is.InRange(-half.z - 1e-3f, half.z + 1e-3f));
        }

        [UnityTest]
        public IEnumerator ScreenShapeChange_KeepsZoomLevel()
        {
            Frame(2, InputCommand.Zoom(Center, 2f));
            float zoomed = _rig.Distance;
            float originalAspect = _cam.aspect;
            try
            {
                _cam.aspect = 16f / 9f;
                yield return null; // rig notices and refits limits
                Assert.AreEqual(zoomed, _rig.Distance, 0.01f, "zoomed-in view keeps its distance");
            }
            finally
            {
                _cam.aspect = originalAspect;
                _cam.ResetAspect();
            }
        }
    }
}
