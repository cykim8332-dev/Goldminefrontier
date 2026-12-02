// -----------------------------------------------------------------------------
// (c) Drop Bear Games 2026. All rights reserved.
// -----------------------------------------------------------------------------
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditorInternal;
using UnityEngine;

namespace ClaudeCode.Unity.Editor
{
    /// <summary>
    /// Reads and (when enabled in settings) edits a curated slice of Project Settings:
    /// Player settings, tags, layers, and the Build Settings scene list. Writes are
    /// gated behind ClaudeCodeSettings.AllowProjectSettingsEdit (off by default) because
    /// settings changes affect the whole team and builds; reads are always allowed.
    /// </summary>
    internal sealed class ProjectSettingsTool : IClaudeTool
    {
        public string Name => "project_settings";

        public string Description =>
            "Read or edit project settings: Player settings (product/company name, version, bundle id, " +
            "scripting define symbols), tags, layers, and the Build Settings scene list. " +
            "Read actions are always allowed; WRITE actions require 'Allow project_settings edits' " +
            "to be enabled in Project Settings > MCP for Unity.";

        public InputSchema Schema => new InputSchema
        {
            Properties = new Dictionary<string, PropertyDef>
            {
                { "action", PropertyDef.StringEnum(
                    "Action to perform.",
                    "get_player", "set_player",
                    "list_tags", "add_tag", "remove_tag",
                    "list_layers", "set_layer",
                    "get_build_scenes", "set_build_scenes") },
                { "product_name",      PropertyDef.String("set_player: new product name (optional).") },
                { "company_name",      PropertyDef.String("set_player: new company name (optional).") },
                { "bundle_version",    PropertyDef.String("set_player: new version string, e.g. '1.2.3' (optional).") },
                { "application_identifier", PropertyDef.String("set_player: bundle identifier for the active build target group, e.g. 'com.smileyscope.app' (optional).") },
                { "scripting_defines", PropertyDef.String("set_player: full scripting define symbols string for the active build target group, ';'-separated (optional; replaces the existing set).") },
                { "tag",               PropertyDef.String("add_tag/remove_tag: the tag name.") },
                { "layer_index",       PropertyDef.Int("set_layer: layer slot 8-31 (0-7 are builtin).") },
                { "layer_name",        PropertyDef.String("set_layer: name to assign (empty string clears the slot).") },
                { "scene_path",        PropertyDef.String("set_build_scenes: scene asset path, e.g. 'Assets/Scenes/Main.unity'.") },
                { "build_op",          PropertyDef.StringEnum("set_build_scenes: what to do with scene_path.", "add", "remove", "enable", "disable", "move") },
                { "index",             PropertyDef.Int("set_build_scenes: target index for 'move' (or insert position for 'add', default end).") }
            },
            Required = new List<string> { "action" }
        };

        public string Execute(string inputJson)
        {
            SimpleJson.TryGetString(inputJson, "action", out string action);

            switch (action)
            {
                case "get_player":        return GetPlayer();
                case "set_player":        RequireWriteAccess(); return SetPlayer(inputJson);
                case "list_tags":         return ListTags();
                case "add_tag":           RequireWriteAccess(); return AddTag(inputJson);
                case "remove_tag":        RequireWriteAccess(); return RemoveTag(inputJson);
                case "list_layers":       return ListLayers();
                case "set_layer":         RequireWriteAccess(); return SetLayer(inputJson);
                case "get_build_scenes":  return GetBuildScenes();
                case "set_build_scenes":  RequireWriteAccess(); return SetBuildScenes(inputJson);
                default:
                    throw new ToolExecutionException($"Unknown action '{action}'.");
            }
        }

        private static void RequireWriteAccess()
        {
            if (!ClaudeCodeSettings.GetOrCreate().AllowProjectSettingsEdit)
                throw new ToolExecutionException(
                    "Project settings edits are disabled. Enable 'Allow project_settings edits' in " +
                    "Project Settings > MCP for Unity to permit writes (reads are always allowed).");
        }

        #region Player settings

