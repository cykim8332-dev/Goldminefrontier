// -----------------------------------------------------------------------------
// (c) Drop Bear Games 2026. All rights reserved.
// -----------------------------------------------------------------------------
using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;

namespace ClaudeCode.Unity.Editor
{
    /// <summary>
    /// Query and control editor state: play mode (enter/exit/pause/step), compile status,
    /// and asset refresh. Lets an MCP client run the game to test changes and detect when
    /// a recompile has finished.
    /// </summary>
    internal sealed class EditorStateTool : IClaudeTool
    {
        public string Name => "editor_state";

        public string Description =>
            "Query or control Unity editor state: get play/pause/compile status, enter or exit " +
            "Play mode, pause/step, or refresh the AssetDatabase to pick up externally-edited files. " +
            "Poll 'get' until isCompiling is false after a refresh/script edit. The 'get' overview also " +
            "reports domainReloads (this session), lastCompile (succeeded|failed + time + error count, " +
            "which survives the reload a successful compile triggers), and userActiveSecondsAgo (how " +
            "long since a human touched the editor — use it to tell whether you are sharing the editor " +
            "with a person). Use action='compile_status' for the full last-compile detail including the " +
            "recorded error lines. " +
            "NOTE: entering/exiting Play mode and recompiles trigger a domain reload — the MCP server " +
            "restarts and the client must reconnect (same port).";

        public InputSchema Schema => new InputSchema
        {
            Properties = new Dictionary<string, PropertyDef>
            {
                { "action", PropertyDef.StringEnum(
                    "Action to perform.",
                    "get", "play", "stop", "pause", "unpause", "step", "refresh", "compile_status") }
            },
            Required = new List<string> { "action" }
        };

        public string Execute(string inputJson)
        {
            SimpleJson.TryGetString(inputJson, "action", out string action);

            switch (action)
            {
                case "get":
                    return GetState();
                case "compile_status":
                    return CompileStatusTracker.FormatDetail();
                case "play":
                    if (EditorApplication.isPlaying) return "Already in Play mode.";
                    if (EditorApplication.isCompiling) return "Cannot enter Play mode while compiling. Poll 'get' until isCompiling is false.";
                    EditorApplication.isPlaying = true;
                    return "Entering Play mode (domain reload follows — reconnect the MCP client if the connection drops).";
                case "stop":
                    if (!EditorApplication.isPlaying) return "Not in Play mode.";
                    EditorApplication.isPlaying = false;
                    return "Exiting Play mode (domain reload follows — reconnect the MCP client if the connection drops).";
                case "pause":
                    EditorApplication.isPaused = true;
                    return $"Paused (isPlaying={EditorApplication.isPlaying}).";
                case "unpause":
                    EditorApplication.isPaused = false;
                    return "Unpaused.";
                case "step":
                    EditorApplication.Step();
                    return "Stepped one frame.";
                case "refresh":
                    AssetDatabase.Refresh();
                    return "AssetDatabase.Refresh() requested. If scripts changed, a recompile + domain reload follows; " +
                           "poll 'get' until isCompiling is false, then check read_console for compile errors.";
                default:
                    throw new ToolExecutionException($"Unknown action '{action}'. Use: get, play, stop, pause, unpause, step, refresh, compile_status");
            }
        }

        private static string GetState()
        {
            var sb = new System.Text.StringBuilder();
            sb.AppendLine($"isPlaying: {EditorApplication.isPlaying}");
            sb.AppendLine($"isPaused: {EditorApplication.isPaused}");
            sb.AppendLine($"isCompiling: {EditorApplication.isCompiling}");
            sb.AppendLine($"isUpdating (asset import): {EditorApplication.isUpdating}");
            sb.AppendLine($"timeSinceStartup: {EditorApplication.timeSinceStartup:F0}s");
            sb.AppendLine($"domainReloads: {CompileStatusTracker.DomainReloadCount} (this editor session)");
            sb.AppendLine($"lastCompile: {CompileStatusTracker.FormatSummary()}");
            sb.AppendLine($"userActiveSecondsAgo: {UserActivityMonitor.FormatSecondsAgo()}");

            int errors, warnings, logs;
            if (TryGetConsoleCounts(out errors, out warnings, out logs))
                sb.AppendLine($"console: {errors} error(s), {warnings} warning(s), {logs} log(s) " +
                              "(use read_console for details)");
            return sb.ToString().TrimEnd();
        }

        /// <summary>Console totals via the internal LogEntries API (same source as read_console).</summary>
        private static bool TryGetConsoleCounts(out int errors, out int warnings, out int logs)
        {
            errors = 0; warnings = 0; logs = 0;
            try
            {
                Type logEntries = typeof(EditorApplication).Assembly.GetType("UnityEditor.LogEntries");
                MethodInfo getCounts = logEntries != null
                    ? logEntries.GetMethod("GetCountsByType", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static)
                    : null;
                if (getCounts == null) return false;

                object[] args = { errors, warnings, logs };
                getCounts.Invoke(null, args);
                errors   = (int)args[0];
                warnings = (int)args[1];
                logs     = (int)args[2];
                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }
    }
}
