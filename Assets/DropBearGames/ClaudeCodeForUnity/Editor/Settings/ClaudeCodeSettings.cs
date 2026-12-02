// -----------------------------------------------------------------------------
// (c) Drop Bear Games 2026. All rights reserved.
// -----------------------------------------------------------------------------
using UnityEditor;
using UnityEngine;

namespace ClaudeCode.Unity.Editor
{
    /// <summary>
    /// Persistent settings for the MCP for Unity plugin (MCP-server-only build).
    ///
    /// Storage is split deliberately:
    /// - The PORT lives in this ScriptableObject, committed with the project, so the whole
    ///   team and the project's .mcp.json agree on where the server is.
    /// - The SECURITY-RELEVANT settings (auto-start and the permission gates) live in
    ///   per-user EditorPrefs, keyed by project. One developer enabling menu-item
    ///   execution must not silently enable it for everyone who pulls the repo.
    /// - The AUTH TOKEN lives in UserSettings/McpForUnity/auth-token.txt, a per-user,
    ///   self-gitignored folder, so it survives Editor restarts deterministically and
    ///   can never be committed (see <see cref="AuthToken"/>).
    ///
    /// All EditorPrefs-backed properties are main-thread-only (EditorPrefs is not
    /// thread-safe); UnityMcpServer mirrors what its background threads need.
    /// </summary>
    [CreateAssetMenu(menuName = "MCP for Unity/Settings", fileName = "ClaudeCodeSettings")]
    public sealed class ClaudeCodeSettings : ScriptableObject
    {
        #region Public

        // Legacy fixed location, used only as a last-resort fallback. The real path is derived
        // from where this script actually lives (ResolveAssetPath), so the package works no matter
        // how it is rooted in a project (e.g. Assets/ClaudeCodeForUnity vs
        // Assets/DropBearGames/ClaudeCodeForUnity).
        public const string ASSET_PATH = "Assets/ClaudeCodeForUnity/Editor/Settings/ClaudeCodeSettings.asset";

        [Tooltip("Port for the built-in MCP server (remote control). Default: 7432. " +
                 "Committed with the project so the team shares one endpoint.")]
        public int McpServerPort = 7432;

        /// <summary>Start the MCP server automatically when the Unity Editor opens. Per-user.</summary>
        public bool McpServerAutoStart
        {
            get => EditorPrefs.GetBool(Key("AutoStart"), false);
            set => EditorPrefs.SetBool(Key("AutoStart"), value);
        }

        /// <summary>
        /// After the session's first domain binds its sacrificial port, request one domain
        /// reload so the server returns to McpServerPort without a Play/Stop round trip.
        /// On by default. Per-user.
        /// </summary>
        public bool ReloadAfterBootBind
        {
            get => EditorPrefs.GetBool(Key("ReloadAfterBoot"), true);
            set => EditorPrefs.SetBool(Key("ReloadAfterBoot"), value);
        }

        /// <summary>
        /// Allow the execute_menu_item tool to run. Off by default — menu items can be
        /// destructive (build, delete, quit) and are not sandboxed. Per-user.
        /// </summary>
        public bool AllowMenuItemExecution
        {
            get => EditorPrefs.GetBool(Key("AllowMenuItems"), false);
            set => EditorPrefs.SetBool(Key("AllowMenuItems"), value);
        }

        /// <summary>
        /// Allow the project_settings tool to WRITE project settings (Player settings,
        /// tags/layers, build scene list). Reads are always allowed. Off by default. Per-user.
        /// </summary>
        public bool AllowProjectSettingsEdit
        {
            get => EditorPrefs.GetBool(Key("AllowSettingsEdit"), false);
            set => EditorPrefs.SetBool(Key("AllowSettingsEdit"), value);
        }

        /// <summary>
        /// Allow the play-mode automation tools to run: invoke_method, ui_click,
        /// run_scenario and run_tests. Off by default — these can invoke arbitrary
        /// project code, click arbitrary UI and drive Play mode. Per-user.
        /// </summary>
        public bool AllowPlayModeAutomation
        {
            get => EditorPrefs.GetBool(Key("AllowPlayModeAutomation"), false);
            set => EditorPrefs.SetBool(Key("AllowPlayModeAutomation"), value);
        }

