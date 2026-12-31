using System;
using System.Collections.Generic;
using System.Globalization;

namespace GoldMineFrontier.Editor
{
    /// <summary>
    /// STEP 127 performance measurement: average, 95th percentile (the slow frames a player notices) and maximum of a list of values
    /// recorded frame by frame, and the share of frames over a limit (33.3 ms for 30 FPS). Empty lists give zeros. Pure maths, tested in
    /// EditMode. (성능 측정 숫자 정리: 평균·95%·최대·한도 넘는 비율)
    /// </summary>
    public static class PerformanceStats
    {
        public const double FrameBudgetMs = 1000.0 / 30.0;

        /// <summary>A frame this long missed its 30 FPS turn (frames are paced at 33.3 ms, so a few tenths over is normal).</summary>
        public const double DroppedFrameMs = 40;

        public static double Average(IList<double> values)
        {
            if (values == null || values.Count == 0)
            {
                return 0;
            }
            double sum = 0;
            for (int i = 0; i < values.Count; i++)
            {
                sum += values[i];
            }
            return sum / values.Count;
        }

        /// <summary>The value 95% of the frames stay at or under (nearest rank).</summary>
        public static double Percentile95(IList<double> values) => Percentile(values, 95);

        public static double Percentile(IList<double> values, int percent)
        {
            if (values == null || values.Count == 0)
            {
                return 0;
            }
            var sorted = new List<double>(values);
            sorted.Sort();
            int rank = (int)Math.Ceiling(percent / 100.0 * sorted.Count);
            return sorted[Math.Max(0, Math.Min(sorted.Count - 1, rank - 1))];
        }

        public static double Max(IList<double> values)
        {
            if (values == null || values.Count == 0)
            {
                return 0;
            }
            double max = values[0];
            for (int i = 1; i < values.Count; i++)
            {
                max = Math.Max(max, values[i]);
            }
            return max;
        }

        /// <summary>Share (0..1) of the values above the limit.</summary>
        public static double ShareOver(IList<double> values, double limit)
        {
            if (values == null || values.Count == 0)
            {
                return 0;
            }
            int over = 0;
            for (int i = 0; i < values.Count; i++)
            {
                if (values[i] > limit)
                {
                    over++;
                }
            }
            return (double)over / values.Count;
        }

        /// <summary>
        /// STEP 129 leak check: how much a value grows per minute over a run, as the slope of the straight line that fits the samples best
        /// (least squares). Zero with fewer than two samples, different list lengths, or all samples at the same time.
        /// </summary>
        public static double SlopePerMinute(IList<double> minutes, IList<double> values)
        {
            if (minutes == null || values == null || minutes.Count != values.Count || minutes.Count < 2)
            {
                return 0;
            }
            double mx = Average(minutes);
            double my = Average(values);
            double sxy = 0;
            double sxx = 0;
            for (int i = 0; i < minutes.Count; i++)
            {
                sxy += (minutes[i] - mx) * (values[i] - my);
                sxx += (minutes[i] - mx) * (minutes[i] - mx);
            }
            return sxx == 0 ? 0 : sxy / sxx;
        }

        /// <summary>One table row: "name | avg | p95 | max" with the given number format, or "name | - | - | -" when nothing was recorded.</summary>
        public static string Row(string name, IList<double> values, string format)
        {
            if (values == null || values.Count == 0)
            {
                return name + " | - | - | -";
            }
            CultureInfo c = CultureInfo.InvariantCulture;
            return name + " | " + Average(values).ToString(format, c) + " | " + Percentile95(values).ToString(format, c) + " | "
                + Max(values).ToString(format, c);
        }
    }
}
