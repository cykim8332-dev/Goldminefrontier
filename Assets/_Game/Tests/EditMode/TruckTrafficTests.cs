using GoldMineFrontier.Core;
using GoldMineFrontier.UI;
using GoldMineFrontier.Vehicles;
using GoldMineFrontier.Workers;
using NUnit.Framework;

namespace GoldMineFrontier.Tests.EditMode
{
    /// <summary>
    /// STEP 081: the gap rule (a machine within about 4 m ahead and 35° to each side, head-on the smaller id goes), the long jam watch
    /// (20 s without moving → first recovery step, 20 s more → give up; moving, not counting or pause behave), the trucks' traffic
    /// state and the window texts.
    /// (차간 거리 규칙·마주 봄 우선순위·장시간 정체 감지·교통 상태·글자)
    /// </summary>
    public class TruckTrafficTests
    {
        private static readonly GameId TruckA = new GameId(EntityKind.Equipment, 1);
        private static readonly GameId TruckB = new GameId(EntityKind.Equipment, 2);

        [Test]
        public void IsAhead_OnlyCloseMachinesInFront_Count()
        {
            // Heading +z from the origin.
            Assert.IsTrue(TrafficRules.IsAhead(0f, 0f, 0f, 1f, 0f, 3f), "3 m straight ahead");
            Assert.IsTrue(TrafficRules.IsAhead(0f, 0f, 0f, 1f, 0f, 4f), "exactly the safe distance");
            Assert.IsFalse(TrafficRules.IsAhead(0f, 0f, 0f, 1f, 0f, 4.5f), "farther than 4 m");
            Assert.IsTrue(TrafficRules.IsAhead(0f, 0f, 0f, 1f, 1.5f, 3f), "a little to the side (about 27°)");
            Assert.IsFalse(TrafficRules.IsAhead(0f, 0f, 0f, 1f, 3f, 1.5f), "well to the side (about 63°)");
            Assert.IsFalse(TrafficRules.IsAhead(0f, 0f, 0f, 1f, 0f, -2f), "behind");
            Assert.IsTrue(TrafficRules.IsAhead(0f, 0f, 0f, 1f, 0f, 0f), "on the same spot");
            Assert.IsFalse(TrafficRules.IsAhead(0f, 0f, 0f, 0f, 0f, 2f), "no heading, nothing ahead");
            Assert.IsTrue(TrafficRules.IsAhead(5f, 5f, 2f, 0f, 8f, 5.2f), "any heading length, any place");
        }

        [Test]
        public void MustWait_HeadOn_OnlyTheLargerIdWaits()
        {
            Assert.IsTrue(TrafficRules.MustWait(1, 2, false), "behind another machine: wait");
            Assert.IsTrue(TrafficRules.MustWait(2, 1, false));
            Assert.IsFalse(TrafficRules.MustWait(1, 2, true), "head-on: the truck bought first goes");
            Assert.IsTrue(TrafficRules.MustWait(2, 1, true), "head-on: the later truck waits");
        }

        [Test]
        public void JamWatch_20Seconds_Retry_20More_GiveUp()
        {
            var jams = new JamWatch();
            Assert.AreEqual(JamStep.None, jams.Tick(TruckA, 0f, 0f, 0.1f, true), "the first frame only starts the count");
            for (int i = 0; i < 199; i++)
            {
                Assert.AreEqual(JamStep.None, jams.Tick(TruckA, 0.01f * (i % 3), 0f, 0.1f, true), "small wobbles do not count as moving");
            }
            Assert.AreEqual(19.9f, jams.SecondsStill(TruckA), 0.01f);
            Assert.AreEqual(JamStep.Retry, jams.Tick(TruckA, 0f, 0f, 0.1f, true), "20 s: first recovery step");
            Assert.AreEqual(1, jams.LevelOf(TruckA));
            Assert.AreEqual(0f, jams.SecondsStill(TruckA), "counts again from 0");
            Assert.AreEqual(JamStep.None, jams.Tick(TruckA, 0f, 0f, 19.9f, true));
            Assert.AreEqual(JamStep.GiveUp, jams.Tick(TruckA, 0f, 0f, 0.1f, true), "20 s more: give up");
            Assert.AreEqual(0, jams.LevelOf(TruckA), "then starts from scratch");
            Assert.AreEqual(JamStep.None, jams.Tick(TruckA, 0f, 0f, 30f, true), "the next count starts again (first frame)");
        }

