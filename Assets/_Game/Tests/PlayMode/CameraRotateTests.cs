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
    /// STEP 035: camera rotation in the real test mine — turns around the screen center, any angle,
    /// whole mine still fits when zoomed out, no pan mixed into a rotating frame, pan still 1:1 afterwards.
    /// (카메라 회전: 화면 가운데를 중심으로 돌기, 자유 각도, 전체 보기 유지, 회전 중 이동 섞이지 않음)
    /// </summary>
    public class CameraRotateTests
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

        private void AssertWholeMineOnScreen(string when)
        {
            Vector3 c = _rig.AreaCenter;
            Vector3 h = _rig.AreaSize * 0.5f;
            for (int sx = -1; sx <= 1; sx += 2)
            {
                for (int sz = -1; sz <= 1; sz += 2)
                {
                    Vector3 corner = new Vector3(c.x + sx * h.x, 0f, c.z + sz * h.z);
                    Vector3 v = _cam.WorldToViewportPoint(corner);
                    Assert.Greater(v.z, 0f, when + ": corner in front of the camera");
                    Assert.That(v.x, Is.InRange(-0.001f, 1.001f), when + ": corner " + corner + " inside left/right");
                    Assert.That(v.y, Is.InRange(-0.001f, 1.001f), when + ": corner " + corner + " inside top/bottom");
                }
            }
        }

        [Test]
        public void Rotate_TurnsAroundScreenCenter()
        {
            Frame(2, InputCommand.Zoom(Center, 2f)); // zoom in a bit so the focus is meaningful
            Vector3 focus = _rig.Focus;
            float pitch = _rig.Pitch;
            float yaw = _rig.Yaw;

            Frame(2, InputCommand.Rotate(Center, 30f));

            Assert.AreEqual(Mathf.Repeat(yaw + 30f, 360f), _rig.Yaw, 0.01f, "positive value turns by that many degrees");
            Assert.AreEqual(pitch, _rig.Pitch, 0.001f, "look-down angle stays the same");
            Assert.Less(Vector3.Distance(focus, _rig.Focus), 0.001f, "the center point does not move");
            Assert.Less(Vector3.Distance(focus, GroundUnder(Center)), 0.05f, "screen center still shows the same ground");
        }

        [Test]
        public void Rotate_AnyAngle_WrapsAround()
        {
            float yaw = _rig.Yaw;
            for (int i = 0; i < 12; i++)
            {
                Frame(2, InputCommand.Rotate(Center, 30f));
            }
            Assert.AreEqual(Mathf.Repeat(yaw, 360f), _rig.Yaw, 0.05f, "a full turn comes back to the start");

            Frame(2, InputCommand.Rotate(Center, -100f));
            Assert.AreEqual(Mathf.Repeat(yaw - 100f, 360f), _rig.Yaw, 0.05f, "negative turns the other way");
            Assert.That(_rig.Yaw, Is.InRange(0f, 360f));
        }

        [Test]
        public void FullyZoomedOut_WholeMineStaysVisible_AtEveryAngle()
        {
            Frame(0); // controller takes its first look
            for (int i = 0; i < 8; i++)
            {
                Frame(2, InputCommand.Rotate(Center, 25f));
                Settle(30);
                Assert.AreEqual(_rig.FitDistance, _rig.Distance, 0.02f, "stays fully zoomed out at yaw " + _rig.Yaw);
                AssertWholeMineOnScreen("yaw " + _rig.Yaw);
            }
        }

        [Test]
        public void ZoomedIn_RotationKeepsDistance()
        {
            Frame(2, InputCommand.Zoom(Center, 3f));
            float zoomed = _rig.Distance;
            Frame(2, InputCommand.Rotate(Center, 70f));
            Settle(30);
            Assert.AreEqual(zoomed, _rig.Distance, 0.02f);
        }

        [Test]
        public void RotateFrame_DoesNotPan_AndStopsGlide()
        {
            Frame(2, InputCommand.Zoom(Center, 2f));
            for (int i = 0; i < 5; i++)
            {
                Frame(1, InputCommand.Pan(Center + new Vector2(10, 0), new Vector2(10, 0)));
            }
            Assert.Greater(_controller.Velocity.magnitude, 0.5f);

            Vector3 focus = _rig.Focus;
            Frame(2, InputCommand.Rotate(Center, 15f), InputCommand.Pan(Center + new Vector2(80, 0), new Vector2(80, 0)));
            Assert.Less(Vector3.Distance(focus, _rig.Focus), 0.001f, "no pan mixed into a rotating frame");
            Assert.AreEqual(Vector3.zero, _controller.Velocity, "rotation stops the glide");
        }

        [Test]
        public void AfterRotation_PanStillFollowsFinger()
        {
            Frame(2, InputCommand.Zoom(Center, 2.5f));
            Frame(2, InputCommand.Rotate(Center, 100f));

            var delta = new Vector2(40f, -30f);
            Vector3 grabbed = GroundUnder(Center);
            Frame(1, InputCommand.Pan(Center + delta, delta));
            Assert.Less(Vector3.Distance(grabbed, GroundUnder(Center + delta)), 0.05f, "1:1 drag at a new angle");
        }

        [Test]
        public void WheelZoomThenRotate_ArrivesAtWheelTarget()
        {
            float start = _rig.Distance;
            Frame(0, InputCommand.Zoom(Center, 1.5f));
            Frame(0, InputCommand.Rotate(Center, 20f)); // rotating during a wheel zoom does not cancel it
            Settle();
            Assert.AreEqual(start / 1.5f, _rig.Distance, 0.05f);
        }

        [UnityTest]
        public IEnumerator FullyZoomedOut_ScreenShapeChange_StaysFullyZoomedOut()
        {
            Frame(0); // controller remembers the current distance
            float originalAspect = _cam.aspect;
            try
            {
                _cam.aspect = 16f / 9f;
                yield return null; // rig notices and refits limits
                Settle(60);
                Assert.AreEqual(_rig.FitDistance, _rig.Distance, 0.02f, "not pulled back to the old screen's distance");
                AssertWholeMineOnScreen("16:9");
            }
            finally
            {
                _cam.aspect = originalAspect;
                _cam.ResetAspect();
            }
        }
    }
}