        /// <summary>
        /// Allow undo_action's perform_undo/perform_redo. Off by default — the undo
        /// stack rewinds the user's own edits just as readily as tool edits. The
        /// read-only 'history' action is always allowed. Per-user.
        /// </summary>
        public bool AllowUndoRedo
        {
            get => EditorPrefs.GetBool(Key("AllowUndoRedo"), false);
            set => EditorPrefs.SetBool(Key("AllowUndoRedo"), value);
        }

        /// <summary>
        /// Allow the build_player tool to run. Off by default — a player build writes
        /// to disk and blocks the editor main thread for minutes. Per-user.
        /// </summary>
        public bool AllowPlayerBuilds
        {
            get => EditorPrefs.GetBool(Key("AllowPlayerBuilds"), false);
            set => EditorPrefs.SetBool(Key("AllowPlayerBuilds"), value);
        }

        /// <summary>
        /// Allow asset_action's 'delete' to move assets/folders to the OS trash.
        /// Off by default — recoverable via the Recycle Bin, but deleting a shared
        /// asset breaks references project-wide. Per-user.
        /// </summary>
        public bool AllowAssetDeletion
        {
            get => EditorPrefs.GetBool(Key("AllowAssetDeletion"), false);
            set => EditorPrefs.SetBool(Key("AllowAssetDeletion"), value);
        }

        /// <summary>
        /// EXPERIMENTAL. Allow the wait_for_event long-poll (a client can park a
        /// request until Play mode starts/stops and be woken by the answer).
        /// On by default — it is read-only and holds no editor resources beyond
        /// one idle connection per waiter. Per-user.
        /// </summary>
        public bool EnableEventWaits
        {
            get => EditorPrefs.GetBool(Key("EnableEventWaits"), true);
            set => EditorPrefs.SetBool(Key("EnableEventWaits"), value);
        }

        /// <summary>
        /// Require the auth token on every request. On by default so an arbitrary local
        /// process can't drive the Editor just because the server is running. Per-user.
        /// </summary>
        public bool RequireAuthToken
        {
            get => EditorPrefs.GetBool(Key("RequireAuth"), true);
            set => EditorPrefs.SetBool(Key("RequireAuth"), value);
        }

        /// <summary>
        /// The bearer token MCP clients must present. Generated on first access, stable
        /// across Editor restarts so a configured .mcp.json keeps working. Stored in
        /// UserSettings/McpForUnity/auth-token.txt (the folder self-gitignores, so the
        /// token can never be committed even in repos that don't ignore UserSettings/).
        /// The pre-1.2.3 EditorPrefs entry, keyed by productGUID, could silently mint a
        /// fresh token whenever the key changed between sessions; it is migrated on
        /// first read and kept in sync as a fallback.
        /// </summary>
        public string AuthToken
        {
            get
            {
                if (string.IsNullOrEmpty(_cachedAuthToken))
                    _cachedAuthToken = LoadOrCreateAuthToken();
                return _cachedAuthToken;
            }
        }

        /// <summary>
        /// Per-user, per-project folder for the plugin's runtime files (auth token,
        /// server status): UserSettings/McpForUnity under the project root. Created on
        /// first access with a ".gitignore: *" so nothing in it can be committed.
        /// Application.dataPath is main-thread-only, so the FIRST call must happen on
        /// the main thread; the cached value is then safe from any thread.
        /// </summary>
        public static string RuntimeDir
        {
            get
            {
                if (_runtimeDir != null) return _runtimeDir;

                string projectRoot = System.IO.Path.GetDirectoryName(Application.dataPath);
                string dir = System.IO.Path.Combine(projectRoot, "UserSettings", "McpForUnity");
                System.IO.Directory.CreateDirectory(dir);

                string gitignore = System.IO.Path.Combine(dir, ".gitignore");
                if (!System.IO.File.Exists(gitignore))
                    System.IO.File.WriteAllText(gitignore, "*\n");

                _runtimeDir = dir;
                return _runtimeDir;
            }
        }

        #endregion

        #region Public Methods

        /// <summary>Invalidates the current auth token and generates a new one.</summary>
        public string RegenerateAuthToken()
        {
            string token = System.Guid.NewGuid().ToString("N");
            SaveAuthToken(token);
            _cachedAuthToken = token;
            return token;
        }

