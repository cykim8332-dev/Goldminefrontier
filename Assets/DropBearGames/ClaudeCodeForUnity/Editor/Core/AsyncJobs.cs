// -----------------------------------------------------------------------------
// (c) Drop Bear Games 2026. All rights reserved.
// -----------------------------------------------------------------------------
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace ClaudeCode.Unity.Editor
{
    /// <summary>
    /// One long-running asynchronous job (a scenario run or a test run). Serialized to
    /// SessionState via <see cref="JobRegistry"/> so it survives domain reloads (entering
    /// Play mode, recompiles) but is cleared on a full Editor restart — exactly the lifetime
    /// we want for "did the thing I kicked off finish?".
    /// </summary>
    [Serializable]
    internal sealed class Job
    {
        // Public fields, because JsonUtility only serializes public (or [SerializeField]) fields.
        public string Id;              // 8-char guid fragment
        public string Kind;            // "scenario" | "tests"
        public string Status;          // "running" | "succeeded" | "failed" | "interrupted"
        public long   CreatedUtcTicks; // DateTime.UtcNow.Ticks at creation
        public List<string> Log = new List<string>();
        public string Result = "";     // cumulative result payload (capped)

        // The base64 of the most recent image produced by this job (scenarios only). Only ONE
        // image is ever retained to bound memory; earlier images are dropped as new ones arrive.
        public string LastImageBase64;
        public string LastImageMediaType;
        public int    LastImageStep = -1;

        public DateTime CreatedUtc
        {
            get { return new DateTime(CreatedUtcTicks, DateTimeKind.Utc); }
        }
    }

    /// <summary>Serialization envelope for the whole job list (JsonUtility needs a root object).</summary>
    [Serializable]
    internal sealed class JobStore
    {
        public List<Job> jobs = new List<Job>();
    }

    /// <summary>
    /// In-memory + SessionState-backed registry of async jobs. Everything runs on the Unity main
    /// thread (tools execute on the main thread, EditorApplication.update / delayCall / test
    /// callbacks are all main-thread), so no locking is required.
    ///
    /// Reload survival &amp; the "interrupted" sweep:
    ///   * The whole list is (re)written to SessionState on every mutation, and rehydrated in the
    ///     [InitializeOnLoad] static constructor after every domain reload.
    ///   * After rehydration a job may still say "running" even though the code that was driving it
    ///     is gone (e.g. the Editor reloaded for a reason unrelated to a job we own). Owners
    ///     (ScenarioRunner, TestRunController) re-<see cref="Claim"/> their in-flight job id in their
    ///     own [InitializeOnLoad] constructors — which run synchronously during the same load, before
    ///     any delayCall. A single delayCall <see cref="SweepUnclaimed"/> then marks every still-running
    ///     but unclaimed job "interrupted".
    /// </summary>
    [InitializeOnLoad]
    internal static class JobRegistry
    {
        #region Constants / keys

        // SessionState key for the serialized job list. Bump the suffix if the shape ever changes.
        internal const string SESSION_KEY = "ClaudeCode.Jobs.v1";

        private const int MAX_JOBS         = 10;
        private const int MAX_LOG_LINES    = 200;
        private const int MAX_RESULT_CHARS = 256 * 1024;

        #endregion

        #region State

        private static List<Job> _jobs = new List<Job>();
        private static readonly HashSet<string> _claimed = new HashSet<string>(StringComparer.Ordinal);
        private static bool _swept;

        #endregion

        static JobRegistry()
        {
            Rehydrate();
            // Runs after ALL [InitializeOnLoad] constructors on this load, so any owner that intends
            // to resume its job has already Claim()ed it by the time we sweep.
            EditorApplication.delayCall += SweepUnclaimed;
        }

        #region Public API

        /// <summary>Creates a new "running" job, trims to the most recent MAX_JOBS, and persists.</summary>
        public static Job Create(string kind)
        {
            var job = new Job
            {
                Id = Guid.NewGuid().ToString("N").Substring(0, 8),
                Kind = kind,
                Status = "running",
                CreatedUtcTicks = DateTime.UtcNow.Ticks
            };

            _jobs.Add(job);
            while (_jobs.Count > MAX_JOBS)
                _jobs.RemoveAt(0);

            // A freshly created job is implicitly owned by its creator; claim it so a reload that
            // happens before the owner's next tick can't have the sweep interrupt it.
            _claimed.Add(job.Id);

            Persist();
            return job;
        }

        public static Job Get(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            for (int i = 0; i < _jobs.Count; i++)
                if (_jobs[i].Id == id) return _jobs[i];
            return null;
        }

        /// <summary>Snapshot of jobs, newest first, safe to enumerate without touching internal state.</summary>
        public static List<Job> RecentSnapshot()
        {
            var copy = new List<Job>(_jobs);
            copy.Reverse();
            return copy;
        }

        /// <summary>Appends a log line (trimming to the most recent MAX_LOG_LINES) and persists.</summary>
        public static void Append(Job job, string line)
        {
            if (job == null) return;
            if (job.Log == null) job.Log = new List<string>();
            job.Log.Add(line ?? "");
            while (job.Log.Count > MAX_LOG_LINES)
                job.Log.RemoveAt(0);
            Persist();
        }

        /// <summary>Appends text to the job's result payload, capping the total at ~256KB, then persists.</summary>
        public static void AppendResult(Job job, string text)
        {
            if (job == null || string.IsNullOrEmpty(text)) return;
            if (job.Result == null) job.Result = "";

            if (job.Result.Length >= MAX_RESULT_CHARS)
            {
                Persist();
                return;
            }

            int room = MAX_RESULT_CHARS - job.Result.Length;
            if (text.Length > room)
                job.Result += text.Substring(0, room) + "\n…[result truncated at 256KB]";
            else
                job.Result += text;

            Persist();
        }

        /// <summary>Replaces the whole result payload (capped) and persists.</summary>
        public static void SetResult(Job job, string text)
        {
            if (job == null) return;
            if (text == null) text = "";
            if (text.Length > MAX_RESULT_CHARS)
                text = text.Substring(0, MAX_RESULT_CHARS) + "\n…[result truncated at 256KB]";
            job.Result = text;
            Persist();
        }

        public static void SetStatus(Job job, string status)
        {
            if (job == null) return;
            job.Status = status;
            Persist();
        }

        /// <summary>
        /// Stores the latest image produced by a job, dropping any previously stored image so at most
        /// one base64 blob is ever held in memory / SessionState per job.
        /// </summary>
        public static void SetLastImage(Job job, int step, string base64, string mediaType)
        {
            if (job == null) return;
            job.LastImageStep = step;
            job.LastImageBase64 = base64;
            job.LastImageMediaType = string.IsNullOrEmpty(mediaType) ? "image/png" : mediaType;
            Persist();
        }

        /// <summary>
        /// Marks a job id as still-owned for this load, so <see cref="SweepUnclaimed"/> leaves it
        /// running. Owners call this from their own [InitializeOnLoad] constructor.
        /// </summary>
        public static void Claim(string id)
        {
            if (!string.IsNullOrEmpty(id)) _claimed.Add(id);
        }

        #endregion

        #region Private

        private static void Rehydrate()
        {
            _jobs = new List<Job>();
            string json = SessionState.GetString(SESSION_KEY, "");
            if (string.IsNullOrEmpty(json)) return;

            try
            {
                var store = JsonUtility.FromJson<JobStore>(json);
                if (store != null && store.jobs != null)
                    _jobs = store.jobs;
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[MCP for Unity] Could not rehydrate job list; starting empty. " + ex.Message);
                _jobs = new List<Job>();
            }

            // Defensive: JsonUtility leaves null collections as null if the field was absent.
            for (int i = 0; i < _jobs.Count; i++)
                if (_jobs[i] != null && _jobs[i].Log == null)
                    _jobs[i].Log = new List<string>();
        }

        private static void SweepUnclaimed()
        {
            if (_swept) return;
            _swept = true;

            bool changed = false;
            for (int i = 0; i < _jobs.Count; i++)
            {
                Job j = _jobs[i];
                if (j != null && j.Status == "running" && !_claimed.Contains(j.Id))
                {
                    j.Status = "interrupted";
                    if (j.Log == null) j.Log = new List<string>();
                    j.Log.Add("Job interrupted: the Editor reloaded and its owner did not resume it.");
                    changed = true;
                }
            }
            if (changed) Persist();
        }

        private static void Persist()
        {
            try
            {
                var store = new JobStore();
                store.jobs = _jobs;
                SessionState.SetString(SESSION_KEY, JsonUtility.ToJson(store));
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[MCP for Unity] Could not persist job list: " + ex.Message);
            }
        }

        #endregion
    }
}
