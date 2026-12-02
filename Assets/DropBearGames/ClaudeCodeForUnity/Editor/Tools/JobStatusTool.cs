// -----------------------------------------------------------------------------
// (c) Drop Bear Games 2026. All rights reserved.
// -----------------------------------------------------------------------------
using System;
using System.Collections.Generic;
using System.Text;

namespace ClaudeCode.Unity.Editor
{
    /// <summary>
    /// Reports on the asynchronous jobs started by run_scenario, run_tests,
    /// profiler_capture and build_player. Read-only, so it is NOT gated — you always
    /// need a way to see whether a job you kicked off finished, even after the domain
    /// reloads that Play mode / recompiles cause.
    /// </summary>
    internal sealed class JobStatusTool : IClaudeTool
    {
        public string Name => "job_status";

        public string Description =>
            "Poll the status of asynchronous jobs started by run_scenario, run_tests, profiler_capture " +
            "or build_player. " +
            "With no 'id', lists the recent jobs (id, kind, status, age). " +
            "With an 'id', returns that job's status, full log, and result payload. " +
            "Jobs survive domain reloads (entering Play mode, recompiles); a job left 'running' by a " +
            "reload whose owner did not resume becomes 'interrupted'. " +
            "If a scenario captured a screenshot, pass include_image=true with the id to view the latest one.";

        public InputSchema Schema => new InputSchema
        {
            Properties = new Dictionary<string, PropertyDef>
            {
                { "id", PropertyDef.String("Job id to inspect (8-char). Omit to list recent jobs.") },
                { "include_image", PropertyDef.Bool(
                    "If true and the job captured an image, return the latest image instead of text. Default false.") }
            },
            Required = new List<string>()
        };

        public string Execute(string inputJson)
        {
            string id;
            bool hasId = SimpleJson.TryGetString(inputJson, "id", out id) && !string.IsNullOrEmpty(id);

            if (!hasId)
                return ListRecent();

            Job job = JobRegistry.Get(id);
            if (job == null)
                throw new ToolExecutionException(
                    $"No job with id '{id}'. Call job_status with no id to list recent jobs (only the 10 most recent are kept, and all are cleared on Editor restart).");

            bool includeImage;
            SimpleJson.TryGetBool(inputJson, "include_image", out includeImage);
            if (includeImage && !string.IsNullOrEmpty(job.LastImageBase64))
            {
                // Same sentinel take_screenshot uses; UnityMcpServer renders it as an image block.
                string media = string.IsNullOrEmpty(job.LastImageMediaType) ? "image/png" : job.LastImageMediaType;
                return "{\"__image\":true,\"base64\":\"" + job.LastImageBase64 +
                       "\",\"media_type\":\"" + media + "\"}";
            }

            return DescribeJob(job);
        }

        private static string ListRecent()
        {
            List<Job> jobs = JobRegistry.RecentSnapshot();
            if (jobs.Count == 0)
                return "No jobs yet. Start one with run_scenario or run_tests, then poll job_status.";

            var sb = new StringBuilder();
            sb.AppendLine($"Recent jobs ({jobs.Count}, newest first):");
            DateTime now = DateTime.UtcNow;
            foreach (Job j in jobs)
            {
                sb.AppendLine($"  {j.Id}  {Pad(j.Kind, 8)}  {Pad(j.Status, 12)}  age {FormatAge(now - j.CreatedUtc)}");
            }
            sb.Append("Call job_status with an id for the full log and result.");
            return sb.ToString();
        }

        private static string DescribeJob(Job job)
        {
            var sb = new StringBuilder();
            sb.AppendLine($"id: {job.Id}");
            sb.AppendLine($"kind: {job.Kind}");
            sb.AppendLine($"status: {job.Status}");
            sb.AppendLine($"created: {job.CreatedUtc:u}");
            sb.AppendLine($"age: {FormatAge(DateTime.UtcNow - job.CreatedUtc)}");

            if (job.LastImageStep >= 0 && !string.IsNullOrEmpty(job.LastImageBase64))
                sb.AppendLine($"image: latest capture is from step {job.LastImageStep} " +
                              "— call job_status again with include_image=true to view it.");

            sb.AppendLine();
            sb.AppendLine("log:");
            if (job.Log != null && job.Log.Count > 0)
            {
                foreach (string line in job.Log)
                    sb.AppendLine("  " + line);
            }
            else
            {
                sb.AppendLine("  (empty)");
            }

            sb.AppendLine();
            sb.AppendLine("result:");
            sb.Append(string.IsNullOrEmpty(job.Result) ? "  (none yet)" : job.Result);
            return sb.ToString();
        }

        private static string Pad(string s, int width)
        {
            if (s == null) s = "";
            return s.Length >= width ? s : s + new string(' ', width - s.Length);
        }

        private static string FormatAge(TimeSpan t)
        {
            if (t.Ticks < 0) t = TimeSpan.Zero;
            if (t.TotalSeconds < 60) return $"{(int)t.TotalSeconds}s";
            if (t.TotalMinutes < 60) return $"{(int)t.TotalMinutes}m{t.Seconds}s";
            return $"{(int)t.TotalHours}h{t.Minutes}m";
        }
    }
}
