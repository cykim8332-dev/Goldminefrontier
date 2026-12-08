using System.Collections.Generic;
using GoldMineFrontier.Core;
using NUnit.Framework;

namespace GoldMineFrontier.Tests.EditMode
{
    /// <summary>
    /// STEP 037 follow-up: saving the game clock (section "core.time") — time, minute fraction, speed, pause.
    /// (게임 시계 저장: 시각·분 조각·배속·일시 정지, 손상 데이터 거부, 새 게임으로 되돌리기)
    /// </summary>
    public class GameClockSaveTests
    {
        [Test]
        public void RoundTrip_RestoresTimeSpeedAndPause()
        {
            var original = new GameClock(null, GameClock.ToTotalMinutes(3, 14, 25), 2f);
            original.Advance(0.2f); // 0.4 of a minute
            original.SetSpeedMultiplier(3f);
            original.SetPaused(true);
            Assert.AreEqual("core.time", original.SaveKey);
            string json = original.CaptureJson();

            var bus = new EventBus();
            var changes = new List<GameTimeChangedEvent>();
            int minutes = 0;
            bus.Subscribe<GameTimeChangedEvent>(e => changes.Add(e));
            bus.Subscribe<GameMinutePassedEvent>(_ => minutes++);
            var loaded = new GameClock(bus, GameClock.ToTotalMinutes(1, 6, 0), 2f);
            Assert.IsTrue(loaded.TryValidateJson(json, 1, out string error), error);
            loaded.RestoreJson(json, 1);

            Assert.AreEqual("Day 3 14:25", loaded.ToString());
            Assert.AreEqual(0.4, loaded.MinuteFraction, 1e-6);
            Assert.AreEqual(3f, loaded.SpeedMultiplier);
            Assert.IsTrue(loaded.IsPaused);
            Assert.AreEqual(0, minutes, "loading skips time without producing");
            Assert.AreEqual(1, changes.Count, "one change event so time displays and Unity time scale refresh");
            Assert.IsTrue(changes[0].IsPaused);

            loaded.SetPaused(false);
            Assert.AreEqual(1, loaded.Advance(0.1f), "continues from the saved minute fraction (0.4 + 0.6)");
        }

        [Test]
        public void ResetToNewGame_ReturnsToStart()
        {
            var clock = new GameClock(null, GameClock.ToTotalMinutes(1, 6, 0), 2f);
            clock.SetTime(GameClock.ToTotalMinutes(9, 1, 0));
            clock.SetSpeedMultiplier(2f);
            clock.SetPaused(true);
            clock.ResetToNewGame();
            Assert.AreEqual("Day 1 06:00", clock.ToString());
            Assert.AreEqual(1f, clock.SpeedMultiplier);
            Assert.IsFalse(clock.IsPaused);
            Assert.AreEqual(0.0, clock.MinuteFraction);
        }

        [Test]
        public void BrokenData_IsRefused_WithoutChanges()
        {
            var clock = new GameClock(null, 360, 2f);
            Assert.IsFalse(clock.TryValidateJson("{\"totalMinutes\":-1,\"speedMultiplier\":1}", 1, out _), "negative time");
            Assert.IsFalse(clock.TryValidateJson("{\"totalMinutes\":5,\"minuteFraction\":1.0,\"speedMultiplier\":1}", 1, out _), "fraction must be below 1");
            Assert.IsFalse(clock.TryValidateJson("{\"totalMinutes\":5,\"minuteFraction\":-0.1,\"speedMultiplier\":1}", 1, out _));
            Assert.IsFalse(clock.TryValidateJson("{\"totalMinutes\":5,\"speedMultiplier\":0}", 1, out _), "0 is not a speed");
            Assert.IsFalse(clock.TryValidateJson("{\"totalMinutes\":5,\"speedMultiplier\":11}", 1, out _));
            Assert.IsFalse(clock.TryValidateJson("", 1, out _));
            Assert.IsFalse(clock.TryValidateJson("not json", 1, out _));
            Assert.IsFalse(clock.TryValidateJson("{\"totalMinutes\":5,\"speedMultiplier\":1}", 2, out _), "newer layout version");
            Assert.IsTrue(clock.TryValidateJson("{\"totalMinutes\":5,\"speedMultiplier\":1}", 1, out string error), error);
            Assert.AreEqual(360, clock.TotalMinutes, "validation never changes the clock");
        }
    }
}
