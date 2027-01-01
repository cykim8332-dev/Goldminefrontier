using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.Profiling;
using UnityEditorInternal;
using UnityEngine;

namespace GoldMineFrontier.Editor
{
    /// <summary>
    /// STEP 127 performance measurement (development only, nothing here goes into the game):
    /// <list type="bullet">
    /// <item><see cref="BuildProfilingApk"/> builds a development APK that the Unity Profiler can connect to, with frame timing on so the
    /// GPU time is recorded; the frame timing setting is put back afterwards, so the project settings do not change.</item>
    /// <item><see cref="Connect"/> connects the Profiler to the phone through an adb port forward (adb forward tcp:55000 tcp:55000 — the
    /// development player listens on 55000, see "Player connection … [Port]" in logcat). The Profiler window is opened and the CPU,
    /// rendering and memory areas are switched on, otherwise the phone sends no counters.</item>
    /// <item><see cref="Summarize"/> reads the recorded frames and gives a table: CPU and GPU frame time, draw calls, triangles,
    /// memory and garbage made per frame, as average / 95% / max (<see cref="PerformanceStats"/>).</item>
    /// </list>
    /// (성능 측정 도구: 측정용 빌드·휴대폰 연결·기록 요약)
    /// </summary>
    public static class PerformanceCapture
    {
        private const string MenuRoot = "Tools/Gold Mine Frontier/Performance/";
        public const string DefaultApkPath = "Builds/step127_profiling.apk";
        public const string LocalAddress = "127.0.0.1:55000";

        // Profiler counters read from each frame: name shown, counter name, divisor to the shown unit, number format
        private static readonly string[,] Counters =
        {
            { "Main thread CPU (ms)", "CPU Main Thread Frame Time", "1000000", "0.0" },
            { "Render thread CPU (ms)", "CPU Render Thread Frame Time", "1000000", "0.0" },
            { "GPU (ms)", "GPU Frame Time", "1000000", "0.0" }, // from frame timing; the Profiler's own GPU module does not work with Vulkan
            { "Batches", "Batches Count", "1", "0" },
            { "SetPass calls", "SetPass Calls Count", "1", "0" },
            { "Draw calls", "Draw Calls Count", "1", "0" },
            { "Triangles (k)", "Triangles Count", "1000", "0.0" },
            { "Total used memory (MB)", "Total Used Memory", "1048576", "0.0" },
            { "System used memory (MB)", "System Used Memory", "1048576", "0.0" },
            { "GC heap (MB)", "GC Used Memory", "1048576", "0.0" },
            { "GC made per frame (KB)", "GC Allocated In Frame", "1024", "0.00" },
        };

        [MenuItem(MenuRoot + "Build Profiling APK")]
        private static void BuildMenu() => Debug.Log(BuildProfilingApk(DefaultApkPath));

        [MenuItem(MenuRoot + "Connect To Phone")]
        private static void ConnectMenu() => Debug.Log(Connect(LocalAddress));

        [MenuItem(MenuRoot + "Summarize Recorded Frames")]
        private static void SummarizeMenu() => Debug.Log(Summarize(ProfilerDriver.firstFrameIndex, ProfilerDriver.lastFrameIndex, "all frames"));

        /// <summary>Builds the development APK for the Profiler; returns the result in words.</summary>
        public static string BuildProfilingApk(string path)
        {
            bool frameTiming = PlayerSettings.enableFrameTimingStats;
            try
            {
                PlayerSettings.enableFrameTimingStats = true;
                var options = new BuildPlayerOptions
                {
                    scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                    locationPathName = path,
                    target = BuildTarget.Android,
                    targetGroup = BuildTargetGroup.Android,
                    options = BuildOptions.Development,
                };
                BuildReport report = BuildPipeline.BuildPlayer(options);
                return "Profiling build " + report.summary.result + ": " + path + ", errors " + report.summary.totalErrors + ", "
                    + (report.summary.totalSize / 1048576.0).ToString("0.0") + " MB";
            }
            finally
            {
                PlayerSettings.enableFrameTimingStats = frameTiming;
                AssetDatabase.SaveAssets(); // the build saved the project settings with it on; write the old value back to disk
            }
        }