        [Test]
        public void JamWatch_MovingNotCountingAndPause_ResetOrWait()
        {
            var jams = new JamWatch();
            jams.Tick(TruckA, 0f, 0f, 0f, true);
            jams.Tick(TruckA, 0f, 0f, 15f, true);
            Assert.AreEqual(JamStep.None, jams.Tick(TruckA, 0.6f, 0f, 1f, true), "moved 0.6 m: driving on");
            Assert.AreEqual(0f, jams.SecondsStill(TruckA), "the count starts again");
            jams.Tick(TruckA, 0.6f, 0f, 19f, true);
            Assert.AreEqual(JamStep.None, jams.Tick(TruckA, 0.6f, 0f, 0f, true), "paused: no time passes");
            Assert.AreEqual(19f, jams.SecondsStill(TruckA), 0.001f);
            Assert.AreEqual(JamStep.None, jams.Tick(TruckA, 0.6f, 0f, 5f, false), "working at a spot / in line: not counted");
            Assert.AreEqual(0f, jams.SecondsStill(TruckA), "and forgotten");

            jams.Tick(TruckA, 0f, 0f, 0f, true);
            jams.Tick(TruckA, 0f, 0f, 20f, true); // Retry
            Assert.AreEqual(1, jams.LevelOf(TruckA));
            jams.Tick(TruckA, 2f, 0f, 1f, true);
            Assert.AreEqual(0, jams.LevelOf(TruckA), "driving on after the first step clears it");

            jams.Tick(TruckB, 0f, 0f, 0f, true);
            jams.Tick(TruckB, 0f, 0f, 10f, true);
            Assert.AreEqual(0f, jams.SecondsStill(TruckA), 0.001f, "trucks are counted apart");
            Assert.AreEqual(10f, jams.SecondsStill(TruckB), 0.001f);
            jams.Forget(TruckB);
            Assert.AreEqual(0f, jams.SecondsStill(TruckB));
            jams.Tick(TruckA, 2f, 0f, 3f, true);
            jams.Clear();
            Assert.AreEqual(0f, jams.SecondsStill(TruckA));
        }

        [Test]
        public void TruckTraffic_HeldSqueezeRecovering_AndReset()
        {
            var traffic = new TruckTraffic();
            Assert.IsTrue(traffic.SetHeld(TruckA, true), "changed");
            Assert.IsFalse(traffic.SetHeld(TruckA, true), "no change");
            Assert.IsTrue(traffic.IsHeld(TruckA));
            Assert.IsFalse(traffic.IsHeld(TruckB));
            Assert.IsTrue(traffic.SetHeld(TruckA, false));
            Assert.IsFalse(traffic.IsHeld(TruckA));

            traffic.StartSqueeze(TruckA);
            Assert.IsTrue(traffic.IsSqueezing(TruckA));
            traffic.Tick(TruckA, 4.9f);
            Assert.IsTrue(traffic.IsSqueezing(TruckA), "5 s of squeezing past");
            traffic.Tick(TruckA, 0.2f);
            Assert.IsFalse(traffic.IsSqueezing(TruckA));
            traffic.Tick(TruckB, 1f); // nothing to count down

            traffic.SetRecovering(TruckB, true);
            Assert.IsTrue(traffic.IsRecovering(TruckB));
            traffic.SetRecovering(TruckB, false);
            Assert.IsFalse(traffic.IsRecovering(TruckB));

            traffic.SetHeld(TruckA, true);
            traffic.StartSqueeze(TruckA);
            traffic.SetRecovering(TruckA, true);
            traffic.Jams.Tick(TruckA, 0f, 0f, 0f, true);
            traffic.Jams.Tick(TruckA, 0f, 0f, 5f, true);
            traffic.Forget(TruckA);
            Assert.IsFalse(traffic.IsHeld(TruckA) || traffic.IsSqueezing(TruckA) || traffic.IsRecovering(TruckA));
            Assert.AreEqual(0f, traffic.Jams.SecondsStill(TruckA));

            traffic.SetHeld(TruckB, true);
            traffic.SetRecovering(TruckB, true);
            traffic.Reset();
            Assert.IsFalse(traffic.IsHeld(TruckB) || traffic.IsRecovering(TruckB), "free roads");
        }

        [Test]
        public void Texts()
        {
            Assert.AreEqual("Waiting: vehicle ahead", EquipmentInfoFormat.VehicleAhead);
            Assert.AreEqual("Stuck, recovering", EquipmentInfoFormat.StuckRecovering);
            Assert.AreEqual(20f, JamWatch.JamSeconds, "developer decision: 20 s at 1x");
            Assert.AreEqual(4f, TrafficRules.SafeDistance, "developer decision: about 4 m");
        }
    }
}