        private static string GetPlayer()
        {
            BuildTargetGroup group = EditorUserBuildSettings.selectedBuildTargetGroup;
            var sb = new System.Text.StringBuilder();
            sb.AppendLine($"productName: {PlayerSettings.productName}");
            sb.AppendLine($"companyName: {PlayerSettings.companyName}");
            sb.AppendLine($"bundleVersion: {PlayerSettings.bundleVersion}");
            sb.AppendLine($"applicationIdentifier ({group}): {PlayerSettings.GetApplicationIdentifier(group)}");
            sb.AppendLine($"scriptingDefineSymbols ({group}): {PlayerSettings.GetScriptingDefineSymbolsForGroup(group)}");
            sb.AppendLine($"colorSpace: {PlayerSettings.colorSpace}");
            sb.AppendLine($"defaultInterfaceOrientation: {PlayerSettings.defaultInterfaceOrientation}");
            sb.AppendLine($"activeBuildTarget: {EditorUserBuildSettings.activeBuildTarget}");
            return sb.ToString().TrimEnd();
        }

        private static string SetPlayer(string inputJson)
        {
            BuildTargetGroup group = EditorUserBuildSettings.selectedBuildTargetGroup;
            var changed = new List<string>();

            if (SimpleJson.TryGetString(inputJson, "product_name", out string product) && !string.IsNullOrEmpty(product))
            {
                PlayerSettings.productName = product;
                changed.Add($"productName='{product}'");
            }
            if (SimpleJson.TryGetString(inputJson, "company_name", out string company) && !string.IsNullOrEmpty(company))
            {
                PlayerSettings.companyName = company;
                changed.Add($"companyName='{company}'");
            }
            if (SimpleJson.TryGetString(inputJson, "bundle_version", out string version) && !string.IsNullOrEmpty(version))
            {
                PlayerSettings.bundleVersion = version;
                changed.Add($"bundleVersion='{version}'");
            }
            if (SimpleJson.TryGetString(inputJson, "application_identifier", out string appId) && !string.IsNullOrEmpty(appId))
            {
                PlayerSettings.SetApplicationIdentifier(group, appId);
                changed.Add($"applicationIdentifier({group})='{appId}'");
            }
            if (SimpleJson.TryGetString(inputJson, "scripting_defines", out string defines))
            {
                // Empty string is a legitimate value here (clears all defines).
                PlayerSettings.SetScriptingDefineSymbolsForGroup(group, defines ?? "");
                changed.Add($"scriptingDefineSymbols({group})='{defines}' (triggers a recompile)");
            }

            if (changed.Count == 0)
                throw new ToolExecutionException(
                    "Nothing to set. Provide at least one of: product_name, company_name, " +
                    "bundle_version, application_identifier, scripting_defines.");

            AssetDatabase.SaveAssets();
            return "Player settings updated:\n  " + string.Join("\n  ", changed.ToArray());
        }

        #endregion

        #region Tags

        private static string ListTags()
        {
            string[] tags = InternalEditorUtility.tags;
            return $"Tags ({tags.Length}):\n  " + string.Join("\n  ", tags);
        }

        private static string AddTag(string inputJson)
        {
            SimpleJson.TryGetString(inputJson, "tag", out string tag);
            if (string.IsNullOrEmpty(tag))
                throw new ToolExecutionException("'tag' is required for add_tag.");
            foreach (string existing in InternalEditorUtility.tags)
                if (existing == tag) return $"Tag '{tag}' already exists.";

            InternalEditorUtility.AddTag(tag);
            AssetDatabase.SaveAssets();
            return $"Added tag '{tag}'.";
        }

        private static string RemoveTag(string inputJson)
        {
            SimpleJson.TryGetString(inputJson, "tag", out string tag);
            if (string.IsNullOrEmpty(tag))
                throw new ToolExecutionException("'tag' is required for remove_tag.");

            SerializedObject tagManager = LoadTagManager();
            SerializedProperty tagsProp = tagManager.FindProperty("tags");
            for (int i = 0; i < tagsProp.arraySize; i++)
            {
                if (tagsProp.GetArrayElementAtIndex(i).stringValue != tag) continue;
                tagsProp.DeleteArrayElementAtIndex(i);
                tagManager.ApplyModifiedProperties();
                AssetDatabase.SaveAssets();
                return $"Removed tag '{tag}'. (Objects still referencing it will report 'tag is not defined'.)";
            }
            throw new ToolExecutionException($"Tag '{tag}' not found (builtin tags cannot be removed).");
        }

        #endregion

        #region Layers

        private static string ListLayers()
        {
            var sb = new System.Text.StringBuilder();
            sb.AppendLine("Layers (8-31 are user-assignable):");
            for (int i = 0; i < 32; i++)
            {
                string name = LayerMask.LayerToName(i);
                string kind = i < 8 ? " (builtin)" : "";
                sb.AppendLine($"  {i,2}: {(string.IsNullOrEmpty(name) ? "<empty>" : name)}{kind}");
            }
            return sb.ToString().TrimEnd();
        }