        /// <summary>Turns the Profiler on and connects it to a player at "ip:port" (port 55000 forwarded from the phone).</summary>
        public static string Connect(string address)
        {
            EditorApplication.ExecuteMenuItem("Window/Analysis/Profiler");
            ProfilerDriver.enabled = true;
            foreach (UnityEngine.Profiling.ProfilerArea area in new[]
                { UnityEngine.Profiling.ProfilerArea.CPU, UnityEngine.Profiling.ProfilerArea.Rendering, UnityEngine.Profiling.ProfilerArea.Memory })
            {
                ProfilerDriver.SetAreaEnabled(area, false); // sent again so the player starts recording these counters
                ProfilerDriver.SetAreaEnabled(area, true);
            }
            ProfilerDriver.DirectIPConnect(address);
            return "Profiler connected to " + ProfilerDriver.GetConnectionIdentifier(ProfilerDriver.connectedProfiler) + " (id "
                + ProfilerDriver.connectedProfiler + "), frames " + ProfilerDriver.firstFrameIndex + ".." + ProfilerDriver.lastFrameIndex;
        }

        /// <summary>Forgets the recorded frames, so the next summary covers only what comes after.</summary>
        public static void ClearFrames() => ProfilerDriver.ClearAllFrames();

        /// <summary>Saves the recorded frames to a .data file the Profiler window can open.</summary>
        public static bool Save(string path) => ProfilerDriver.SaveProfile(path);

        /// <summary>The counter names a frame carries (to see what the phone records).</summary>
        public static List<string> CounterNames(int frame)
        {
            var names = new List<string>();
            using (RawFrameDataView view = ProfilerDriver.GetRawFrameDataView(frame, 0))
            {
                if (view == null || !view.valid)
                {
                    return names;
                }
                var markers = new List<FrameDataView.MarkerInfo>();
                view.GetMarkers(markers);
                foreach (FrameDataView.MarkerInfo m in markers)
                {
                    if (view.HasCounterValue(m.id))
                    {
                        names.Add(m.name);
                    }
                }
            }
            names.Sort(StringComparer.Ordinal);
            return names;
        }

        /// <summary>A table of the frames first..last (main thread view): frame time, GPU time and the counters, average / 95% / max.</summary>
        public static string Summarize(int first, int last, string label)
        {
            if (first < 0 || last < first)
            {
                return "No frames recorded.";
            }
            var frameMs = new List<double>();
            int rows = Counters.GetLength(0);
            var values = new List<double>[rows];
            for (int r = 0; r < rows; r++)
            {
                values[r] = new List<double>();
            }
            for (int f = first; f <= last; f++)
            {
                using (RawFrameDataView view = ProfilerDriver.GetRawFrameDataView(f, 0))
                {
                    if (view == null || !view.valid)
                    {
                        continue;
                    }
                    frameMs.Add(view.frameTimeMs);
                    for (int r = 0; r < rows; r++)
                    {
                        int id = view.GetMarkerId(Counters[r, 1]);
                        if (id != FrameDataView.invalidMarkerId && view.HasCounterValue(id))
                        {
                            values[r].Add(view.GetCounterValueAsDouble(id) / double.Parse(Counters[r, 2], System.Globalization.CultureInfo.InvariantCulture));
                        }
                    }
                }
            }
            var b = new StringBuilder();
            b.Append(label).Append(": frames ").Append(first).Append("..").Append(last).Append(" (").Append(frameMs.Count).Append(" read)\n");
            b.Append("what | average | 95% | max\n");
            b.Append(PerformanceStats.Row("Frame time (ms)", frameMs, "0.0")).Append('\n');
            for (int r = 0; r < rows; r++)
            {
                b.Append(PerformanceStats.Row(Counters[r, 0], values[r], Counters[r, 3])).Append('\n');
            }
            b.Append("Dropped frames (over ").Append(PerformanceStats.DroppedFrameMs).Append(" ms): ")
                .Append((PerformanceStats.ShareOver(frameMs, PerformanceStats.DroppedFrameMs) * 100).ToString("0.0")).Append("%");
            return b.ToString();
        }

