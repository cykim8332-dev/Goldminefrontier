using GoldMineFrontier.Core;
using GoldMineFrontier.Economy;
using NUnit.Framework;

namespace GoldMineFrontier.Tests.EditMode
{
    /// <summary>
    /// STEP 050: ore batches — id, weight, gold content, source vein; splitting gives each part its share of the gold
    /// (rounded down, the rest keeps the remainder) and mixing adds them, so gold is never created or lost.
    /// (광석 배치: 나누기·섞기에서 금 함유량 정확히 보존)
    /// </summary>
    public class OreBatchTests
    {
        private long _next;

        private GameId NextId() => new GameId(EntityKind.OreBatch, ++_next);

        private static readonly GameId VeinA = new GameId(EntityKind.OreVein, 1);
        private static readonly GameId VeinB = new GameId(EntityKind.OreVein, 2);

        [SetUp]
        public void SetUp() => _next = 0;

        private OreBatch Make(long kg, long goldMg, GameId source)
        {
            Assert.IsTrue(OreBatch.TryCreate(NextId(), kg, goldMg, source, out OreBatch batch));
            return batch;
        }

        [Test]
        public void Batch_KeepsIdWeightGoldAndSource()
        {
            OreBatch b = Make(1_000, 4_000, VeinA);
            Assert.AreEqual(EntityKind.OreBatch, b.Id.Kind);
            Assert.AreEqual(1_000, b.Kilograms);
            Assert.AreEqual(4_000, b.GoldMilligrams, "1 t at 4 g/t holds 4 g");
            Assert.AreEqual(VeinA, b.SourceVeinId);
            Assert.AreEqual(4_000, b.Grade.MilligramsPerTonne);
            Assert.IsTrue(b.IsValid);
            Assert.IsFalse(default(OreBatch).IsValid);
        }

        [Test]
        public void ImpossibleBatches_AreRefused()
        {
            Assert.IsFalse(OreBatch.TryCreate(new GameId(EntityKind.Storage, 1), 10, 0, VeinA, out _), "wrong id kind");
            Assert.IsFalse(OreBatch.TryCreate(GameId.None, 10, 0, VeinA, out _));
            Assert.IsFalse(OreBatch.TryCreate(NextId(), 0, 0, VeinA, out _), "no ore");
            Assert.IsFalse(OreBatch.TryCreate(NextId(), -5, 0, VeinA, out _));
            Assert.IsFalse(OreBatch.TryCreate(NextId(), 10, -1, VeinA, out _), "negative gold");
            Assert.IsFalse(OreBatch.TryCreate(NextId(), 1, 1_000_001, VeinA, out _), "more gold than pure gold");
            Assert.IsTrue(OreBatch.TryCreate(NextId(), 1, 1_000_000, VeinA, out _), "pure gold is the limit");
            Assert.IsFalse(OreBatch.TryCreate(NextId(), 10, 0, new GameId(EntityKind.Worker, 3), out _), "source must be a vein");
            Assert.IsTrue(OreBatch.TryCreate(NextId(), 10, 0, GameId.None, out _), "mixed source is allowed");
            Assert.IsFalse(OreBatch.TryCreate(NextId(), ResourceUnits.MaxAmount + 1, 0, VeinA, out _));
        }

