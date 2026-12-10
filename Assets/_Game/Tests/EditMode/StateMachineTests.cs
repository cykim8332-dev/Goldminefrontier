using System.Collections.Generic;
using GoldMineFrontier.AI;
using NUnit.Framework;

namespace GoldMineFrontier.Tests.EditMode
{
    /// <summary>
    /// STEP 063: the general state machine — always one state; only listed changes happen, each announced once; a refused change
    /// changes nothing; a state never changes to itself; Force goes around the list; a change asked for while a change is being
    /// announced is refused, so the machine is never left half-changed.
    /// (범용 상태 머신: 상태 하나, 허용된 전환만·알림 한 번, 거절하면 그대로, 강제 전환, 알리는 도중의 전환 거절)
    /// </summary>
    public class StateMachineTests
    {
        private enum Light { Red, Green, Yellow, Off }

        private static StateMachine<Light> NewLight() =>
            new StateMachine<Light>(Light.Red).Allow(Light.Red, Light.Green).Allow(Light.Green, Light.Yellow).Allow(Light.Yellow, Light.Red);

        [Test]
        public void StartsInTheGivenState_AndFollowsOnlyAllowedChanges()
        {
            StateMachine<Light> m = NewLight();
            var seen = new List<string>();
            m.Changed += (from, to, forced) => seen.Add(from + ">" + to + (forced ? "!" : ""));
            Assert.AreEqual(Light.Red, m.Current);

            Assert.IsFalse(m.CanChange(Light.Yellow));
            Assert.IsFalse(m.TryChange(Light.Yellow), "Red -> Yellow is not in the list");
            Assert.AreEqual(Light.Red, m.Current, "a refused change changes nothing");
            Assert.IsFalse(m.TryChange(Light.Red), "a state never changes to itself");
            Assert.AreEqual(0, seen.Count, "nothing announced");

            Assert.IsTrue(m.TryChange(Light.Green));
            Assert.AreEqual(Light.Green, m.Current);
            Assert.AreEqual(Light.Red, m.Previous);
            Assert.IsTrue(m.TryChange(Light.Yellow));
            Assert.IsTrue(m.TryChange(Light.Red));
            CollectionAssert.AreEqual(new[] { "Red>Green", "Green>Yellow", "Yellow>Red" }, seen, "each change announced once, in order");
        }

        [Test]
        public void AllowingAStateToItself_IsAMistake()
        {
            Assert.Throws<System.ArgumentException>(() => new StateMachine<Light>(Light.Red).Allow(Light.Red, Light.Red));
            StateMachine<Light> m = new StateMachine<Light>(Light.Red).Allow(Light.Red, Light.Green, Light.Off);
            Assert.IsTrue(m.IsAllowed(Light.Red, Light.Green));
            Assert.IsTrue(m.IsAllowed(Light.Red, Light.Off));
            Assert.IsFalse(m.IsAllowed(Light.Green, Light.Red), "changes are one-way unless listed both ways");
        }

        [Test]
        public void Force_GoesAroundTheList_ButNotToTheSameState()
        {
            StateMachine<Light> m = NewLight();
            bool wasForced = false;
            m.Changed += (from, to, forced) => wasForced = forced;
            Assert.IsTrue(m.Force(Light.Off), "Off is in no list, but an emergency stop may go there");
            Assert.AreEqual(Light.Off, m.Current);
            Assert.IsTrue(wasForced);
            Assert.IsFalse(m.Force(Light.Off), "already there");
            Assert.IsFalse(m.TryChange(Light.Red), "Off has no way out but Force");
        }

        [Test]
        public void ChangesAskedForWhileAnnouncing_AreRefused()
        {
            StateMachine<Light> m = NewLight();
            bool nestedTry = true;
            bool nestedForce = true;
            Light seenInside = Light.Off;
            m.Changed += (from, to, forced) =>
            {
                seenInside = m.Current;
                Assert.IsTrue(m.IsChanging);
                nestedTry = m.TryChange(Light.Yellow);
                nestedForce = m.Force(Light.Off);
            };
            Assert.IsTrue(m.TryChange(Light.Green));
            Assert.AreEqual(Light.Green, seenInside, "listeners see the new state");
            Assert.IsFalse(nestedTry, "no change inside a change");
            Assert.IsFalse(nestedForce, "not even a forced one");
            Assert.AreEqual(Light.Green, m.Current, "never left half-changed");
            Assert.IsFalse(m.IsChanging);
            Assert.IsTrue(m.TryChange(Light.Yellow), "afterwards it changes normally");
        }
    }
}
