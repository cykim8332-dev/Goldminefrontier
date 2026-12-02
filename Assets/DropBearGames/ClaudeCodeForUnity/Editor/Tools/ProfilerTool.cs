// -----------------------------------------------------------------------------
// (c) Drop Bear Games 2026. All rights reserved.
// -----------------------------------------------------------------------------
using System;
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;
#if UNITY_2020_2_OR_NEWER
using Unity.Profiling;
#endif

namespace ClaudeCode.Unity.Editor
{
    /// <summary>
    /// Samples Play-mode performance for a few seconds as a background job (kind
    /// "profile") and reports fps/frame-time statistics plus render stats. Read-only —
    /// it starts nothing, changes nothing, and needs no gate; it only OBSERVES a Play
    /// mode something else started (use editor_state or run_scenario to enter Play mode).
    /// </summary>
    internal sealed class ProfilerTool : IClaudeTool
    {
        public string Name => "profiler_capture";
        public string Description =>
            "Sample Play-mode performance for 'duration_seconds' (default 5, max 60) and return a job " +
            "id immediately; poll job_status for the report. Captured per frame: frame time (min/avg/" +
            "max/p95 ms and fps), draw calls, batches, SetPass calls, triangles and vertices; on Unity " +
            "2020.2+ also GC allocated per frame, total used memory and main-thread time. Requires the " +
            "editor to already be IN Play mode (this tool never enters it). One capture at a time. A " +
            "domain reload mid-capture discards the samples (the job reports 'interrupted').";

        public InputSchema Schema => new InputSchema
        {
            Properties = new Dictionary<string, PropertyDef>
            {
                { "duration_seconds", PropertyDef.Int("How long to sample (default 5, max 60).") }
            },
            Required = new List<string>()
        };

        public string Execute(string inputJson)
        {
            if (!EditorApplication.isPlaying)
                throw new ToolExecutionException(
                    "profiler_capture only works in Play mode. Enter Play mode first (editor_state 'play' " +
                    "or a run_scenario step), then start the capture.");

            if (ProfilerSampler.IsBusy)
                throw new ToolExecutionException(
                    "A profiler capture is already running — poll job_status and retry when it finishes.");

            if (!SimpleJson.TryGetInt(inputJson, "duration_seconds", out int duration) || duration <= 0)
                duration = 5;
            if (duration > 60) duration = 60;

            Job job = JobRegistry.Create("profile");
            JobRegistry.Append(job, $"Profiler capture started for {duration}s.");
            ProfilerSampler.Begin(job.Id, duration);

            return $"Started profiler capture {job.Id} ({duration}s). Poll job_status with id \"{job.Id}\".";
        }
    }

    /// <summary>
    /// The per-frame sampling loop behind profiler_capture. Deliberately NOT reload-
    /// surviving: the in-memory samples die with the domain, so the job is left for
    /// JobRegistry's sweep to mark "interrupted" — which is the truthful outcome.
    /// </summary>
    internal static class ProfilerSampler
    {
        #region Private

        private static bool _busy;
        private static string _jobId;
        private static double _endTime;
        private static double _lastTickTime;
        private static int _lastFrameCount;

        private static readonly List<double> _frameMs = new List<double>();
        private static readonly List<int> _drawCalls = new List<int>();
        private static readonly List<int> _batches = new List<int>();
        private static readonly List<int> _setPassCalls = new List<int>();
        private static readonly List<int> _triangles = new List<int>();
        private static readonly List<int> _vertices = new List<int>();

#if UNITY_2020_2_OR_NEWER
        private static ProfilerRecorder _gcAllocated;
        private static ProfilerRecorder _totalMemory;
        private static ProfilerRecorder _mainThread;
        private static readonly List<long> _gcBytesPerFrame = new List<long>();
        private static readonly List<double> _mainThreadMs = new List<double>();
#endif

        #endregion

        #region Public Methods

        public static bool IsBusy => _busy;

        public static void Begin(string jobId, int durationSeconds)
        {
            _jobId = jobId;
            _endTime = EditorApplication.timeSinceStartup + durationSeconds;
            _lastTickTime = EditorApplication.timeSinceStartup;
            _lastFrameCount = Time.frameCount;

            _frameMs.Clear();
            _drawCalls.Clear();
            _batches.Clear();
            _setPassCalls.Clear();
            _triangles.Clear();
            _vertices.Clear();

#if UNITY_2020_2_OR_NEWER
            _gcBytesPerFrame.Clear();
            _mainThreadMs.Clear();
            // Valid is checked on every read: some counters are absent on some
            // versions/pipelines, in which case their line is simply omitted.
            _gcAllocated = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
            _totalMemory = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "Total Used Memory");
            _mainThread  = ProfilerRecorder.StartNew(ProfilerCategory.Internal, "Main Thread", 15);
#endif

            _busy = true;
            EditorApplication.update -= Tick;
            EditorApplication.update += Tick;
        }

        #endregion

        #region Private Methods

