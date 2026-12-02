// -----------------------------------------------------------------------------
// (c) Drop Bear Games 2026. All rights reserved.
// -----------------------------------------------------------------------------
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace ClaudeCode.Unity.Editor
{
    internal static class ClaudeCodeSettingsProvider
    {
        private static ClaudeCodeSettings _settings;

        [SettingsProvider]
        public static SettingsProvider CreateProvider()
        {
            return new SettingsProvider("Project/MCP for Unity", SettingsScope.Project)
            {
                label    = "MCP for Unity",
                guiHandler = _ => DrawGUI(),
                keywords = new HashSet<string>(new[] { "MCP", "Claude", "Anthropic", "Remote Control" })
            };
        }

        private static void DrawGUI()
        {
            _settings = _settings ?? ClaudeCodeSettings.GetOrCreate();

            GUILayout.Space(8);
            EditorGUILayout.LabelField("MCP for Unity Server", EditorStyles.boldLabel);
            GUILayout.Space(4);

            EditorGUILayout.HelpBox(
                "Exposes Unity's Editor tools to an external MCP client (such as Claude Code) over MCP.\n" +
                "Copy the ready-made config snippet (including the auth token) from " +
                "Window > MCP for Unity > MCP Server.\n\n" +
                "The port is stored in the committed settings asset and shared with the team. " +
                "Everything below it is per-user (EditorPrefs), so your toggles and token never " +
                "apply to teammates or end up in version control.",
                MessageType.None);

            int newPort = EditorGUILayout.IntField("Server Port", _settings.McpServerPort, GUILayout.Width(280));
            if (newPort != _settings.McpServerPort)
            {
                // Valid non-privileged TCP range. Clamp rather than silently ignore so the field
                // never shows an unpersisted value.
                _settings.McpServerPort = Mathf.Clamp(newPort, 1025, 65535);
                EditorUtility.SetDirty(_settings);
            }

            bool newAutoStart = EditorGUILayout.Toggle("Auto-Start on Editor Open", _settings.McpServerAutoStart);
            if (newAutoStart != _settings.McpServerAutoStart)
                _settings.McpServerAutoStart = newAutoStart;

            bool newReloadAfterBoot = EditorGUILayout.Toggle(
                new GUIContent("Return to Port After Boot",
                    "On by default. The editor's first domain serves on a spare port at the top of " +
                    "the range (its port is lost at the first reload). This requests one domain " +
                    "reload a moment after startup so the server moves to the configured port."),
                _settings.ReloadAfterBootBind);
            if (newReloadAfterBoot != _settings.ReloadAfterBootBind)
                _settings.ReloadAfterBootBind = newReloadAfterBoot;

            bool newRequireAuth = EditorGUILayout.Toggle(
                new GUIContent("Require Auth Token",
                    "On by default. Requests must carry the bearer token shown in the MCP Server " +
                    "window; without it, any local process could drive the Editor."),
                _settings.RequireAuthToken);
            if (newRequireAuth != _settings.RequireAuthToken)
            {
                _settings.RequireAuthToken = newRequireAuth;
                UnityMcpServer.RefreshAuthCache();
            }

            bool newAllowMenu = EditorGUILayout.Toggle(
                new GUIContent("Allow execute_menu_item",
                    "Off by default. Menu items are not sandboxed and can be destructive."),
                _settings.AllowMenuItemExecution);
            if (newAllowMenu != _settings.AllowMenuItemExecution)
                _settings.AllowMenuItemExecution = newAllowMenu;

            bool newAllowSettings = EditorGUILayout.Toggle(
                new GUIContent("Allow project_settings edits",
                    "Off by default. Lets the project_settings tool write Player settings, " +
                    "tags/layers and the build scene list. Reads are always allowed."),
                _settings.AllowProjectSettingsEdit);
            if (newAllowSettings != _settings.AllowProjectSettingsEdit)
                _settings.AllowProjectSettingsEdit = newAllowSettings;

            bool newAllowAutomation = EditorGUILayout.Toggle(
                new GUIContent("Allow play-mode automation",
                    "Off by default. Enables invoke_method, ui_click, run_scenario and run_tests. " +
                    "These can invoke arbitrary project code and drive Play mode."),
                _settings.AllowPlayModeAutomation);
            if (newAllowAutomation != _settings.AllowPlayModeAutomation)
                _settings.AllowPlayModeAutomation = newAllowAutomation;

            bool newAllowUndoRedo = EditorGUILayout.Toggle(
                new GUIContent("Allow undo/redo control",
                    "Off by default. Lets undo_action perform undo/redo steps, which rewind " +
                    "your edits just as readily as tool edits. Reading the history is always allowed."),
                _settings.AllowUndoRedo);
            if (newAllowUndoRedo != _settings.AllowUndoRedo)
                _settings.AllowUndoRedo = newAllowUndoRedo;

            bool newAllowBuilds = EditorGUILayout.Toggle(
                new GUIContent("Allow build_player",
                    "Off by default. Lets build_player build the active target, which writes to " +
                    "disk and blocks the editor main thread for the duration of the build."),
                _settings.AllowPlayerBuilds);
            if (newAllowBuilds != _settings.AllowPlayerBuilds)
                _settings.AllowPlayerBuilds = newAllowBuilds;

            bool newAllowDeletion = EditorGUILayout.Toggle(
                new GUIContent("Allow asset deletion",
                    "Off by default. Lets asset_action 'delete' move assets/folders to the OS " +
                    "trash (recoverable), but deleting shared assets breaks references project-wide."),
                _settings.AllowAssetDeletion);
            if (newAllowDeletion != _settings.AllowAssetDeletion)
                _settings.AllowAssetDeletion = newAllowDeletion;

            bool newEventWaits = EditorGUILayout.Toggle(
                new GUIContent("Event waits (experimental)",
                    "On by default. Lets a client park a wait_for_event request until Play mode " +
                    "starts or stops, so the connected agent is told the moment you press Play. " +
                    "Read-only; turn it off if parked connections cause any trouble."),
                _settings.EnableEventWaits);
            if (newEventWaits != _settings.EnableEventWaits)
            {
                _settings.EnableEventWaits = newEventWaits;
                // The long-poll path runs on background threads and reads a mirror.
                UnityMcpServer.RefreshAuthCache();
            }

            EditorGUILayout.BeginHorizontal();
            if (UnityMcpServer.IsRunning)
            {
                EditorGUILayout.HelpBox($"● Server running on port {UnityMcpServer.ActivePort}", MessageType.None);
                if (GUILayout.Button("Stop", GUILayout.Width(60))) UnityMcpServer.Stop();
            }
            else
            {
                EditorGUILayout.HelpBox("○ Server stopped", MessageType.None);
                if (GUILayout.Button("Start", GUILayout.Width(60))) UnityMcpServer.Start();
            }
            EditorGUILayout.EndHorizontal();

            GUILayout.Space(12);

            if (GUILayout.Button("Open MCP Server Window"))
                McpServerWindow.Open();
        }
    }
}