        /// <summary>
        /// The markers that take the most main thread time of their own (without their children), average ms per frame over the last
        /// frames — where the CPU time goes. "WaitForTargetFPS" is the idle time until the next 30 FPS frame.
        /// </summary>
        public static string TopMarkers(int frames, int top)
        {
            int last = ProfilerDriver.lastFrameIndex;
            int first = Math.Max(ProfilerDriver.firstFrameIndex, last - frames + 1);
            if (first < 0 || last < first)
            {
                return "No frames recorded.";
            }
            var self = new Dictionary<string, double>();
            int read = 0;
            for (int f = first; f <= last; f++)
            {
                using (RawFrameDataView view = ProfilerDriver.GetRawFrameDataView(f, 0))
                {
                    if (view == null || !view.valid)
                    {
                        continue;
                    }
                    read++;
                    for (int i = 0; i < view.sampleCount; i++)
                    {
                        double children = 0;
                        int child = i + 1;
                        for (int k = 0; k < view.GetSampleChildrenCount(i); k++)
                        {
                            children += view.GetSampleTimeMs(child);
                            child += 1 + view.GetSampleChildrenCountRecursive(child);
                        }
                        string name = view.GetSampleName(i);
                        self.TryGetValue(name, out double sum);
                        self[name] = sum + view.GetSampleTimeMs(i) - children;
                    }
                }
            }
            if (read == 0)
            {
                return "No frames recorded.";
            }
            return string.Join("\n", self.OrderByDescending(p => p.Value).Take(top)
                .Select(p => p.Key + " " + (p.Value / read).ToString("0.00") + " ms"));
        }

        /// <summary>
        /// STEP 130: the game's own scripts over the last frames — main thread time of each script call with everything it calls, and the
        /// garbage (GC.Alloc) made inside it, per frame on average, biggest first. Also the totals for all game code and the garbage made
        /// by everything else.
        /// </summary>
        public static string GameCode(int frames, int top)
        {
            int last = ProfilerDriver.lastFrameIndex;
            int first = Math.Max(ProfilerDriver.firstFrameIndex, last - frames + 1);
            if (first < 0 || last < first)
            {
                return "No frames recorded.";
            }
            var ms = new Dictionary<string, double>();
            var bytes = new Dictionary<string, double>();
            var allocs = new Dictionary<string, double>();
            double otherBytes = 0;
            int read = 0;
            var ends = new Stack<int>();
            var owners = new Stack<string>();
            for (int f = first; f <= last; f++)
            {
                using (RawFrameDataView view = ProfilerDriver.GetRawFrameDataView(f, 0))
                {
                    if (view == null || !view.valid)
                    {
                        continue;
                    }
                    read++;
                    ends.Clear();
                    owners.Clear();
                    for (int i = 0; i < view.sampleCount; i++)
                    {
                        while (ends.Count > 0 && i > ends.Peek())
                        {
                            ends.Pop();
                            owners.Pop();
                        }
                        string owner = owners.Count > 0 ? owners.Peek() : null;
                        string name = view.GetSampleName(i);
                        if (name == "GC.Alloc")
                        {
                            long size = view.GetSampleMetadataCount(i) > 0 ? view.GetSampleMetadataAsLong(i, 0) : 0;
                            if (owner != null)
                            {
                                Add(bytes, owner, size);
                                Add(allocs, owner, 1);
                            }
                            else
                            {
                                otherBytes += size;
                            }
                        }
                        else if (owner == null && name.StartsWith("GoldMineFrontier.", StringComparison.Ordinal))
                        {
                            owner = ScriptName(name);
                            Add(ms, owner, view.GetSampleTimeMs(i));
                        }
                        ends.Push(i + view.GetSampleChildrenCountRecursive(i));
                        owners.Push(owner);
                    }
                }
            }
            if (read == 0)
            {
                return "No frames recorded.";
            }
            var b = new StringBuilder();
            b.Append("frames ").Append(read).Append(" | game code ").Append((ms.Values.Sum() / read).ToString("0.000")).Append(" ms/frame, garbage ")
                .Append((bytes.Values.Sum() / read).ToString("0")).Append(" B/frame (everything else ").Append((otherBytes / read).ToString("0")).Append(" B/frame)\n");
            b.Append("-- time (ms/frame)\n");
            foreach (KeyValuePair<string, double> p in ms.OrderByDescending(p => p.Value).Take(top))
            {
                b.Append(p.Key).Append(' ').Append((p.Value / read).ToString("0.000")).Append('\n');
            }
            b.Append("-- garbage (B/frame, allocations/frame)\n");
            foreach (KeyValuePair<string, double> p in bytes.OrderByDescending(p => p.Value).Take(top))
            {
                b.Append(p.Key).Append(' ').Append((p.Value / read).ToString("0")).Append(" B ").Append((allocs[p.Key] / read).ToString("0.0")).Append('\n');
            }
            return b.ToString().TrimEnd('\n');
        }

