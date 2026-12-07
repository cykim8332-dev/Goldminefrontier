using System.Collections.Generic;
using GoldMineFrontier.Core;
using NUnit.Framework;

namespace GoldMineFrontier.Tests.EditMode
{
    /// <summary>
    /// STEP 038: pause and fast forward on the game clock, and the key rule —
    /// the same game time gives the same production at any speed, frame rate or pause pattern.
    /// (일시 정지·배속, 그리고 같은 게임 시간이면 배속·프레임률·정지와 무관하게 생산량이 같다)
    /// </summary>
    public class GameSpeedTests
    {
        /// <summary>A stand-in production line: counts tonnes per game minute like the real systems will.</summary>
        private sealed class TestProduction
        {
            public const double TonnesPerHour = 37.3;
            public double Tonnes;
            public int Events;
            public void OnMinute(GameMinutePassedEvent e)
            {
                Tonnes += TonnesPerHour * GameClock.HoursPerMinuteEvent;
                Events++;
            }
        }

        private static GameClock NewClock(EventBus bus) => new GameClock(bus, GameClock.ToTotalMinutes(1, 6, 0), 2f);

        /// <summary>Runs frames until the clock reaches the target game time; returns production at that moment.</summary>
        private static TestProduction RunUntil(long targetMinutes, float speed, int fps, int pauseEveryFrames = 0)
        {
            var bus = new EventBus();
            var production = new TestProduction();
            bus.Subscribe<GameMinutePassedEvent>(production.OnMinute);
            GameClock clock = NewClock(bus);
            clock.SetSpeedMultiplier(speed);
            int frame = 0;
            while (clock.TotalMinutes < targetMinutes)
            {
                frame++;
                if (pauseEveryFrames > 0)
                {
                    clock.SetPaused(frame % pauseEveryFrames == 0); // stop now and then, like a player tapping pause
                }
                clock.Advance(1f / fps);
                Assert.Less(frame, 1000000, "clock must reach the target");
            }
            Assert.AreEqual(targetMinutes, clock.TotalMinutes, "minutes never jump past the target");
            return production;
        }

        [Test]
        public void DefaultIsNormalSpeed_NotPaused()
        {
            GameClock clock = NewClock(null);
            Assert.AreEqual(1f, clock.SpeedMultiplier);
            Assert.IsFalse(clock.IsPaused);
            Assert.AreEqual(2f, clock.MinutesPerRealSecond);
            Assert.AreEqual(2f, clock.BaseMinutesPerRealSecond);
        }

        [Test]
        public void FastForward_MakesMoreGameTimePerRealSecond()
        {
            GameClock clock = NewClock(null);
            Assert.IsTrue(clock.SetSpeedMultiplier(3f));
            Assert.AreEqual(6f, clock.MinutesPerRealSecond, "3x: 6 game minutes per real second (one day = 4 real minutes)");
            int passed = 0;
            for (int i = 0; i < 30; i++)
            {
                passed += clock.Advance(1f / 30f);
            }
            Assert.AreEqual(6, passed);
        }

        [Test]
        public void Pause_StopsTime_AndKeepsSpeed()
        {
            var bus = new EventBus();
            int minutes = 0;
            bus.Subscribe<GameMinutePassedEvent>(_ => minutes++);
            GameClock clock = NewClock(bus);
            clock.SetSpeedMultiplier(2f);
            clock.SetPaused(true);
            Assert.AreEqual(0f, clock.MinutesPerRealSecond);
            for (int i = 0; i < 300; i++)
            {
                clock.Advance(1f / 30f);
            }
            Assert.AreEqual(0, minutes, "no minutes (so no production) while paused");
            Assert.AreEqual(360, clock.TotalMinutes);
            Assert.AreEqual(0.0, clock.MinuteFraction, "not even part of a minute");

            Assert.IsTrue(clock.SetSpeedMultiplier(3f), "speed can be chosen while paused");
            Assert.IsTrue(clock.IsPaused, "choosing a speed does not resume");
            clock.SetPaused(false);
            Assert.AreEqual(6f, clock.MinutesPerRealSecond, "resumes at the chosen speed");
        }

        [Test]
        public void SpeedChanges_SendOneEventEach_WithState()
        {
            var bus = new EventBus();
            var changes = new List<GameTimeChangedEvent>();
            bus.Subscribe<GameTimeChangedEvent>(e => changes.Add(e));
            GameClock clock = NewClock(bus);

            clock.SetPaused(true);
            clock.SetPaused(true); // no change
            clock.SetSpeedMultiplier(2f);
            clock.SetSpeedMultiplier(2f); // no change
            clock.SetPaused(false);

            Assert.AreEqual(3, changes.Count);
            Assert.IsTrue(changes[0].IsPaused);
            Assert.AreEqual(0f, changes[0].MinutesPerRealSecond);
            Assert.IsTrue(changes[1].IsPaused);
            Assert.AreEqual(2f, changes[1].SpeedMultiplier);
            Assert.IsFalse(changes[2].IsPaused);
            Assert.AreEqual(4f, changes[2].MinutesPerRealSecond);
            Assert.AreEqual(changes[2].OldTotalMinutes, changes[2].NewTotalMinutes, "speed change is not a jump");
        }

        [Test]
        public void InvalidSpeeds_AreRejected()
        {
            GameClock clock = NewClock(null);
            Assert.IsFalse(clock.SetSpeedMultiplier(0f), "0 is pause, not a speed");
            Assert.IsFalse(clock.SetSpeedMultiplier(-1f));
            Assert.IsFalse(clock.SetSpeedMultiplier(float.NaN));
            Assert.IsFalse(clock.SetSpeedMultiplier(GameClock.MaxSpeedMultiplier + 1f));
            Assert.AreEqual(1f, clock.SpeedMultiplier);
        }

        [Test]
        public void SameGameTime_SameProduction_AtEverySpeed()
        {
            long target = GameClock.ToTotalMinutes(1, 18, 0); // 12 game hours
            TestProduction normal = RunUntil(target, 1f, 30);
            TestProduction x2 = RunUntil(target, 2f, 30);
            TestProduction x3 = RunUntil(target, 3f, 30);

            Assert.AreEqual(720, normal.Events);
            Assert.AreEqual(normal.Events, x2.Events);
            Assert.AreEqual(normal.Events, x3.Events);
            Assert.AreEqual(normal.Tonnes, x2.Tonnes, 0.0, "exactly equal, not just close");
            Assert.AreEqual(normal.Tonnes, x3.Tonnes, 0.0);
            Assert.AreEqual(TestProduction.TonnesPerHour * 12, normal.Tonnes, 1e-9);
        }

        [Test]
        public void SameGameTime_SameProduction_AtAnyFrameRate_AndWithPauses()
        {
            long target = GameClock.ToTotalMinutes(2, 6, 0); // one full game day
            TestProduction reference = RunUntil(target, 1f, 30);
            TestProduction fast60 = RunUntil(target, 3f, 60);
            TestProduction slow20 = RunUntil(target, 2f, 20);
            TestProduction paused = RunUntil(target, 3f, 30, pauseEveryFrames: 3);

            Assert.AreEqual(GameClock.MinutesPerDay, reference.Events);
            Assert.AreEqual(reference.Tonnes, fast60.Tonnes, 0.0);
            Assert.AreEqual(reference.Tonnes, slow20.Tonnes, 0.0);
            Assert.AreEqual(reference.Tonnes, paused.Tonnes, 0.0, "pausing and resuming does not change the result");
        }
    }
}