        [Test]
        public void Split_GivesEachPartItsShare_AndNothingIsLost()
        {
            OreBatch b = Make(1_000, 4_500, VeinB); // 4.5 g/t
            Assert.IsTrue(b.TrySplit(333, NextId(), out OreBatch taken, out OreBatch rest));
            Assert.AreEqual(333, taken.Kilograms);
            Assert.AreEqual(1_498, taken.GoldMilligrams, "4,500 × 333 / 1,000 = 1,498.5 → 1,498 (down)");
            Assert.AreEqual(667, rest.Kilograms);
            Assert.AreEqual(3_002, rest.GoldMilligrams, "the rest keeps the remainder");
            Assert.AreEqual(b.GoldMilligrams, taken.GoldMilligrams + rest.GoldMilligrams);
            Assert.AreEqual(b.Id, rest.Id, "the rest keeps the original id");
            Assert.AreNotEqual(b.Id, taken.Id);
            Assert.AreEqual(VeinB, taken.SourceVeinId);
            Assert.AreEqual(VeinB, rest.SourceVeinId);

            Assert.IsFalse(b.TrySplit(0, NextId(), out _, out _));
            Assert.IsFalse(b.TrySplit(1_000, NextId(), out _, out _), "taking everything is not a split");
            Assert.IsFalse(b.TrySplit(1_001, NextId(), out _, out _));
            Assert.IsFalse(b.TrySplit(10, b.Id, out _, out _), "the new part needs a new id");
        }

        [Test]
        public void Mixing_AddsWeightAndGold_AndGradeIsTheAverage()
        {
            OreBatch a = Make(3_000, 12_000, VeinA); // 4 g/t
            OreBatch b = Make(1_000, 9_000, VeinB);  // 9 g/t
            Assert.IsTrue(OreBatch.TryMix(a, b, NextId(), out OreBatch mixed));
            Assert.AreEqual(4_000, mixed.Kilograms);
            Assert.AreEqual(21_000, mixed.GoldMilligrams);
            Assert.AreEqual(5_250, mixed.Grade.MilligramsPerTonne, "(12 g + 9 g) / 4 t = 5.25 g/t");
            Assert.AreEqual(GameId.None, mixed.SourceVeinId, "two veins = mixed source");

            Assert.IsTrue(OreBatch.TryMix(a, Make(500, 2_000, VeinA), NextId(), out OreBatch sameVein));
            Assert.AreEqual(VeinA, sameVein.SourceVeinId, "same vein keeps its source");
            Assert.IsFalse(OreBatch.TryMix(a, a, NextId(), out _), "a batch cannot mix with itself");
            Assert.IsFalse(OreBatch.TryMix(a, default, NextId(), out _));
        }

        [Test]
        public void ThousandsOfRandomSplitsAndMixes_KeepTheGoldTotal()
        {
            var random = new System.Random(50);
            var batches = new System.Collections.Generic.List<OreBatch>
            {
                Make(800_000, 3_200_000, VeinA),
                Make(500_000, 4_500_000, VeinB),
            };
            const long totalKg = 1_300_000;
            const long totalGold = 7_700_000;
            for (int i = 0; i < 3000; i++)
            {
                if (batches.Count > 1 && random.Next(2) == 0)
                {
                    int x = random.Next(batches.Count);
                    int y = random.Next(batches.Count - 1);
                    if (y >= x) y++;
                    Assert.IsTrue(OreBatch.TryMix(batches[x], batches[y], NextId(), out OreBatch mixed));
                    batches.RemoveAt(System.Math.Max(x, y));
                    batches.RemoveAt(System.Math.Min(x, y));
                    batches.Add(mixed);
                }
                else
                {
                    int x = random.Next(batches.Count);
                    OreBatch b = batches[x];
                    if (b.Kilograms < 2) continue;
                    long take = 1 + (long)(random.NextDouble() * (b.Kilograms - 1));
                    if (take >= b.Kilograms) take = b.Kilograms - 1;
                    Assert.IsTrue(b.TrySplit(take, NextId(), out OreBatch taken, out OreBatch rest));
                    batches[x] = rest;
                    batches.Add(taken);
                }
                long kg = 0, gold = 0;
                foreach (OreBatch b in batches)
                {
                    Assert.IsTrue(OreBatch.IsValidContent(b.Kilograms, b.GoldMilligrams));
                    kg += b.Kilograms;
                    gold += b.GoldMilligrams;
                }
                Assert.AreEqual(totalKg, kg, "ore total after step " + i);
                Assert.AreEqual(totalGold, gold, "gold total after step " + i);
            }
        }
    }
}
