// -----------------------------------------------------------------------------
// (c) Drop Bear Games 2026. All rights reserved.
// -----------------------------------------------------------------------------
using System;
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace ClaudeCode.Unity.Editor
{
    /// <summary>
    /// Builds the player for the ACTIVE build target as a background job (kind
    /// "build"). BuildPipeline.BuildPlayer is synchronous and blocks the editor main
    /// thread for the whole build, so the job id is returned first and the build is
    /// scheduled via delayCall — the JSON-RPC response is flushed from a background
    /// thread before the main thread disappears into the build.
    /// </summary>
    internal sealed class BuildTool : IClaudeTool
    {
        public string Name => "build_player";
        public string Description =>
            "Build the player for the editor's ACTIVE build target (this tool never switches targets) " +
            "and return a job id immediately; poll job_status for the BuildReport summary. IMPORTANT: " +
            "the editor main thread blocks for the entire build, so job_status calls made while it runs " +
            "fail with the 10s 'main thread blocked' watchdog error — that is expected; poll every " +
            "30-60s until it answers. 'output_path' is project-relative (e.g. 'Builds/Win64/Game.exe') " +
            "and must be outside Assets/. 'scenes' defaults to the enabled Build Settings scene list. " +
            "Gated behind 'Allow build_player' (off by default).";

        public InputSchema Schema => new InputSchema
        {
            Properties = new Dictionary<string, PropertyDef>
            {
                { "output_path", PropertyDef.String(
                    "Project-relative build output path including the executable name where the target " +
                    "expects one, e.g. 'Builds/Win64/HoneyTycoon.exe'. Must be outside Assets/.") },
                { "development", PropertyDef.Bool("Development build (script debugging, profiler connection). Default false.") },
                { "scenes", new PropertyDef {
                    Type = "array",
                    Description = "Optional array of scene asset paths to build (e.g. 'Assets/Scenes/Main.unity'). " +
                                  "Default: the enabled scenes in Build Settings." } }
            },
            Required = new List<string> { "output_path" }
        };

        public string Execute(string inputJson)
        {
            var settings = ClaudeCodeSettings.GetOrCreate();
            if (!settings.AllowPlayerBuilds)
                throw new ToolExecutionException(
                    "build_player is disabled. Enable 'Allow build_player' in Project Settings > MCP for Unity " +
                    "(off by default — a build writes to disk and blocks the editor for minutes).");

            if (EditorApplication.isPlaying)
                throw new ToolExecutionException("Cannot build while in Play mode — exit Play mode first.");
            if (EditorApplication.isCompiling)
                throw new ToolExecutionException("Cannot build while scripts are compiling — retry once compilation finishes.");

            SimpleJson.TryGetString(inputJson, "output_path", out string outputPath);
            if (string.IsNullOrEmpty(outputPath))
                throw new ToolExecutionException("'output_path' is required.");
            ProjectPaths.ResolveAndContain(outputPath); // throws on rooted paths / escapes
            if (ProjectPaths.IsUnderAssets(outputPath))
                throw new ToolExecutionException(
                    "'output_path' must be OUTSIDE Assets/ — build output in the asset database triggers " +
                    "an import of the entire build. Use something like 'Builds/<target>/<name>'.");

            SimpleJson.TryGetBool(inputJson, "development", out bool development);
            string[] scenes = ResolveScenes(inputJson);

            BuildTarget target = EditorUserBuildSettings.activeBuildTarget;
            Job job = JobRegistry.Create("build");
            JobRegistry.Append(job,
                $"Build queued: target {target}, output '{outputPath}', development={development}, " +
                $"{scenes.Length} scene(s).");

            // delayCall so this response is flushed (from a background thread) before
            // the main thread blocks inside BuildPlayer.
            EditorApplication.delayCall += () => RunBuild(job.Id, scenes, outputPath, target, development);

            return $"Started build job {job.Id} for {target}. The editor main thread blocks for the entire " +
                   "build; job_status calls made while it runs will fail with the 10s 'main thread blocked' " +
                   "watchdog error — this is expected. Poll every 30-60s until it answers.";
        }

        #region Private Methods

        private static string[] ResolveScenes(string inputJson)
        {
            if (SimpleJson.TryGetArrayJson(inputJson, "scenes", out string scenesArray))
            {
                List<string> elements = SimpleJson.SplitTopLevelArrayElements(scenesArray);
                var scenes = new List<string>(elements.Count);
                foreach (string element in elements)
                {
                    if (!SimpleJson.TryParseStringElement(element, out string path) || string.IsNullOrEmpty(path))
                        throw new ToolExecutionException($"'scenes' entry is not a string: {element}");
                    if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) == null)
                        throw new ToolExecutionException($"Scene not found: '{path}'");
                    scenes.Add(path);
                }
                if (scenes.Count == 0)
                    throw new ToolExecutionException("'scenes' must contain at least one scene (or omit it to use Build Settings).");
                return scenes.ToArray();
            }

            var enabled = new List<string>();
            foreach (var scene in EditorBuildSettings.scenes)
                if (scene.enabled) enabled.Add(scene.path);
            if (enabled.Count == 0)
                throw new ToolExecutionException(
                    "No enabled scenes in Build Settings and no 'scenes' given — nothing to build.");
            return enabled.ToArray();
        }

        private static void RunBuild(string jobId, string[] scenes, string outputPath, BuildTarget target, bool development)
        {
            Job job = JobRegistry.Get(jobId);
            if (job == null) return;

            try
            {
                JobRegistry.Append(job, "Build starting (main thread blocks until it finishes).");

                var options = new BuildPlayerOptions
                {
                    scenes = scenes,
                    locationPathName = outputPath,
                    target = target,
                    targetGroup = BuildPipeline.GetBuildTargetGroup(target),
                    options = development ? BuildOptions.Development : BuildOptions.None
                };

                BuildReport report = BuildPipeline.BuildPlayer(options);
                BuildSummary summary = report.summary;

                var sb = new StringBuilder();
                sb.AppendLine($"Result: {summary.result}");
                sb.AppendLine($"Output: {summary.outputPath}");
                sb.AppendLine($"Total time: {summary.totalTime.TotalSeconds:F0}s");
                sb.AppendLine($"Total size: {summary.totalSize / (1024.0 * 1024.0):F1} MB");
                sb.AppendLine($"Errors: {summary.totalErrors}, warnings: {summary.totalWarnings}");
                AppendFirstErrors(sb, report);

                JobRegistry.SetResult(job, sb.ToString());
                JobRegistry.SetStatus(job, summary.result == BuildResult.Succeeded ? "succeeded" : "failed");
            }
            catch (Exception ex)
            {
                JobRegistry.Append(job, $"Build threw: {ex.Message}");
                JobRegistry.SetStatus(job, "failed");
            }
        }

        private static void AppendFirstErrors(StringBuilder sb, BuildReport report)
        {
            const int MAX_ERRORS = 10;
            int shown = 0;
            foreach (var step in report.steps)
            {
                foreach (var message in step.messages)
                {
                    if (message.type != LogType.Error && message.type != LogType.Exception) continue;
                    if (shown++ >= MAX_ERRORS)
                    {
                        sb.AppendLine($"... more errors omitted (first {MAX_ERRORS} shown).");
                        return;
                    }
                    sb.AppendLine($"ERROR [{step.name}]: {message.content}");
                }
            }
        }

        #endregion
    }
}
