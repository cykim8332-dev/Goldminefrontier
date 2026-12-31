using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.Profiling;
using UnityEditorInternal;

namespace GoldMineFrontier.Editor
{
    /// <summary>
    /// STEP 129 leak check (development only, nothing here goes into the game): while the Profiler is connected to the phone
    /// (<see cref="PerformanceCapture.Connect"/>), <see cref="Start"/> writes the memory counters of the newest recorded frame to a
    /// tab-separated file every interval (the Profiler keeps only the last few hundred frames, so a 30 minute run cannot be read back
    /// afterwards). <see cref="Report"/> reads the file and gives, per counter, the first, last and highest value and the growth per minute
    /// (<see cref="PerformanceStats.SlopePerMinute"/>). The file stays after a script reload, the timer does not: start it again.
    /// (메모리 누수 검사: 1분마다 휴대폰 메모리를 파일에 적고, 시간에 따라 늘어나는지 계산)
    /// </summary>
    public static class MemoryLog
    {
        public const string DefaultPath = "Builds/memory_log.tsv";

        // name shown, Profiler counter name, divisor to the shown unit
        private static readonly string[,] Counters =
        {
            { "Total used (MB)", "Total Used Memory", "1048576" },
            { "System used (MB)", "System Used Memory", "1048576" },
            { "App resident (MB)", "App Resident Memory", "1048576" }, // what the phone actually holds for the app
            { "GC heap (MB)", "GC Used Memory", "1048576" },
            { "Graphics (MB)", "Gfx Used Memory", "1048576" },
            { "Audio (MB)", "Audio Used Memory", "1048576" },
            { "Textures (MB)", "Texture Memory", "1048576" },
            { "Meshes (MB)", "Mesh Memory", "1048576" },
            { "Materials", "Material Count", "1" },
            { "Textures", "Texture Count", "1" },
            { "Meshes", "Mesh Count", "1" },
            { "Game objects", "Game Object Count", "1" },
            { "Objects", "Object Count", "1" },
        };

        private static string path;
        private static double intervalSeconds;
        private static double started;
        private static double nextSample;

        public static bool Running => path != null;

        /// <summary>Starts a new log file (an old one at the path is replaced) and takes the first sample at once.</summary>
        public static string Start(string filePath, double interval)
        {
            Stop();
            var header = new StringBuilder("Minutes\tFrame");
            for (int r = 0; r < Counters.GetLength(0); r++)
            {
                header.Append('\t').Append(Counters[r, 0]);
            }
            string dir = Path.GetDirectoryName(filePath);
            if (!string.IsNullOrEmpty(dir))
            {
                Directory.CreateDirectory(dir);
            }
            File.WriteAllText(filePath, header + "\n");
            path = filePath;
            intervalSeconds = Math.Max(1, interval);
            started = EditorApplication.timeSinceStartup;
            nextSample = started;
            EditorApplication.update += Tick;
            return "Memory log started: " + filePath + ", every " + intervalSeconds + " s";
        }

        public static void Stop()
        {
            EditorApplication.update -= Tick;
            path = null;
        }

        private static void Tick()
        {
            double now = EditorApplication.timeSinceStartup;
            if (path == null || now < nextSample)
            {
                return;
            }
            nextSample += intervalSeconds;
            string line = Sample((now - started) / 60.0);
            if (line != null)
            {
                File.AppendAllText(path, line + "\n");
            }
        }

        /// <summary>One file line from the newest frame that carries the counters, or null when no frame is recorded.</summary>
        private static string Sample(double minutes)
        {
            CultureInfo c = CultureInfo.InvariantCulture;
            int last = ProfilerDriver.lastFrameIndex;
            for (int f = last; f >= Math.Max(ProfilerDriver.firstFrameIndex, last - 30); f--)
            {
                using (RawFrameDataView view = ProfilerDriver.GetRawFrameDataView(f, 0))
                {
                    if (view == null || !view.valid)
                    {
                        continue;
                    }
                    var b = new StringBuilder(minutes.ToString("0.00", c)).Append('\t').Append(f);
                    for (int r = 0; r < Counters.GetLength(0); r++)
                    {
                        int id = view.GetMarkerId(Counters[r, 1]);
                        b.Append('\t');
                        if (id != FrameDataView.invalidMarkerId && view.HasCounterValue(id))
                        {
                            b.Append((view.GetCounterValueAsDouble(id) / double.Parse(Counters[r, 2], c)).ToString("0.###", c));
                        }
                    }
                    return b.ToString();
                }
            }
            return null;
        }

        /// <summary>Per counter: first, last, highest and growth per minute over the whole file.</summary>
        public static string Report(string filePath)
        {
            if (!File.Exists(filePath))
            {
                return "No memory log at " + filePath;
            }
            string[] lines = File.ReadAllLines(filePath);
            if (lines.Length < 3)
            {
                return "Not enough samples in " + filePath;
            }
            CultureInfo c = CultureInfo.InvariantCulture;
            string[] names = lines[0].Split('\t');
            var b = new StringBuilder();
            b.Append(lines.Length - 1).Append(" samples over ").Append(lines[lines.Length - 1].Split('\t')[0]).Append(" minutes\n");
            b.Append("what | first | last | highest | per minute\n");
            for (int col = 2; col < names.Length; col++)
            {
                var minutes = new List<double>();
                var values = new List<double>();
                for (int i = 1; i < lines.Length; i++)
                {
                    string[] cells = lines[i].Split('\t');
                    if (cells.Length > col && double.TryParse(cells[col], NumberStyles.Float, c, out double v)
                        && double.TryParse(cells[0], NumberStyles.Float, c, out double m))
                    {
                        minutes.Add(m);
                        values.Add(v);
                    }
                }
                if (values.Count == 0)
                {
                    b.Append(names[col]).Append(" | - | - | - | -\n");
                    continue;
                }
                b.Append(names[col]).Append(" | ").Append(values[0].ToString("0.#", c)).Append(" | ")
                    .Append(values[values.Count - 1].ToString("0.#", c)).Append(" | ").Append(PerformanceStats.Max(values).ToString("0.#", c))
                    .Append(" | ").Append(PerformanceStats.SlopePerMinute(minutes, values).ToString("+0.###;-0.###;0", c)).Append('\n');
            }
            return b.ToString();
        }
    }
}
