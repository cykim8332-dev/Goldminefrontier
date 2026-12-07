using System.Collections.Generic;
using GoldMineFrontier.Core;
using NUnit.Framework;

namespace GoldMineFrontier.Tests.EditMode
{
    /// <summary>
    /// STEP 037: game clock — real time to game minutes, date, day change, frame-rate independence, events.
    /// (게임 시계: 현실→게임 분, 날짜, 하루 경과, 프레임률과 무관, 알림)
    /// </summary>
    public class GameClockTests
    {
        private EventBus _bus;
        private List<long> _minutes;
        private List<int> _days;
        private List<GameTimeChangedEvent> _changes;

        [SetUp]
        public void SetUp()
        {
            _bus = new EventBus();
            _minutes = new List<long>();
            _days = new List<int>();
            _changes = new List<GameTimeChangedEvent>();
            _bus.Subscribe<GameMinutePassedEvent>(e => _minutes.Add(e.TotalMinutes));
            _bus.Subscribe<GameDayStartedEvent>(e => _days.Add(e.Day));
            _bus.Subscribe<GameTimeChangedEvent>(e => _changes.Add(e));
        }

        private GameClock NewClock(int day = 1, int hour = 6, int minute = 0, float rate = 2f)
        {
            return new GameClock(_bus, GameClock.ToTotalMinutes(day, hour, minute), rate);
        }

        private static void Run(GameClock clock, float seconds, int fps)
        {
            int frames = (int)System.Math.Round(seconds * fps);
            for (int i = 0; i < frames; i++)
            {
                clock.Advance(1f / fps);
            }
        }

        [Test]
        public void StartsAtGivenDayAndHour()
        {
            GameClock clock = NewClock();
            Assert.AreEqual(1, clock.Day);
            Assert.AreEqual(6, clock.Hour);
            Assert.AreEqual(0, clock.Minute);
            Assert.AreEqual(360, clock.TotalMinutes);
            Assert.AreEqual("Day 1 06:00", clock.ToString());
            Assert.AreEqual("Day 3 07:05", GameClock.Format(GameClock.ToTotalMinutes(3, 7, 5)));
        }

        [Test]
        public void OneRealSecond_IsTwoGameMinutes_WithOneEventEach()
        {
            GameClock clock = NewClock();
            Assert.AreEqual(2, clock.Advance(0.25f) + clock.Advance(0.25f) + clock.Advance(0.25f) + clock.Advance(0.25f));
            Assert.AreEqual(362, clock.TotalMinutes);
            CollectionAssert.AreEqual(new long[] { 361, 362 }, _minutes, "one event per minute, in order");
        }

        [Test]
        public void SameRealTime_GivesSameGameTime_AtAnyFrameRate()
        {
            GameClock at30 = NewClock(), at60 = NewClock(), at24 = NewClock();
            Run(at30, 30f, 30);
            Run(at60, 30f, 60);
            Run(at24, 30f, 24);
            Assert.AreEqual(360 + 60, at30.TotalMinutes, "30 real seconds = 60 game minutes");
            Assert.AreEqual(at30.TotalMinutes, at60.TotalMinutes);
            Assert.AreEqual(at30.TotalMinutes, at24.TotalMinutes);
        }

        [Test]
        public void OneGameDay_TakesTwelveRealMinutes()
        {
            GameClock clock = NewClock(hour: 0);
            Run(clock, 12f * 60f, 30);
            Assert.AreEqual(2, clock.Day);
            Assert.AreEqual(0, clock.Hour);
            Assert.AreEqual(0, clock.Minute);
            Assert.AreEqual(GameClock.MinutesPerDay, _minutes.Count, "1440 minute events per day");
            CollectionAssert.AreEqual(new[] { 2 }, _days);
        }

        [Test]
        public void Midnight_StartsNextDay_Once()
        {
            GameClock clock = NewClock(day: 1, hour: 23, minute: 59);
            clock.Advance(0.25f); // 0.5 min
            Assert.AreEqual(0, _days.Count);
            clock.Advance(0.25f); // reaches 00:00
            Assert.AreEqual(2, clock.Day);
            Assert.AreEqual("Day 2 00:00", clock.ToString());
            CollectionAssert.AreEqual(new[] { 2 }, _days);
            Run(clock, 5f, 30);
            Assert.AreEqual(1, _days.Count, "no repeated day events");
        }