        private static string SetLayer(string inputJson)
        {
            if (!SimpleJson.TryGetInt(inputJson, "layer_index", out int index))
                throw new ToolExecutionException("'layer_index' (8-31) is required for set_layer.");
            if (index < 8 || index > 31)
                throw new ToolExecutionException("Layers 0-7 are builtin; 'layer_index' must be 8-31.");
            SimpleJson.TryGetString(inputJson, "layer_name", out string name);
            if (name == null) name = "";

            SerializedObject tagManager = LoadTagManager();
            SerializedProperty layersProp = tagManager.FindProperty("layers");
            if (layersProp == null || index >= layersProp.arraySize)
                throw new ToolExecutionException("TagManager layers property not found (internal layout changed).");

            string previous = layersProp.GetArrayElementAtIndex(index).stringValue;
            layersProp.GetArrayElementAtIndex(index).stringValue = name;
            tagManager.ApplyModifiedProperties();
            AssetDatabase.SaveAssets();
            return name.Length == 0
                ? $"Cleared layer {index} (was '{previous}')."
                : $"Layer {index} set to '{name}' (was '{(string.IsNullOrEmpty(previous) ? "<empty>" : previous)}').";
        }

        private static SerializedObject LoadTagManager()
        {
            UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
            if (assets == null || assets.Length == 0)
                throw new ToolExecutionException("Could not load ProjectSettings/TagManager.asset.");
            return new SerializedObject(assets[0]);
        }

        #endregion

        #region Build scenes

        private static string GetBuildScenes()
        {
            EditorBuildSettingsScene[] scenes = EditorBuildSettings.scenes;
            if (scenes.Length == 0) return "Build Settings scene list is empty.";
            var sb = new System.Text.StringBuilder();
            sb.AppendLine($"Build scenes ({scenes.Length}):");
            for (int i = 0; i < scenes.Length; i++)
                sb.AppendLine($"  [{i}] {(scenes[i].enabled ? "ON " : "off")} {scenes[i].path}");
            return sb.ToString().TrimEnd();
        }

        private static string SetBuildScenes(string inputJson)
        {
            SimpleJson.TryGetString(inputJson, "scene_path", out string scenePath);
            SimpleJson.TryGetString(inputJson, "build_op", out string op);
            if (string.IsNullOrEmpty(scenePath))
                throw new ToolExecutionException("'scene_path' is required for set_build_scenes.");
            if (string.IsNullOrEmpty(op))
                throw new ToolExecutionException("'build_op' is required: add, remove, enable, disable, move.");

            var list = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            int found = -1;
            for (int i = 0; i < list.Count; i++)
                if (string.Equals(list[i].path, scenePath, StringComparison.OrdinalIgnoreCase)) { found = i; break; }

            bool hasIndex = SimpleJson.TryGetInt(inputJson, "index", out int index);

            switch (op)
            {
                case "add":
                    if (found >= 0) return $"'{scenePath}' is already in the build list at [{found}].";
                    if (AssetDatabase.AssetPathToGUID(scenePath) == "")
                        throw new ToolExecutionException($"Scene asset not found: '{scenePath}'.");
                    var entry = new EditorBuildSettingsScene(scenePath, true);
                    if (hasIndex && index >= 0 && index < list.Count) list.Insert(index, entry);
                    else list.Add(entry);
                    break;
                case "remove":
                    if (found < 0) throw new ToolExecutionException($"'{scenePath}' is not in the build list.");
                    list.RemoveAt(found);
                    break;
                case "enable":
                case "disable":
                    if (found < 0) throw new ToolExecutionException($"'{scenePath}' is not in the build list.");
                    list[found] = new EditorBuildSettingsScene(list[found].path, op == "enable");
                    break;
                case "move":
                    if (found < 0) throw new ToolExecutionException($"'{scenePath}' is not in the build list.");
                    if (!hasIndex) throw new ToolExecutionException("'index' is required for build_op 'move'.");
                    var moving = list[found];
                    list.RemoveAt(found);
                    index = Mathf.Clamp(index, 0, list.Count);
                    list.Insert(index, moving);
                    break;
                default:
                    throw new ToolExecutionException($"Unknown build_op '{op}'. Use: add, remove, enable, disable, move.");
            }

            EditorBuildSettings.scenes = list.ToArray();
            return $"Build list updated ({op} '{scenePath}').\n" + GetBuildScenes();
        }

        #endregion
    }
}