        private static void Tick()
        {
            if (!_busy) { EditorApplication.update -= Tick; return; }

            Job job = JobRegistry.Get(_jobId);
            if (job == null) { StopSampling(); return; }

            if (!EditorApplication.isPlaying)
            {
                Finish(job, "Play mode exited mid-capture — report covers the frames sampled before exit.");
                return;
            }

            // EditorApplication.update can tick more than once per rendered frame;
            // only record when a new frame has actually been produced.
            int frame = Time.frameCount;
            double now = EditorApplication.timeSinceStartup;
            if (frame != _lastFrameCount)
            {
                _lastFrameCount = frame;
                _frameMs.Add((now - _lastTickTime) * 1000.0);
                _lastTickTime = now;

                RecordRenderStats();
#if UNITY_2020_2_OR_NEWER
                if (_gcAllocated.Valid) _gcBytesPerFrame.Add(_gcAllocated.LastValue);
                if (_mainThread.Valid)  _mainThreadMs.Add(_mainThread.LastValue / 1_000_000.0);
#endif
            }
            else
            {
                _lastTickTime = now;
            }

            if (now >= _endTime)
                Finish(job, null);
        }

        /// <summary>
        /// All UnityStats reads live here: the type is public but undocumented, so if a
        /// future Unity version breaks it, this one method is the whole fix surface.
        /// </summary>
        private static void RecordRenderStats()
        {
            _drawCalls.Add(UnityStats.drawCalls);
            _batches.Add(UnityStats.batches);
            _setPassCalls.Add(UnityStats.setPassCalls);
            _triangles.Add(UnityStats.triangles);
            _vertices.Add(UnityStats.vertices);
        }

        private static void Finish(Job job, string note)
        {
            var sb = new StringBuilder();
            if (note != null) sb.AppendLine($"NOTE: {note}");

            int frames = _frameMs.Count;
            sb.AppendLine($"Frames sampled: {frames}");

            if (frames > 0)
            {
                double min = double.MaxValue, max = 0, sum = 0;
                foreach (double ms in _frameMs)
                {
                    if (ms < min) min = ms;
                    if (ms > max) max = ms;
                    sum += ms;
                }
                double avg = sum / frames;
                double p95 = Percentile95(_frameMs);

                sb.AppendLine($"Frame time ms: min {min:F2} / avg {avg:F2} / max {max:F2} / p95 {p95:F2}");
                sb.AppendLine($"FPS: min {(max > 0 ? 1000.0 / max : 0):F1} / avg {(avg > 0 ? 1000.0 / avg : 0):F1} / max {(min > 0 ? 1000.0 / min : 0):F1}");
                AppendIntStat(sb, "Draw calls", _drawCalls);
                AppendIntStat(sb, "Batches", _batches);
                AppendIntStat(sb, "SetPass calls", _setPassCalls);
                AppendIntStat(sb, "Triangles", _triangles);
                AppendIntStat(sb, "Vertices", _vertices);

#if UNITY_2020_2_OR_NEWER
                if (_gcBytesPerFrame.Count > 0)
                {
                    long gcMax = 0, gcSum = 0;
                    foreach (long b in _gcBytesPerFrame)
                    {
                        if (b > gcMax) gcMax = b;
                        gcSum += b;
                    }
                    sb.AppendLine($"GC allocated per frame: avg {gcSum / _gcBytesPerFrame.Count} B / max {gcMax} B");
                }
                if (_totalMemory.Valid)
                    sb.AppendLine($"Total used memory: {_totalMemory.LastValue / (1024.0 * 1024.0):F1} MB");
                if (_mainThreadMs.Count > 0)
                {
                    double mtSum = 0;
                    foreach (double ms in _mainThreadMs) mtSum += ms;
                    sb.AppendLine($"Main thread ms: avg {mtSum / _mainThreadMs.Count:F2} / p95 {Percentile95(_mainThreadMs):F2}");
                }
#endif
            }

            JobRegistry.SetResult(job, sb.ToString());
            JobRegistry.SetStatus(job, "succeeded");
            StopSampling();
        }

        private static void AppendIntStat(StringBuilder sb, string label, List<int> values)
        {
            if (values.Count == 0) return;
            long sum = 0;
            int max = 0;
            foreach (int v in values)
            {
                if (v > max) max = v;
                sum += v;
            }
            sb.AppendLine($"{label}: avg {sum / values.Count} / max {max}");
        }

        private static double Percentile95(List<double> values)
        {
            var sorted = new List<double>(values);
            sorted.Sort();
            int index = (int)Math.Ceiling(0.95 * sorted.Count) - 1;
            if (index < 0) index = 0;
            if (index >= sorted.Count) index = sorted.Count - 1;
            return sorted[index];
        }

        private static void StopSampling()
        {
            _busy = false;
            EditorApplication.update -= Tick;
#if UNITY_2020_2_OR_NEWER
            if (_gcAllocated.Valid) _gcAllocated.Dispose();
            if (_totalMemory.Valid) _totalMemory.Dispose();
            if (_mainThread.Valid)  _mainThread.Dispose();
#endif
        }

        #endregion
    }
}
