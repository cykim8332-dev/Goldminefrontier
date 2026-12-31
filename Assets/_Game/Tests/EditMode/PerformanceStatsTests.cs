using GoldMineFrontier.Editor;
using NUnit.Framework;

namespace GoldMineFrontier.Tests.EditMode
{
    /// <summary>
    /// STEP 127 performance measurement: the numbers of the summary table (average, 95%, max, share over the 30 FPS budget).
    /// (성능 측정 숫자 정리 테스트)
    /// </summary>
    public class PerformanceStatsTests
    {
        private static readonly double[] Frames = { 30, 31, 32, 33, 34, 35, 36, 37, 38, 100 };

        [Test]
        public void AverageP95AndMax_OfFrameTimes()
        {
            Assert.AreEqual(40.6, PerformanceStats.Average(Frames), 1e-9);
            Assert.AreEqual(100, PerformanceStats.Percentile95(Frames), "nearest rank: the 10th of 10 values");
            Assert.AreEqual(38, PerformanceStats.Percentile(Frames, 90));
            Assert.AreEqual(100, PerformanceStats.Max(Frames));
            Assert.AreEqual(0.6, PerformanceStats.ShareOver(Frames, PerformanceStats.FrameBudgetMs), 1e-9, "34 and above miss 33.3 ms");
            Assert.AreEqual(0.1, PerformanceStats.ShareOver(Frames, PerformanceStats.DroppedFrameMs), 1e-9, "only the 100 ms frame was dropped");
        }

        [Test]
        public void EmptyOrMissing_GiveZerosAndDashes()
        {
            Assert.AreEqual(0, PerformanceStats.Average(new double[0]));
            Assert.AreEqual(0, PerformanceStats.Percentile95(null));
            Assert.AreEqual(0, PerformanceStats.Max(new double[0]));
            Assert.AreEqual(0, PerformanceStats.ShareOver(null, 33));
            Assert.AreEqual("GPU | - | - | -", PerformanceStats.Row("GPU", new double[0], "0.0"));
        }

        [Test]
        public void Row_WritesAverageP95Max_WithDotDecimals()
        {
            Assert.AreEqual("Frame | 40.6 | 100.0 | 100.0", PerformanceStats.Row("Frame", Frames, "0.0"));
        }

        [Test]
        public void SlopePerMinute_FindsSteadyGrowth_AndIgnoresUpsAndDowns()
        {
            double[] minutes = { 0, 1, 2, 3, 4 };
            Assert.AreEqual(2, PerformanceStats.SlopePerMinute(minutes, new double[] { 300, 302, 304, 306, 308 }), 1e-9, "a leak: 2 MB more every minute");
            Assert.AreEqual(0, PerformanceStats.SlopePerMinute(minutes, new double[] { 300, 310, 300, 310, 300 }), 1e-9, "garbage made and collected: no trend");
            Assert.AreEqual(-1, PerformanceStats.SlopePerMinute(minutes, new double[] { 304, 303, 302, 301, 300 }), 1e-9);
        }

        [Test]
        public void SlopePerMinute_TooFewOrMismatchedSamples_GiveZero()
        {
            Assert.AreEqual(0, PerformanceStats.SlopePerMinute(new double[] { 1 }, new double[] { 5 }));
            Assert.AreEqual(0, PerformanceStats.SlopePerMinute(new double[] { 1, 2 }, new double[] { 5 }));
            Assert.AreEqual(0, PerformanceStats.SlopePerMinute(new double[] { 3, 3 }, new double[] { 5, 9 }), "same time: no slope");
            Assert.AreEqual(0, PerformanceStats.SlopePerMinute(null, null));
        }
    }
}