        [Test]
        public void LongFrame_IsCapped_NoBurstOfTime()
        {
            GameClock clock = NewClock();
            Assert.AreEqual(0, clock.Advance(600f), "10 real minutes in one frame (app in background) adds only 0.25 s");
            Assert.AreEqual(360, clock.TotalMinutes);
            Assert.AreEqual(0.5, clock.MinuteFraction, 1e-6);
        }

        [Test]
        public void InvalidRealTime_IsIgnored()
        {
            GameClock clock = NewClock();
            Assert.AreEqual(0, clock.Advance(-1f));
            Assert.AreEqual(0, clock.Advance(float.NaN));
            Assert.AreEqual(0, clock.Advance(float.PositiveInfinity));
            Assert.AreEqual(0, clock.Advance(0f));
            Assert.AreEqual(360, clock.TotalMinutes);
            Assert.AreEqual(0.0, clock.MinuteFraction);
        }

        [Test]
        public void SetTime_Jumps_WithoutMinuteEvents()
        {
            GameClock clock = NewClock();
            Assert.IsTrue(clock.SetTime(GameClock.ToTotalMinutes(5, 12, 30)));
            Assert.AreEqual("Day 5 12:30", clock.ToString());
            Assert.AreEqual(0, _minutes.Count, "skipped time does not produce");
            Assert.AreEqual(0, _days.Count);
            Assert.AreEqual(1, _changes.Count);
            Assert.AreEqual(360, _changes[0].OldTotalMinutes);
            Assert.AreEqual(clock.TotalMinutes, _changes[0].NewTotalMinutes);

            Assert.IsFalse(clock.SetTime(-1));
            Assert.AreEqual("Day 5 12:30", clock.ToString());
        }

        [Test]
        public void Speed_CanStopAndChange_InvalidRejected()
        {
            GameClock clock = NewClock();
            Assert.IsTrue(clock.SetMinutesPerRealSecond(0f));
            Assert.AreEqual(0, clock.Advance(0.25f), "stopped clock does not move");
            Assert.IsTrue(clock.SetMinutesPerRealSecond(4f));
            clock.Advance(0.25f);
            Assert.AreEqual(361, clock.TotalMinutes);
            Assert.AreEqual(2, _changes.Count);
            Assert.AreEqual(4f, _changes[1].MinutesPerRealSecond);

            Assert.IsFalse(clock.SetMinutesPerRealSecond(-1f));
            Assert.IsFalse(clock.SetMinutesPerRealSecond(float.NaN));
            Assert.IsFalse(clock.SetMinutesPerRealSecond(GameClock.MaxMinutesPerRealSecond + 1f));
            Assert.AreEqual(4f, clock.MinutesPerRealSecond);
            Assert.IsTrue(clock.SetMinutesPerRealSecond(4f));
            Assert.AreEqual(2, _changes.Count, "same speed is not a change");
        }

        [Test]
        public void Constructor_RejectsInvalidValues_AndWorksWithoutBus()
        {
            Assert.Throws<System.ArgumentOutOfRangeException>(() => new GameClock(null, -1, 2f));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => new GameClock(null, 0, -2f));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => GameClock.ToTotalMinutes(0, 6, 0));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => GameClock.ToTotalMinutes(1, 24, 0));

            var quiet = new GameClock(null, 0, 2f);
            Assert.AreEqual(1, quiet.Advance(0.25f) + quiet.Advance(0.25f));
        }

        [Test]
        public void MinuteEvent_HoursFactor_AddsUpToOneHour()
        {
            double hours = 0;
            for (int i = 0; i < GameClock.MinutesPerHour; i++)
            {
                hours += GameClock.HoursPerMinuteEvent;
            }
            Assert.AreEqual(1.0, hours, 1e-9, "per-hour rate × factor per event sums to the hourly amount");
        }
    }
}
