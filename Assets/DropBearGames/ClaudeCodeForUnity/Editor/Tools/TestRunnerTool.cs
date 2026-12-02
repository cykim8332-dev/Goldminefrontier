// -----------------------------------------------------------------------------
// (c) Drop Bear Games 2026. All rights reserved.
// -----------------------------------------------------------------------------
// This whole file compiles only when the Unity Test Framework package is present.
// CLAUDECODE_UTF is defined by a versionDefines entry in the asmdef
// (com.unity.test-framework >= 1.0). Without the package the tool simply does not
// exist — cleaner than shipping a stub that reports "not installed".
#if CLAUDECODE_UTF
using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;

namespace ClaudeCode.Unity.Editor
{
    /// <summary>
    /// Runs Unity Test Framework tests (Edit mode or Play mode) asynchronously via TestRunnerApi,
    /// returning a job id immediately. Per-test results and a summary land on the job as the run
    /// progresses; poll job_status. Gated behind AllowPlayModeAutomation (Play mode runs drive the
    /// game and reload the domain). All the run/callback plumbing and reload survival is in
    /// <see cref="TestRunController"/>.
    /// </summary>
    internal sealed class TestRunnerTool : IClaudeTool
    {
        public string Name => "run_tests";

        public string Description =>
            "Run Unity Test Framework tests and return a job id immediately; poll job_status for " +
            "per-test results and a summary. 'mode' is 'edit' or 'play' (required). 'filter' " +
            "(optional) matches tests whose full name CONTAINS the substring (mapped to a regex over " +
            "group names). 'timeout_seconds' (optional, default 300, max 900). Play mode runs reload " +
            "the domain mid-run; results are still collected. Only one run at a time.";

        public InputSchema Schema => new InputSchema
        {
            Properties = new Dictionary<string, PropertyDef>
            {
                { "mode", PropertyDef.StringEnum("Which test mode to run.", "edit", "play") },
                { "filter", PropertyDef.String(
                    "Optional substring of a test's full name (namespace.fixture.test) to run only matching tests.") },
                { "timeout_seconds", PropertyDef.Int("Deadline in seconds (default 300, max 900).") }
            },
            Required = new List<string> { "mode" }
        };

        public string Execute(string inputJson)
        {
            var settings = ClaudeCodeSettings.GetOrCreate();
            if (!settings.AllowPlayModeAutomation)
                throw new ToolExecutionException(
                    "run_tests is disabled. Enable 'Allow Play mode automation' in " +
                    "Project Settings > MCP for Unity (off by default — Play mode test runs drive the game).");

            if (TestRunController.IsBusy)
                throw new ToolExecutionException(
                    "A test run is already in progress. Poll job_status and retry when it finishes.");

            string mode;
            SimpleJson.TryGetString(inputJson, "mode", out mode);
            if (mode != "edit" && mode != "play")
                throw new ToolExecutionException("'mode' must be 'edit' or 'play'.");

            string filter;
            SimpleJson.TryGetString(inputJson, "filter", out filter);

            int timeout;
            if (!SimpleJson.TryGetInt(inputJson, "timeout_seconds", out timeout) || timeout <= 0)
                timeout = 300;
            if (timeout > 900) timeout = 900;

            return TestRunController.Begin(mode, filter, timeout);
        }
    }

    /// <summary>
    /// Drives the TestRunnerApi run and collects results, surviving the domain reload that a Play
    /// mode run causes. The ICallbacks instance is a plain C# object that does NOT survive a reload,
    /// so it is re-created and re-registered on every [InitializeOnLoad] while a run is in flight —
    /// UTF keeps the run going internally and invokes the freshly registered callbacks after the
    /// reload. Incremental results are written straight onto the Job (which JobRegistry persists to
    /// SessionState), so nothing is lost.
    ///
    /// Persisted run marker: SessionState key "ClaudeCode.TestRun.v1" holds the active job id and the
    /// realtime deadline.
    /// </summary>
    [InitializeOnLoad]
    internal static class TestRunController
    {
        internal const string SESSION_KEY = "ClaudeCode.TestRun.v1";

        [Serializable]
        private sealed class TestRunState
        {
            public bool Active;
            public string JobId;
            public double DeadlineRealtime;
        }

        private static TestRunState _state;
        private static TestRunnerApi _api;
        private static TestCallbacks _callbacks;
        private static bool _registered;
        private static bool _timeoutAttached;

        public static bool IsBusy => _state != null && _state.Active;

        static TestRunController()
        {
            // Resume path: re-adopt an in-flight run after a domain reload (e.g. Play mode tests).
            string json = SessionState.GetString(SESSION_KEY, "");
            if (string.IsNullOrEmpty(json)) return;

            TestRunState st = null;
            try { st = JsonUtility.FromJson<TestRunState>(json); }
            catch (Exception) { st = null; }

            if (st == null || !st.Active)
            {
                SessionState.EraseString(SESSION_KEY);
                return;
            }

            _state = st;
            JobRegistry.Claim(st.JobId); // synchronous, before JobRegistry's sweep
            EnsureRegistered();          // re-attach callbacks so UTF's resumed run reaches us
            AttachTimeout();

            EditorApplication.delayCall += () =>
            {
                Job job = JobRegistry.Get(st.JobId);
                if (job != null && job.Status == "running")
                    JobRegistry.Append(job, "Resumed test run after domain reload (Play mode).");
            };
        }

        #region Public entry

