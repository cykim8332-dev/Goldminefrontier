// -----------------------------------------------------------------------------
// (c) Drop Bear Games 2026. All rights reserved.
// -----------------------------------------------------------------------------
using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ClaudeCode.Unity.Editor
{
    /// <summary>
    /// Runs an ordered sequence of steps asynchronously against the Editor, returning immediately
    /// with a job id. Steps can dispatch other MCP tools, wait for time / frames, and wait for Play
    /// or Edit mode, compilation, or a scene to load — so a client can script "enter Play mode, wait
    /// a second, screenshot, exit" without blocking the JSON-RPC call for the whole run.
    ///
    /// Gated behind AllowPlayModeAutomation because it drives Play mode and can invoke any tool.
    /// The heavy lifting (and all domain-reload survival) lives in <see cref="ScenarioRunner"/>.
    /// </summary>
    internal sealed class ScenarioTool : IClaudeTool
    {
        public string Name => "run_scenario";

        public string Description =>
            "Run a sequence of steps asynchronously and return a job id immediately; poll job_status " +
            "for progress and results. Survives the domain reloads that entering/exiting Play mode and " +
            "recompiles cause. Input 'steps' is a JSON array of step objects; 'timeout_seconds' " +
            "(default 120, max 600) fails the run if exceeded (hard cap 50 steps). Step shapes: " +
            "{\"do\":\"tool\",\"tool\":\"<name>\",\"input\":{...}} (runs another MCP tool); " +
            "{\"do\":\"wait_seconds\",\"seconds\":N}; {\"do\":\"wait_frames\",\"frames\":N} " +
            "(Time.frameCount in Play mode, editor update ticks in Edit mode); " +
            "{\"do\":\"wait_until_play\"}; {\"do\":\"wait_until_edit\"}; " +
            "{\"do\":\"wait_until_compiled\"}; {\"do\":\"wait_scene_loaded\",\"scene\":\"Name\"} " +
            "(matches ANY loaded scene, additively loaded ones included). " +
            "Screenshots taken by tool steps are stored on the job but only the LAST image's data is kept.";

        public InputSchema Schema => new InputSchema
        {
            Properties = new Dictionary<string, PropertyDef>
            {
                { "steps", new PropertyDef {
                    Type = "array",
                    Description = "Ordered array of step objects (see the tool description for the shapes)." } },
                { "timeout_seconds", PropertyDef.Int("Overall deadline in seconds (default 120, max 600).") }
            },
            Required = new List<string> { "steps" }
        };

        public string Execute(string inputJson)
        {
            var settings = ClaudeCodeSettings.GetOrCreate();
            if (!settings.AllowPlayModeAutomation)
                throw new ToolExecutionException(
                    "run_scenario is disabled. Enable 'Allow Play mode automation' in " +
                    "Project Settings > MCP for Unity (off by default — it drives Play mode and can invoke any tool).");

            if (ScenarioRunner.IsBusy)
                throw new ToolExecutionException(
                    "A scenario is already running. Only one scenario runs at a time — poll job_status and retry when it finishes.");

            string stepsArray;
            if (!SimpleJson.TryGetArrayJson(inputJson, "steps", out stepsArray))
                throw new ToolExecutionException("'steps' is required and must be a JSON array of step objects.");

            List<string> steps = SimpleJson.SplitTopLevelArrayElements(stepsArray);
            if (steps.Count == 0)
                throw new ToolExecutionException("'steps' must contain at least one step object.");
            if (steps.Count > 50)
                throw new ToolExecutionException($"Too many steps ({steps.Count}); the hard cap is 50.");

            // Validate each element is an object with a recognised "do" before we start.
            for (int i = 0; i < steps.Count; i++)
            {
                string s = steps[i];
                if (string.IsNullOrEmpty(s) || s[0] != '{')
                    throw new ToolExecutionException($"Step {i} is not a JSON object: {s}");
                string doType;
                if (!SimpleJson.TryGetString(s, "do", out doType) || string.IsNullOrEmpty(doType))
                    throw new ToolExecutionException($"Step {i} is missing a \"do\" field.");
            }

            int timeout;
            if (!SimpleJson.TryGetInt(inputJson, "timeout_seconds", out timeout) || timeout <= 0)
                timeout = 120;
            if (timeout > 600) timeout = 600;

            string id = ScenarioRunner.Begin(steps, timeout);
            return $"Started scenario {id} ({steps.Count} step(s), timeout {timeout}s). Poll job_status with id \"{id}\".";
        }
    }

    /// <summary>
    /// Owns the running scenario: the per-tick state machine on EditorApplication.update, the
    /// SessionState persistence that lets a run continue across the domain reloads that Play mode /
    /// recompiles cause, and the [InitializeOnLoad] resume path.
    ///
    /// Persisted state lives at SessionState key "ClaudeCode.Scenario.v1" as a JSON-serialized
    /// <see cref="ScenarioState"/>. Reload-survival rule for tool steps: the queue index is advanced
    /// and persisted BEFORE the tool is dispatched, and an in-flight marker records which step is
    /// mid-dispatch. So if the dispatched tool triggers a reload (editor_state play/stop, refresh),
    /// the step is never re-run after the reload; at worst its result was lost to the reload, which
    /// the resume path notes in the log. Wait steps are naturally idempotent (they re-check a
    /// condition), so they need no pre-advance.
    /// </summary>
    [InitializeOnLoad]
    internal static class ScenarioRunner
    {
        #region Persisted state

        internal const string SESSION_KEY = "ClaudeCode.Scenario.v1";

        [Serializable]
        private sealed class ScenarioState
        {
            public bool Active;
            public string JobId;
            public int CurrentIndex;
            public int TotalSteps;
            public List<string> Steps = new List<string>();
            public double DeadlineRealtime;

            // In-flight tool marker: >= 0 while a tool step is dispatching. Used only to detect a
            // reload that happened mid-dispatch so we can log "result lost" on resume.
            public int InFlightToolIndex = -1;
            public string InFlightToolName;

            // Per-step wait bookkeeping (only meaningful for the current wait step).
            public bool StepStarted;
            public double WaitDeadlineRealtime; // wait_seconds
            public long WaitTargetFrame;        // wait_frames (Play mode)
            public int WaitTicksRemaining;      // wait_frames (Edit mode)
            public string WaitSceneName;        // wait_scene_loaded
        }

        #endregion

        #region State

        private static ScenarioState _state;
        private static bool _attached;

        #endregion

        public static bool IsBusy => _state != null && _state.Active;

        static ScenarioRunner()
        {
            // Resume path: if a scenario was in flight when the domain reloaded, re-adopt it.
            string json = SessionState.GetString(SESSION_KEY, "");
            if (string.IsNullOrEmpty(json)) return;

            ScenarioState st = null;
            try { st = JsonUtility.FromJson<ScenarioState>(json); }
            catch (Exception) { st = null; }

            if (st == null || !st.Active)
            {
                SessionState.EraseString(SESSION_KEY);
                return;
            }

            _state = st;
            JobRegistry.Claim(st.JobId); // synchronous, before JobRegistry's delayCall sweep

            // Note the reload on the next tick, once JobRegistry has finished its own load work.
            EditorApplication.delayCall += NoteResume;
            Attach();
        }

        #region Public entry

        public static string Begin(List<string> steps, int timeoutSeconds)
        {
            Job job = JobRegistry.Create("scenario");
            JobRegistry.Append(job, $"Scenario started with {steps.Count} step(s), timeout {timeoutSeconds}s.");

            _state = new ScenarioState
            {
                Active = true,
                JobId = job.Id,
                CurrentIndex = 0,
                TotalSteps = steps.Count,
                Steps = steps,
                DeadlineRealtime = EditorApplication.timeSinceStartup + timeoutSeconds,
                InFlightToolIndex = -1
            };
            Persist();
            Attach();
            return job.Id;
        }

        #endregion

        #region Update loop

        private static void Attach()
        {
            if (_attached) return;
            EditorApplication.update += Tick;
            _attached = true;
        }

        private static void Detach()
        {
            if (!_attached) return;
            EditorApplication.update -= Tick;
            _attached = false;
        }

        private static void NoteResume()
        {
            if (_state == null) return;
            Job job = JobRegistry.Get(_state.JobId);
            if (job == null) return;

            if (_state.InFlightToolIndex >= 0)
            {
                JobRegistry.Append(job,
                    $"Resumed after domain reload; step {_state.InFlightToolIndex} " +
                    $"({_state.InFlightToolName}) was mid-dispatch — its result was lost to the reload.");
                _state.InFlightToolIndex = -1;
                Persist();
            }
            else
            {
                JobRegistry.Append(job,
                    $"Resumed scenario after domain reload at step {_state.CurrentIndex}/{_state.TotalSteps}.");
            }
        }

        private static void Tick()
        {
            if (_state == null || !_state.Active) { Detach(); return; }

            Job job = JobRegistry.Get(_state.JobId);
            if (job == null)
            {
                // The job aged out of the registry (>10 newer jobs) — abandon quietly.
                ClearAndDetach();
                return;
            }

            // Overall deadline.
            if (EditorApplication.timeSinceStartup > _state.DeadlineRealtime)
            {
                JobRegistry.Append(job, $"Scenario timed out at step {_state.CurrentIndex}/{_state.TotalSteps}.");
                Finish(job, "failed");
                return;
            }

            // Done?
            if (_state.CurrentIndex >= _state.Steps.Count)
            {
                JobRegistry.Append(job, "Scenario completed all steps.");
                Finish(job, "succeeded");
                return;
            }

            string stepJson = _state.Steps[_state.CurrentIndex];
            string doType;
            SimpleJson.TryGetString(stepJson, "do", out doType);

            switch (doType)
            {
                case "tool":              ExecuteToolStep(job, stepJson); break;
                case "wait_seconds":      HandleWaitSeconds(job, stepJson); break;
                case "wait_frames":       HandleWaitFrames(job, stepJson); break;
                case "wait_until_play":   HandleWaitCondition(job, EditorApplication.isPlaying, "in Play mode"); break;
                case "wait_until_edit":   HandleWaitCondition(job, !EditorApplication.isPlaying, "in Edit mode"); break;
                case "wait_until_compiled": HandleWaitCondition(job, !EditorApplication.isCompiling, "compilation finished"); break;
                case "wait_scene_loaded": HandleWaitScene(job, stepJson); break;
                default:
                    JobRegistry.Append(job, $"[step {_state.CurrentIndex}] unknown \"do\":\"{doType}\" — skipped.");
                    AdvanceSimple();
                    break;
            }
        }

        #endregion

        #region Step handlers

        private static void ExecuteToolStep(Job job, string stepJson)
        {
            int idx = _state.CurrentIndex;

            string toolName;
            SimpleJson.TryGetString(stepJson, "tool", out toolName);
            if (string.IsNullOrEmpty(toolName))
            {
                JobRegistry.Append(job, $"[step {idx}] tool step missing \"tool\" — skipped.");
                AdvanceSimple();
                return;
            }

            string input;
            if (!SimpleJson.TryGetObjectJson(stepJson, "input", out input) || string.IsNullOrEmpty(input))
                input = "{}";

            // Reload-safe: advance the queue and record the in-flight marker BEFORE dispatching, so a
            // tool that triggers a domain reload (editor_state play/stop, refresh) is never re-run.
            _state.CurrentIndex = idx + 1;
            _state.StepStarted = false;
            _state.InFlightToolIndex = idx;
            _state.InFlightToolName = toolName;
            Persist();

            string result;
            try
            {
                result = ToolRegistry.Dispatch(toolName, input);
            }
            catch (Exception ex)
            {
                result = "{\"error\":\"" + SimpleJson.EscapeString(ex.Message) + "\"}";
            }

            _state.InFlightToolIndex = -1;
            RecordStepResult(job, idx, toolName, result);
            Persist();
            // One tool step per tick; the next tick handles the next step (and the reload, if any).
        }

        private static void RecordStepResult(Job job, int stepIndex, string toolName, string result)
        {
            bool isImage;
            if (!string.IsNullOrEmpty(result) &&
                SimpleJson.TryGetBool(result, "__image", out isImage) && isImage)
            {
                string base64, media;
                SimpleJson.TryGetString(result, "base64", out base64);
                SimpleJson.TryGetString(result, "media_type", out media);

                // Keep only the latest image's data; this replaces any previously stored image.
                JobRegistry.SetLastImage(job, stepIndex, base64, media);
                JobRegistry.Append(job,
                    $"[step {stepIndex}] {toolName}: image captured ({(base64 != null ? base64.Length : 0)} b64 chars) — retained as latest image.");
                // In the result transcript, images are always noted, never inlined (base64 lives only
                // in the dedicated single-image slot).
                JobRegistry.AppendResult(job, $"[step {stepIndex}] {toolName}: [image omitted]\n");
                return;
            }

            string flat = Flatten(result);
            string shortLine = flat.Length > 400 ? flat.Substring(0, 400) + "…(truncated)" : flat;
            JobRegistry.Append(job, $"[step {stepIndex}] {toolName}: {shortLine}");
            JobRegistry.AppendResult(job, $"[step {stepIndex}] {toolName}: {result}\n");
        }

        private static void HandleWaitSeconds(Job job, string stepJson)
        {
            if (!_state.StepStarted)
            {
                double seconds = GetNumber(stepJson, "seconds", 0);
                _state.WaitDeadlineRealtime = EditorApplication.timeSinceStartup + seconds;
                _state.StepStarted = true;
                Persist();
            }

            if (EditorApplication.timeSinceStartup >= _state.WaitDeadlineRealtime)
            {
                JobRegistry.Append(job, $"[step {_state.CurrentIndex}] wait_seconds done.");
                AdvanceSimple();
            }
        }

        private static void HandleWaitFrames(Job job, string stepJson)
        {
            if (!_state.StepStarted)
            {
                int frames = (int)GetNumber(stepJson, "frames", 0);
                if (frames < 0) frames = 0;
                if (EditorApplication.isPlaying)
                    _state.WaitTargetFrame = Time.frameCount + frames;
                else
                    _state.WaitTicksRemaining = frames;
                _state.StepStarted = true;
                Persist();
            }

            bool done;
            if (EditorApplication.isPlaying)
            {
                done = Time.frameCount >= _state.WaitTargetFrame;
            }
            else
            {
                // Edit mode has no Time.frameCount progression while idle; count update ticks instead.
                if (_state.WaitTicksRemaining > 0) _state.WaitTicksRemaining--;
                done = _state.WaitTicksRemaining <= 0;
            }

            if (done)
            {
                JobRegistry.Append(job, $"[step {_state.CurrentIndex}] wait_frames done.");
                AdvanceSimple();
            }
        }

        private static void HandleWaitCondition(Job job, bool condition, string label)
        {
            if (condition)
            {
                JobRegistry.Append(job, $"[step {_state.CurrentIndex}] wait done ({label}).");
                AdvanceSimple();
            }
        }

        private static void HandleWaitScene(Job job, string stepJson)
        {
            if (!_state.StepStarted)
            {
                SimpleJson.TryGetString(stepJson, "scene", out _state.WaitSceneName);
                _state.StepStarted = true;
                Persist();
            }

            // ANY loaded scene counts — an additively loaded scene never becomes
            // the active scene, and waiting on it used to hang forever.
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene scene = SceneManager.GetSceneAt(i);
                if (!scene.isLoaded || scene.name != _state.WaitSceneName) continue;
                JobRegistry.Append(job, $"[step {_state.CurrentIndex}] scene '{_state.WaitSceneName}' loaded.");
                AdvanceSimple();
                return;
            }
        }

        #endregion

        #region Helpers

        private static void AdvanceSimple()
        {
            _state.CurrentIndex++;
            _state.StepStarted = false;
            _state.WaitTicksRemaining = 0;
            _state.InFlightToolIndex = -1;
            Persist();
        }

        private static void Finish(Job job, string status)
        {
            JobRegistry.SetStatus(job, status);
            ClearAndDetach();
        }

        private static void ClearAndDetach()
        {
            _state = null;
            SessionState.EraseString(SESSION_KEY);
            Detach();
        }

        private static void Persist()
        {
            if (_state == null) return;
            try { SessionState.SetString(SESSION_KEY, JsonUtility.ToJson(_state)); }
            catch (Exception ex) { Debug.LogWarning("[MCP for Unity] Could not persist scenario state: " + ex.Message); }
        }

        /// <summary>Reads a numeric field (int or fractional) as a double, with a fallback.</summary>
        private static double GetNumber(string json, string key, double fallback)
        {
            string raw;
            if (SimpleJson.TryGetRawValue(json, key, out raw) && !string.IsNullOrEmpty(raw))
            {
                double d;
                if (double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out d))
                    return d;
            }
            return fallback;
        }

        /// <summary>Collapses newlines/tabs to spaces so a multi-line result reads as one log line.</summary>
        private static string Flatten(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            return s.Replace("\r", " ").Replace("\n", " ").Replace("\t", " ");
        }

        #endregion
    }
}
