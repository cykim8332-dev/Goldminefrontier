using System.Collections;
using System.Collections.Generic;
using GoldMineFrontier.Core;
using GoldMineFrontier.Input;
using GoldMineFrontier.UI;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GoldMineFrontier.Tests.PlayMode
{
    /// <summary>
    /// STEP 038: pause and fast forward in the real scene — speed options 1/2/3, Unity time scale follows,
    /// no game minutes while paused, camera (real time) keeps working while paused.
    /// (일시 정지·배속: 1·2·3배, Unity 시간 배율 연동, 정지 중 게임 시간 없음, 정지 중에도 카메라 동작)
    /// </summary>
    public class GameSpeedTests
    {
        private GameTimeSystem _time;

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            yield return SceneManager.LoadSceneAsync("TestMine", LoadSceneMode.Single);
            yield return null;
            _time = GameTimeSystem.Current;
            Assert.IsNotNull(_time);
            _time.Resume();
            _time.SetSpeed(1f);
        }

        [TearDown]
        public void RestoreNormalSpeed()
        {
            if (_time != null)
            {
                _time.Resume();
                _time.SetSpeed(1f);
            }
            Assert.AreEqual(1f, Time.timeScale, "tests leave Unity at normal speed");
        }

        [Test]
        public void SpeedOptions_AreOneTwoThree()
        {
            CollectionAssert.AreEqual(new[] { 1f, 2f, 3f }, _time.SpeedOptions, "developer decision STEP 038");
            Assert.AreEqual(1f, _time.SpeedMultiplier);
            Assert.IsFalse(_time.IsPaused);
        }

        [Test]
        public void SetSpeed_AcceptsOnlyListedSpeeds_AndSetsUnityTimeScale()
        {
            Assert.IsTrue(_time.SetSpeed(3f));
            Assert.AreEqual(3f, Time.timeScale);
            Assert.AreEqual(6f, _time.Clock.MinutesPerRealSecond);

            Assert.IsFalse(_time.SetSpeed(5f), "not in the list");
            Assert.IsFalse(_time.SetSpeed(0f));
            Assert.AreEqual(3f, _time.SpeedMultiplier);

            _time.CycleSpeed();
            Assert.AreEqual(1f, _time.SpeedMultiplier, "after the fastest comes normal");
            _time.CycleSpeed();
            Assert.AreEqual(2f, _time.SpeedMultiplier);
        }

        [Test]
        public void Pause_SetsTimeScaleZero_AndResumeRestoresSpeed()
        {
            _time.SetSpeed(2f);
            _time.Pause();
            Assert.IsTrue(_time.IsPaused);
            Assert.AreEqual(0f, Time.timeScale);
            Assert.AreEqual(0f, _time.EffectiveSpeed);

            _time.SetSpeed(3f);
            Assert.IsTrue(_time.IsPaused, "picking a speed while paused stays paused");
            Assert.AreEqual(0f, Time.timeScale);

            _time.TogglePause();
            Assert.IsFalse(_time.IsPaused);
            Assert.AreEqual(3f, Time.timeScale);
        }

        [Test]
        public void LoadingASave_AppliesSavedPauseAndSpeed_ToUnityTime()
        {
            GameClock clock = _time.Clock;
            string normal = clock.CaptureJson();
            clock.SetSpeedMultiplier(3f);
            clock.SetPaused(true);
            string pausedFast = clock.CaptureJson();
            clock.RestoreJson(normal, 1);
            Assert.AreEqual(1f, Time.timeScale);

            clock.RestoreJson(pausedFast, 1);
            Assert.IsTrue(_time.IsPaused);
            Assert.AreEqual(0f, Time.timeScale, "restored pause reaches Unity time");
            _time.Resume();
            Assert.AreEqual(3f, Time.timeScale, "restored speed is used on resume");
        }

        [UnityTest]
        public IEnumerator WhilePaused_NoGameTime_NoMovement()
        {
            _time.Pause();
            long before = _time.Clock.TotalMinutes;
            double fractionBefore = _time.Clock.MinuteFraction;
            yield return new WaitForSecondsRealtime(1.2f);
            Assert.AreEqual(before, _time.Clock.TotalMinutes, "no game minutes (no production) while paused");
            Assert.AreEqual(fractionBefore, _time.Clock.MinuteFraction);
            Assert.AreEqual(0f, _time.SimulationDeltaTime, "no movement while paused");
        }

        [UnityTest]
        public IEnumerator FastForward_RunsGameTimeFaster()
        {
            _time.SetSpeed(3f);
            double start = _time.Clock.TotalMinutes + _time.Clock.MinuteFraction;
            float realStart = Time.realtimeSinceStartup;
            yield return new WaitForSecondsRealtime(1.2f);
            float real = Time.realtimeSinceStartup - realStart;
            double gained = _time.Clock.TotalMinutes + _time.Clock.MinuteFraction - start;
            Assert.Greater(gained, 4.0, "3x: about 6 game minutes per real second");
            Assert.LessOrEqual(gained, real * 6f + 0.01);
            Assert.Greater(_time.SimulationDeltaTime, 0f);
        }

        [UnityTest]
        public IEnumerator WhilePaused_CameraStillMoves()
        {
            Camera cam = Camera.main;
            QuarterViewCamera rig = cam.GetComponent<QuarterViewCamera>();
            QuarterViewCameraController controller = cam.GetComponent<QuarterViewCameraController>();
            controller.enabled = false;
            Vector2 c = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            controller.ProcessFrame(new List<InputCommand> { InputCommand.Zoom(c, 2f) }, 2, true, Time.unscaledDeltaTime);

            _time.Pause();
            yield return null;
            Vector3 focus = rig.Focus;
            float distance = rig.Distance;
            controller.ProcessFrame(new List<InputCommand> { InputCommand.Pan(c + new Vector2(60f, 0f), new Vector2(60f, 0f)) }, 1, true, Time.unscaledDeltaTime);
            controller.ProcessFrame(new List<InputCommand> { InputCommand.Zoom(c, 1.3f) }, 2, true, Time.unscaledDeltaTime);
            Assert.Greater(Vector3.Distance(focus, rig.Focus), 0.5f, "pan works while paused");
            Assert.Less(rig.Distance, distance, "zoom works while paused");
            Assert.AreEqual(0f, Time.timeScale);
        }
    }
}