        public static ClaudeCodeSettings GetOrCreate()
        {
            // Prefer an existing asset wherever it already lives in the project (avoids creating a
            // duplicate when the package is rooted somewhere other than the legacy path).
            foreach (string guid in AssetDatabase.FindAssets("t:ClaudeCodeSettings"))
            {
                var existing = AssetDatabase.LoadAssetAtPath<ClaudeCodeSettings>(
                    AssetDatabase.GUIDToAssetPath(guid));
                if (existing != null) return existing;
            }

            // None yet — create it next to this script (…/Editor/Settings/), wherever that is.
            string assetPath = ResolveAssetPath();
            var settings = CreateInstance<ClaudeCodeSettings>();
            EnsureFolder(System.IO.Path.GetDirectoryName(assetPath).Replace('\\', '/'));
            AssetDatabase.CreateAsset(settings, assetPath);
            AssetDatabase.SaveAssets();
            return settings;
        }

        #endregion

        #region Private

        private static string _runtimeDir;
        private string _cachedAuthToken;

        #endregion

        #region Private Methods

        /// <summary>
        /// EditorPrefs are machine-global; scope our keys by the project's stable GUID so two
        /// projects on the same machine keep independent toggles and tokens.
        /// </summary>
        private static string Key(string name) =>
            $"DropBearGames.McpForUnity.{PlayerSettings.productGUID:N}.{name}";

        private string LoadOrCreateAuthToken()
        {
            try
            {
                string file = System.IO.Path.Combine(RuntimeDir, "auth-token.txt");
                if (System.IO.File.Exists(file))
                {
                    string existing = System.IO.File.ReadAllText(file).Trim();
                    if (!string.IsNullOrEmpty(existing)) return existing;
                }

                // No file yet: migrate a token from the legacy EditorPrefs store so
                // already-configured .mcp.json files keep working, else mint a new one.
                string token = EditorPrefs.GetString(Key("AuthToken"), "");
                if (string.IsNullOrEmpty(token))
                    token = System.Guid.NewGuid().ToString("N");
                SaveAuthToken(token);
                return token;
            }
            catch (System.Exception)
            {
                // File store unavailable — fall back to the legacy EditorPrefs behaviour.
                string token = EditorPrefs.GetString(Key("AuthToken"), "");
                if (string.IsNullOrEmpty(token))
                {
                    token = System.Guid.NewGuid().ToString("N");
                    EditorPrefs.SetString(Key("AuthToken"), token);
                }
                return token;
            }
        }

        private void SaveAuthToken(string token)
        {
            try
            {
                System.IO.File.WriteAllText(
                    System.IO.Path.Combine(RuntimeDir, "auth-token.txt"), token);
            }
            catch (System.Exception) { }
            EditorPrefs.SetString(Key("AuthToken"), token); // keep the legacy store in sync
        }

        /// <summary>
        /// Asset destination for a first-time create: the folder this very script sits in, so the
        /// .asset always lands inside the package's Editor/Settings folder regardless of where the
        /// package is rooted. Falls back to <see cref="ASSET_PATH"/> if the script can't be located.
        /// </summary>
        private static string ResolveAssetPath()
        {
            foreach (string guid in AssetDatabase.FindAssets("ClaudeCodeSettings t:MonoScript"))
            {
                string scriptPath = AssetDatabase.GUIDToAssetPath(guid);
                if (scriptPath.EndsWith("/ClaudeCodeSettings.cs", System.StringComparison.Ordinal))
                    return System.IO.Path.GetDirectoryName(scriptPath).Replace('\\', '/')
                           + "/ClaudeCodeSettings.asset";
            }
            return ASSET_PATH;
        }

        /// <summary>Recursively creates every missing folder level under Assets/.</summary>
        private static void EnsureFolder(string folder)
        {
            if (string.IsNullOrEmpty(folder) || AssetDatabase.IsValidFolder(folder)) return;
            string parent = System.IO.Path.GetDirectoryName(folder).Replace('\\', '/');
            string leaf   = System.IO.Path.GetFileName(folder);
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, leaf);
        }

        #endregion
    }
}