        private static void Add(Dictionary<string, double> sums, string key, double value)
        {
            sums.TryGetValue(key, out double sum);
            sums[key] = sum + value;
        }

        // "GoldMineFrontier.UI.dll!GoldMineFrontier.UI::HudController.LateUpdate() [Invoke]" -> "HudController.LateUpdate"
        public static string ScriptName(string marker)
        {
            int colons = marker.LastIndexOf("::", StringComparison.Ordinal);
            string name = colons >= 0 ? marker.Substring(colons + 2) : marker;
            int paren = name.IndexOf('(');
            return paren >= 0 ? name.Substring(0, paren) : name;
        }

        /// <summary>
        /// STEP 129: what the last build packed, by kind (textures, meshes, shaders, sounds …) and the biggest single assets, in MB — read
        /// from the report Unity keeps of the last build.
        /// </summary>
        public static string BuildContents(int top)
        {
            BuildReport report = BuildReport.GetLatestReport();
            if (report == null)
            {
                return "No build report.";
            }
            var byKind = new Dictionary<string, ulong>();
            var byAsset = new Dictionary<string, ulong>();
            foreach (PackedAssets packed in report.packedAssets)
            {
                foreach (PackedAssetInfo item in packed.contents)
                {
                    string kind = item.type != null ? item.type.Name : "?";
                    byKind.TryGetValue(kind, out ulong k);
                    byKind[kind] = k + item.packedSize;
                    string key = kind + " | " + item.sourceAssetPath;
                    byAsset.TryGetValue(key, out ulong a);
                    byAsset[key] = a + item.packedSize;
                }
            }
            var b = new StringBuilder();
            b.Append("Last build: ").Append(report.summary.outputPath).Append(", ").Append(report.summary.buildEndedAt).Append('\n');
            b.Append("by kind (MB): ").Append(string.Join(", ", byKind.OrderByDescending(p => p.Value).Where(p => p.Value >= 10240)
                .Select(p => p.Key + " " + (p.Value / 1048576.0).ToString("0.00")))).Append('\n');
            foreach (KeyValuePair<string, ulong> p in byAsset.OrderByDescending(p => p.Value).Take(top))
            {
                b.Append((p.Value / 1048576.0).ToString("0.00")).Append(" MB | ").Append(p.Key).Append('\n');
            }
            return b.ToString();
        }
    }
}
