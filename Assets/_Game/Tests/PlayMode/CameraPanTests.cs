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
    /// STEP 033: camera pan in the real test mine — finger tracking, glide, and the map boundary.
    /// Commands are fed directly to the controller (the same path GameInput uses every frame).
    /// (카메라 이동: 손가락 따라오기, 놓은 뒤 미끄러짐, 맵 경계)
    /// </summary>
    public class CameraPanTests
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
            Assert.IsNotNull(_controller, "Main Camera needs QuarterViewCameraController");
            _controller.enabled = false; // the test drives it; real mouse input must not interfere
            _controller.StopGlide();
        }

        private void Pan(Vector2 position, Vector2 delta, int fingers = 1)
        {
            var commands = new List<InputCommand> { InputCommand.Pan(position, delta) };
            _controller.ProcessFrame(commands, fingers, true, Dt);
        }

        private void Idle(int fingers = 0, bool enabled = true)
        {
            _controller.ProcessFrame(new List<InputCommand>(), fingers, enabled, Dt);
        }

        private Vector3 GroundUnder(Vector2 screen)
        {
            Assert.IsTrue(QuarterViewMath.TryRayToGround(_cam.ScreenPointToRay(screen), 0f, out Vector3 p));
            return p;
        }

        [Test]
        public void Drag_KeepsGroundPointUnderFinger()
        {
            var start = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            var delta = new Vector2(Screen.width * 0.05f, -Screen.height * 0.04f); // small drag, stays inside the map
            Vector3 grabbed = GroundUnder(start);

            Pan(start + delta, delta);

            Vector3 nowUnderFinger = GroundUnder(start + delta);
            Assert.Less(Vector3.Distance(grabbed, nowUnderFinger), 0.05f, "the grabbed ground point follows the finger");
            Assert.Greater(Vector3.Distance(Vector3.zero, _rig.Focus), 0.5f, "the view actually moved");
        }

        [Test]
        public void DragRight_MovesViewLeftOverGround()
        {
            Vector3 before = _rig.Focus;
            var p = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            Pan(p + new Vector2(50, 0), new Vector2(50, 0));
            Vector3 moved = _rig.Focus - before;
            Vector3 screenRightOnGround = Vector3.ProjectOnPlane(_cam.transform.right, Vector3.up).normalized;
            Assert.Less(Vector3.Dot(moved, screenRightOnGround), 0f, "dragging the map right shows what is to the left");
        }

        [Test]
        public void HugeDrag_CannotLeaveMine()
        {
            var p = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            for (int i = 0; i < 40; i++)
            {
                Pan(p + new Vector2(0, -200), new Vector2(0, -200)); // drag far, again and again
                Pan(p + new Vector2(300, 0), new Vector2(300, 0));
            }
            AssertFocusInsideMine();
        }

        [Test]
        public void Release_Glides_ThenStops_InsideMine()
        {
            var p = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            for (int i = 0; i < 5; i++)
            {
                Pan(p + new Vector2(8, 0), new Vector2(8, 0)); // steady drag
            }
            Assert.Greater(_controller.Velocity.magnitude, 0.5f, "drag speed measured");

            Vector3 atRelease = _rig.Focus;
            Idle();
            Assert.Greater(Vector3.Distance(atRelease, _rig.Focus), 0.01f, "keeps moving a bit after release");

            for (int i = 0; i < 120 && _controller.Velocity != Vector3.zero; i++)
            {
                Idle();
            }
            Assert.AreEqual(Vector3.zero, _controller.Velocity, "glide stops within 4 seconds");
            AssertFocusInsideMine();
        }

        [Test]
        public void HoldingStill_BeforeRelease_DoesNotGlide()
        {
            var p = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            for (int i = 0; i < 5; i++)
            {
                Pan(p + new Vector2(8, 0), new Vector2(8, 0));
            }
            for (int i = 0; i < 15; i++)
            {
                Idle(fingers: 1); // finger stays on the screen without moving for 0.5 s
            }
            Vector3 atRelease = _rig.Focus;
            Idle();
            Assert.Less(Vector3.Distance(atRelease, _rig.Focus), 0.01f);
        }

        [Test]
        public void TouchingScreen_OrBlockedInput_StopsGlide()
        {
            var p = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            for (int i = 0; i < 5; i++)
            {
                Pan(p + new Vector2(0, 10), new Vector2(0, 10));
            }
            Idle();
            Idle(enabled: false); // popup opened
            Assert.AreEqual(Vector3.zero, _controller.Velocity);

            for (int i = 0; i < 5; i++)
            {
                Pan(p + new Vector2(0, 10), new Vector2(0, 10));
            }
            Idle();
            Vector3 grabbed = _rig.Focus;
            for (int i = 0; i < 10; i++)
            {
                Idle(fingers: 1); // finger touches and holds: glide fades out quickly
            }
            Idle();
            Idle();
            Assert.Less(_controller.Velocity.magnitude, 0.5f);
            Assert.Less(Vector3.Distance(grabbed, _rig.Focus), 3f);
        }

        [Test]
        public void Tap_DoesNotMoveView()
        {
            // (Zoom moves the view toward the pointed spot since STEP 034 — see CameraZoomTests.)
            Vector3 before = _rig.Focus;
            var commands = new List<InputCommand>
            {
                InputCommand.Tap(new Vector2(100, 100)),
            };
            _controller.ProcessFrame(commands, 0, true, Dt);
            Assert.AreEqual(before, _rig.Focus);
        }

        private void AssertFocusInsideMine()
        {
            Vector3 half = _rig.AreaSize * 0.5f;
            Vector3 f = _rig.Focus - _rig.AreaCenter;
            Assert.That(f.x, Is.InRange(-half.x - 1e-3f, half.x + 1e-3f), "focus x inside mine");
            Assert.That(f.z, Is.InRange(-half.z - 1e-3f, half.z + 1e-3f), "focus z inside mine");
            Assert.AreEqual(0f, _rig.Focus.y, 1e-4f, "focus stays on the ground");
        }
    }
}