        public static string Begin(string mode, string filterSubstring, int timeoutSeconds)
        {
            Job job = JobRegistry.Create("tests");
            JobRegistry.Append(job, $"Test run requested: mode={mode}, timeout={timeoutSeconds}s" +
                                    (string.IsNullOrEmpty(filterSubstring) ? "" : $", filter=\"{filterSubstring}\""));

            _state = new TestRunState
            {
                Active = true,
                JobId = job.Id,
                DeadlineRealtime = EditorApplication.timeSinceStartup + timeoutSeconds
            };
            Persist();

            EnsureRegistered();
            AttachTimeout();

            var filter = new Filter
            {
                testMode = mode == "play" ? TestMode.PlayMode : TestMode.EditMode
            };
            if (!string.IsNullOrEmpty(filterSubstring))
            {
                // groupNames is regex-matched against the full test name; make the substring literal.
                filter.groupNames = new[] { ".*" + Regex.Escape(filterSubstring) + ".*" };
            }

            try
            {
                _api.Execute(new ExecutionSettings(filter));
            }
            catch (Exception ex)
            {
                JobRegistry.Append(job, "Failed to start test run: " + ex.Message);
                JobRegistry.SetStatus(job, "failed");
                Complete();
                throw new ToolExecutionException("Could not start the test run: " + ex.Message);
            }

            return $"Started {mode}-mode test run {job.Id} (timeout {timeoutSeconds}s). Poll job_status with id \"{job.Id}\".";
        }

        #endregion

        #region Registration / lifecycle

        private static void EnsureRegistered()
        {
            if (_registered) return;
            _api = ScriptableObject.CreateInstance<TestRunnerApi>();
            _callbacks = new TestCallbacks();
            _api.RegisterCallbacks(_callbacks);
            _registered = true;
        }

        private static void AttachTimeout()
        {
            if (_timeoutAttached) return;
            EditorApplication.update += TimeoutTick;
            _timeoutAttached = true;
        }

        private static void DetachTimeout()
        {
            if (!_timeoutAttached) return;
            EditorApplication.update -= TimeoutTick;
            _timeoutAttached = false;
        }

        private static void TimeoutTick()
        {
            if (_state == null || !_state.Active) { DetachTimeout(); return; }

            if (EditorApplication.timeSinceStartup > _state.DeadlineRealtime)
            {
                Job job = JobRegistry.Get(_state.JobId);
                if (job != null && job.Status == "running")
                {
                    JobRegistry.Append(job,
                        "Test run exceeded its timeout; marked failed. Note: the run cannot be " +
                        "cancelled programmatically on this Test Framework version, so it may still " +
                        "be finishing in the background.");
                    JobRegistry.SetStatus(job, "failed");
                }
                Complete();
            }
        }

        /// <summary>Ends tracking of the current run (leaves callbacks registered; they no-op with no active state).</summary>
        private static void Complete()
        {
            if (_state != null) _state.Active = false;
            _state = null;
            SessionState.EraseString(SESSION_KEY);
            DetachTimeout();
        }

        private static void Persist()
        {
            if (_state == null) return;
            try { SessionState.SetString(SESSION_KEY, JsonUtility.ToJson(_state)); }
            catch (Exception ex) { Debug.LogWarning("[MCP for Unity] Could not persist test run state: " + ex.Message); }
        }

        private static Job CurrentJob()
        {
            return _state != null && _state.Active ? JobRegistry.Get(_state.JobId) : null;
        }

        #endregion

        #region Callbacks

        private sealed class TestCallbacks : ICallbacks
        {
            public void RunStarted(ITestAdaptor testsToRun)
            {
                Job job = CurrentJob();
                if (job != null)
                    JobRegistry.Append(job, $"Run started: {testsToRun.TestCaseCount} test case(s).");
            }

            public void TestStarted(ITestAdaptor test) { /* per-test start is noise; ignore */ }

            public void TestFinished(ITestResultAdaptor result)
            {
                // Only report leaf test cases; parents/suites arrive with HasChildren == true.
                if (result.HasChildren) return;

                Job job = CurrentJob();
                if (job == null) return;

                string tag = StatusTag(result.TestStatus);
                string fullName = result.Test != null ? result.Test.FullName : result.FullName;
                string line = $"{tag} {fullName} ({result.Duration:F3}s)";
                if (!string.IsNullOrEmpty(result.Message))
                    line += " — " + Flatten(result.Message);

                JobRegistry.Append(job, line);
                JobRegistry.AppendResult(job, line + "\n");
            }

            public void RunFinished(ITestResultAdaptor result)
            {
                Job job = CurrentJob();
                if (job != null)
                {
                    string summary =
                        $"Run finished: {result.PassCount} passed, {result.FailCount} failed, " +
                        $"{result.SkipCount} skipped, {result.InconclusiveCount} inconclusive " +
                        $"(duration {result.Duration:F2}s).";
                    JobRegistry.Append(job, summary);
                    JobRegistry.AppendResult(job, summary + "\n");
                    JobRegistry.SetStatus(job, result.FailCount > 0 ? "failed" : "succeeded");
                }
                Complete();
            }
        }

        private static string StatusTag(TestStatus status)
        {
            switch (status)
            {
                case TestStatus.Passed:       return "PASS";
                case TestStatus.Failed:       return "FAIL";
                case TestStatus.Skipped:      return "SKIP";
                case TestStatus.Inconclusive: return "INCONCLUSIVE";
                default:                      return status.ToString();
            }
        }

        private static string Flatten(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            return s.Replace("\r", " ").Replace("\n", " ").Replace("\t", " ");
        }

        #endregion
    }
}
#endif
