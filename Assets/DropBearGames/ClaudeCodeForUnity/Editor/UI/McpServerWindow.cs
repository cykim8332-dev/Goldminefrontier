// -----------------------------------------------------------------------------
// (c) Drop Bear Games 2026. All rights reserved.
// -----------------------------------------------------------------------------
using UnityEditor;
using UnityEngine;

namespace ClaudeCode.Unity.Editor
{
    /// <summary>
    /// Status panel for the Unity MCP server. Start/stop the server and copy the
    /// .mcp.json snippet (including the auth token) that an external MCP client uses.
    /// Open via  Window → MCP for Unity → MCP Server.
    /// </summary>
    public sealed class McpServerWindow : EditorWindow
    {
        #region Public

        [MenuItem("Window/MCP for Unity/MCP Server _&c", false, 1000)]
        public static void Open()
        {
            var w = GetWindow<McpServerWindow>("MCP for Unity");
            w.minSize = new Vector2(420, 360);
            w.Show();
        }

        #endregion

        #region Private

        private ClaudeCodeSettings _settings;

        private string BuildSnippet()
        {
            int port = UnityMcpServer.IsRunning ? UnityMcpServer.ActivePort : _settings.McpServerPort;

            string headers = _settings.RequireAuthToken
                ? $",\n      \"headers\": {{ \"Authorization\": \"Bearer {_settings.AuthToken}\" }}"
                : "";

            return
                "{\n" +
                "  \"mcpServers\": {\n" +
                "    \"unity\": {\n" +
                "      \"type\": \"http\",\n" +
                $"      \"url\": \"http://localhost:{port}/mcp\"{headers}\n" +
                "    }\n" +
                "  }\n" +
                "}";
        }

        #endregion

        #region Unity Messages

        private void OnEnable()
        {
            _settings = ClaudeCodeSettings.GetOrCreate();
            titleContent = new GUIContent("MCP for Unity",
                EditorGUIUtility.IconContent("d_UnityEditor.ConsoleWindow").image);
            UnityMcpServer.OnStatusChanged += Repaint;
        }

        private void OnDisable()
        {
            UnityMcpServer.OnStatusChanged -= Repaint;
        }

        private void OnGUI()
        {
            _settings = _settings ?? ClaudeCodeSettings.GetOrCreate();

            GUILayout.Space(8);
            EditorGUILayout.LabelField("MCP Server", EditorStyles.boldLabel);

            bool running = UnityMcpServer.IsRunning;
            int  port    = running ? UnityMcpServer.ActivePort : _settings.McpServerPort;

            EditorGUILayout.BeginHorizontal();
            Color prev = GUI.color;
            GUI.color = running ? new Color(0.4f, 0.9f, 0.4f) : new Color(0.7f, 0.7f, 0.7f);
            EditorGUILayout.LabelField(running ? $"● Running on port {port}" : "○ Stopped",
                EditorStyles.boldLabel, GUILayout.Width(200));
            GUI.color = prev;

            if (GUILayout.Button(running ? "Stop" : "Start", GUILayout.Width(70)))
                UnityMcpServer.Toggle();
            EditorGUILayout.EndHorizontal();

            if (running && port != _settings.McpServerPort)
            {
                EditorGUILayout.HelpBox(
                    $"Configured port {_settings.McpServerPort} was busy, so the server is on {port}. " +
                    $"Clients pinned to {_settings.McpServerPort} need the snippet below " +
                    "(or restart Unity to free the original port).",
                    MessageType.Warning);
            }

            GUILayout.Space(8);
            EditorGUILayout.LabelField("Add to ~/.claude.json or project .mcp.json:", EditorStyles.miniLabel);

            string snippet = BuildSnippet();
            EditorGUILayout.SelectableLabel(snippet, EditorStyles.textArea, GUILayout.Height(120));

            if (GUILayout.Button("Copy .mcp.json snippet"))
            {
                EditorGUIUtility.systemCopyBuffer = snippet;
                ShowNotification(new GUIContent("Copied to clipboard"));
            }

            GUILayout.Space(8);
            EditorGUILayout.LabelField("Authentication", EditorStyles.boldLabel);

            if (_settings.RequireAuthToken)
            {
                EditorGUILayout.HelpBox(
                    "Auth token required (recommended). The token above is stored per-user in " +
                    "UserSettings/McpForUnity (self-gitignored, never committed) and is stable " +
                    "across Editor restarts. Clients on the legacy SSE endpoint (/sse) use the " +
                    "same token.",
                    MessageType.None);

                if (GUILayout.Button("Regenerate Token"))
                {
                    if (EditorUtility.DisplayDialog("Regenerate auth token?",
                        "Existing client configs stop working until you paste the new snippet.",
                        "Regenerate", "Cancel"))
                    {
                        _settings.RegenerateAuthToken();
                        UnityMcpServer.RefreshAuthCache();
                        ShowNotification(new GUIContent("Token regenerated"));
                    }
                }
            }
            else
            {
                EditorGUILayout.HelpBox(
                    "Auth token disabled. Any local process can drive the Editor while the " +
                    "server runs. Re-enable it in Project Settings > MCP for Unity.",
                    MessageType.Warning);
            }

            GUILayout.Space(8);
            if (GUILayout.Button("Open Project Settings"))
                SettingsService.OpenProjectSettings("Project/MCP for Unity");
        }

        #endregion
    }
}
