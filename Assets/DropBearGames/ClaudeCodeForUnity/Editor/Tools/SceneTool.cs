// -----------------------------------------------------------------------------
// (c) Drop Bear Games 2026. All rights reserved.
// -----------------------------------------------------------------------------
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ClaudeCode.Unity.Editor
{
    internal sealed class SceneTool : IClaudeTool
    {
        public string Name => "scene_control";
        public string Description =>
            "Query or control Unity scenes: get the active scene name/path, list all scenes in the project, " +
            "open a scene (additively or single), save silently (no dialog), save everything " +
            "(all open scenes + dirty assets), or check what is currently unsaved. " +
            "Saves never show the editor's save dialog, so they cannot block the editor.";

        public InputSchema Schema => new InputSchema
        {
            Properties = new Dictionary<string, PropertyDef>
            {
                { "action", PropertyDef.StringEnum(
                    "Action to perform.",
                    "get_active", "list_scenes", "open", "save", "save_all", "get_dirty") },
                { "path",     PropertyDef.String("Scene path for 'open', e.g. Assets/Scenes/MainScene.unity") },
                { "additive", PropertyDef.Bool("If true, open scene additively (default false).") }
            },
            Required = new List<string> { "action" }
        };

        public string Execute(string inputJson)
        {
            SimpleJson.TryGetString(inputJson, "action", out string action);

            switch (action)
            {
                case "get_active":
                    return GetActiveScene();
                case "list_scenes":
                    return ListScenes();
                case "open":
                    SimpleJson.TryGetString(inputJson, "path", out string path);
                    SimpleJson.TryGetBool(inputJson, "additive", out bool additive);
                    return OpenScene(path, additive);
                case "save":
                    return SaveActiveScene();
                case "save_all":
                    return SaveEverything();
                case "get_dirty":
                    return GetDirtyState();
                default:
                    throw new ToolExecutionException($"Unknown action '{action}'. Use: get_active, list_scenes, open, save, save_all, get_dirty");
            }
        }

        private static string GetActiveScene()
        {
            var scene = EditorSceneManager.GetActiveScene();
            return $"Active scene: \"{scene.name}\" at {scene.path} (isDirty={scene.isDirty})";
        }

        private static string ListScenes()
        {
            // Annotate scenes that are currently open so a client can tell project
            // inventory apart from editor state at a glance.
            var openState = new Dictionary<string, string>();
            var active = EditorSceneManager.GetActiveScene();
            for (int i = 0; i < EditorSceneManager.sceneCount; i++)
            {
                var s = EditorSceneManager.GetSceneAt(i);
                if (string.IsNullOrEmpty(s.path)) continue;
                openState[s.path] = s == active ? "  (open, active)" : "  (open, additive)";
            }

            string[] guids = AssetDatabase.FindAssets("t:Scene");
            var sb = new System.Text.StringBuilder();
            sb.AppendLine($"Found {guids.Length} scene(s):");
            foreach (string guid in guids)
            {
                string p = AssetDatabase.GUIDToAssetPath(guid);
                string mark;
                openState.TryGetValue(p, out mark);
                sb.AppendLine($"  {p}{mark ?? ""}");
            }
            return sb.ToString();
        }

        private static string OpenScene(string path, bool additive)
        {
            if (string.IsNullOrEmpty(path))
                throw new ToolExecutionException("'path' is required for the 'open' action.");
            if (!File.Exists(ProjectPaths.ResolveAndContain(path)))
                throw new ToolExecutionException($"Scene not found: {path}");

            // A single-mode open replaces ALL loaded scenes (additive ones included) and
            // discards their unsaved changes. Refuse while ANY loaded scene is dirty
            // rather than silently lose work; the caller can save_all first.
            if (!additive)
            {
                var dirty = new List<string>();
                for (int i = 0; i < EditorSceneManager.sceneCount; i++)
                {
                    var s = EditorSceneManager.GetSceneAt(i);
                    if (s.isDirty) dirty.Add($"\"{s.name}\"");
                }
                if (dirty.Count > 0)
                    throw new ToolExecutionException(
                        $"Loaded scene(s) with unsaved changes: {string.Join(", ", dirty.ToArray())}. " +
                        "A single-mode open discards ALL of them — save first (scene_control 'save_all') " +
                        "or open additively.");
            }

            var mode = additive ? OpenSceneMode.Additive : OpenSceneMode.Single;
            EditorSceneManager.OpenScene(path, mode);
            return $"Opened scene: {path} (additive={additive})";
        }

        private static string SaveActiveScene()
        {
            // Silent save — never SaveCurrentModifiedScenesIfUserWantsTo(), whose modal dialog
            // blocks the editor main thread (and with it every MCP tool call).
            var scene = EditorSceneManager.GetActiveScene();
            if (!scene.isDirty)
                return $"Active scene \"{scene.name}\" has no unsaved changes.";
            if (string.IsNullOrEmpty(scene.path))
                throw new ToolExecutionException(
                    "The active scene has never been saved (no path). Use asset tools or the editor " +
                    "to save it to a path first.");

            bool ok = EditorSceneManager.SaveScene(scene);
            if (!ok)
                throw new ToolExecutionException($"SaveScene failed for \"{scene.name}\" ({scene.path}).");
            GuardLineEndings(scene.path);
            return $"Saved scene \"{scene.name}\" to {scene.path} (no dialog).";
        }

        private static string SaveEverything()
        {
            var sb = new System.Text.StringBuilder();

            int sceneCount = EditorSceneManager.sceneCount;
            int savedScenes = 0;
            for (int i = 0; i < sceneCount; i++)
            {
                var scene = EditorSceneManager.GetSceneAt(i);
                if (!scene.isDirty) continue;
                if (string.IsNullOrEmpty(scene.path))
                {
                    sb.AppendLine($"  skipped \"{scene.name}\" (never saved, no path)");
                    continue;
                }
                if (EditorSceneManager.SaveScene(scene))
                {
                    savedScenes++;
                    GuardLineEndings(scene.path);
                    sb.AppendLine($"  saved \"{scene.name}\" -> {scene.path}");
                }
                else
                {
                    sb.AppendLine($"  FAILED \"{scene.name}\" ({scene.path})");
                }
            }

            // Flush dirty assets (prefabs, ScriptableObjects, settings) too.
            AssetDatabase.SaveAssets();

            string header = savedScenes > 0
                ? $"Saved {savedScenes} scene(s) and flushed dirty assets (no dialog)."
                : "No dirty scenes; flushed dirty assets (no dialog).";
            return sb.Length > 0 ? header + "\n" + sb.ToString().TrimEnd() : header;
        }

        // Line-ending hygiene lives in Core/AssetPaths.cs since 1.4.0 (shared with
        // asset_action and prefab_action).
        private static void GuardLineEndings(string scenePath) => AssetPaths.GuardLineEndings(scenePath);

        private static string GetDirtyState()
        {
            var sb = new System.Text.StringBuilder();
            int sceneCount = EditorSceneManager.sceneCount;
            var active = EditorSceneManager.GetActiveScene();
            bool anyDirty = false;
            for (int i = 0; i < sceneCount; i++)
            {
                var scene = EditorSceneManager.GetSceneAt(i);
                if (scene.isDirty) anyDirty = true;
                string activeMark = scene == active ? " (active)" : "";
                sb.AppendLine($"  \"{scene.name}\" ({(string.IsNullOrEmpty(scene.path) ? "unsaved" : scene.path)}) isDirty={scene.isDirty}{activeMark}");
            }
            string header = anyDirty
                ? "There ARE unsaved scene changes:"
                : "All open scenes are saved:";
            return header + "\n" + sb.ToString().TrimEnd() +
                   "\n(Asset-level dirtiness is not individually tracked; 'save_all' also flushes dirty assets.)";
        }
    }
}
