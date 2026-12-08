using System;
using GoldMineFrontier.Core;
using NUnit.Framework;

namespace GoldMineFrontier.Tests.EditMode
{
    /// <summary>
    /// STEP 055: repeatable random numbers — the same seed gives the same numbers (fixed reference values, so every device
    /// agrees), the state can be saved and continued, ranges include both ends with every value equally likely,
    /// and weighted picks follow their weights.
    /// (반복 가능한 난수: 같은 시드 = 같은 숫자, 상태 저장·이어 쓰기, 범위 양끝 포함·고른 분포, 가중치 선택)
    /// </summary>
    public class GameRandomTests
    {
        [Test]
        public void SameSeed_GivesTheSameNumbers_OnEveryDevice()
        {
            var random = new GameRandom(1);
            // SplitMix64 reference values for seed 1: fixed forever, so saves and tests agree on every device.
            Assert.AreEqual(10451216379200822465UL, random.NextULong());
            Assert.AreEqual(13757245211066428519UL, random.NextULong());
            Assert.AreEqual(17911839290282890590UL, random.NextULong());

            var a = new GameRandom(2055);
            var b = new GameRandom(2055);
            for (int i = 0; i < 1_000; i++)
            {
                Assert.AreEqual(a.Range(0, 99), b.Range(0, 99));
            }
            Assert.AreNotEqual(new GameRandom(1).NextULong(), new GameRandom(2).NextULong(), "different seeds differ");
        }

        [Test]
        public void SavedState_ContinuesExactly()
        {
            var random = new GameRandom(77);
            for (int i = 0; i < 10; i++) random.NextULong();
            var copy = new GameRandom(random.State);
            for (int i = 0; i < 100; i++)
            {
                Assert.AreEqual(random.NextULong(), copy.NextULong());
            }
        }

        [Test]
        public void Range_IncludesBothEnds_AndIsEven()
        {
            var random = new GameRandom(3);
            var counts = new int[10];
            for (int i = 0; i < 100_000; i++)
            {
                int value = random.Range(5, 14);
                Assert.That(value, Is.InRange(5, 14));
                counts[value - 5]++;
            }
            foreach (int count in counts)
            {
                Assert.That(count, Is.InRange(9_400, 10_600), "every value about 10%");
            }
            Assert.AreEqual(7, random.Range(7, 7), "a one-value range");
            int extreme = random.Range(int.MinValue, int.MaxValue);
            Assert.Throws<ArgumentException>(() => random.Range(3, 2));
        }

        [Test]
        public void PickWeighted_FollowsTheWeights()
        {
            var random = new GameRandom(4);
            int[] weights = { 35, 20, 0, 45 };
            var counts = new int[4];
            for (int i = 0; i < 100_000; i++)
            {
                counts[random.PickWeighted(weights)]++;
            }
            Assert.That(counts[0], Is.InRange(34_000, 36_000));
            Assert.That(counts[1], Is.InRange(19_000, 21_000));
            Assert.AreEqual(0, counts[2], "weight 0: never");
            Assert.That(counts[3], Is.InRange(44_000, 46_000));
            Assert.Throws<ArgumentException>(() => random.PickWeighted(new[] { 0, 0 }));
            Assert.Throws<ArgumentException>(() => random.PickWeighted(new[] { 5, -1 }));
            Assert.Throws<ArgumentException>(() => random.PickWeighted(new int[0]));
        }
    }
}
