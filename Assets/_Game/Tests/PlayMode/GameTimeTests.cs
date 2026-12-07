using System.Collections;
using GoldMineFrontier.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GoldMineFrontier.Tests.PlayMode
{
    /// <summary>
    /// STEP 037: the game time system in the real scene — set up under GameBootstrap, starts first, runs on real time,
    /// publishes minute events on the game's EventBus, survives scene reloads.
    /// (게임 시간 시스템: 시작 담당 아래, 가장 먼저 시작, 현실 시간으로 진행, 1분 알림, 장면 재로드에도 유지)
    /// </summary>
    public class GameTimeTests
    {
        private int _minuteEvents;

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            yield return SceneManager.LoadSceneAsync("TestMine", LoadSceneMode.Single);
            yield return null;
            _minuteEvents = 0;
        }

        private void OnMinute(GameMinutePassedEvent e) => _minuteEvents++;

        [Test]
        public void TimeSystem_IsSetUp_AndRunning()
        {
            GameTimeSystem time = GameTimeSystem.Current;
            Assert.IsNotNull(time, "GameTime started");
            Assert.AreSame(GameBootstrap.Instance.transform, time.transform.parent, "child of GameBootstrap");
            Assert.AreEqual(SystemInitOrder.Time, time.InitOrder);
            Assert.Less(time.InitOrder, SystemInitOrder.Input, "starts before input and all game systems");
            Assert.IsNotNull(time.Clock);
            Assert.AreEqual(2f, time.Clock.MinutesPerRealSecond, "developer decision: one day = 12 real minutes");
            Assert.GreaterOrEqual(time.Clock.TotalMinutes, GameClock.ToTotalMinutes(1, 6, 0), "starts day 1 06:00 or later");
            Assert.AreEqual(1f, time.SpeedMultiplier);
        }

        [UnityTest]
        public IEnumerator Clock_Advances_WithRealTime_AndPublishesMinutes()
        {
            GameTimeSystem time = GameTimeSystem.Current;
            EventBus bus = GameBootstrap.Instance.Events;
            bus.Subscribe<GameMinutePassedEvent>(OnMinute);
            try
            {
                long start = time.Clock.TotalMinutes;
                double startExact = start + time.Clock.MinuteFraction;
                float realStart = Time.realtimeSinceStartup;
                yield return new WaitForSecondsRealtime(1.6f);
                float real = Time.realtimeSinceStartup - realStart;
                double gained = time.Clock.TotalMinutes + time.Clock.MinuteFraction - startExact;

                Assert.GreaterOrEqual(time.Clock.TotalMinutes - start, 2, "about 2 game minutes per real second");
                Assert.AreEqual(time.Clock.TotalMinutes - start, _minuteEvents, "one event per minute on the game bus");
                Assert.LessOrEqual(gained, real * 2f + 0.01, "never faster than 2 min per real second");
                Assert.Greater(time.SimulationDeltaTime, 0f);
                Assert.LessOrEqual(time.SimulationDeltaTime, GameClock.MaxRealSecondsPerStep);
            }
            finally
            {
                bus.Unsubscribe<GameMinutePassedEvent>(OnMinute);
            }
        }

        [UnityTest]
        public IEnumerator SceneReload_KeepsTheSameClock()
        {
            GameClock clock = GameTimeSystem.Current.Clock;
            long before = clock.TotalMinutes;
            yield return SceneManager.LoadSceneAsync("TestMine", LoadSceneMode.Single);
            yield return null;
            Assert.AreSame(clock, GameTimeSystem.Current.Clock, "time continues across scene loads");
            Assert.GreaterOrEqual(GameTimeSystem.Current.Clock.TotalMinutes, before);
        }
    }
}
