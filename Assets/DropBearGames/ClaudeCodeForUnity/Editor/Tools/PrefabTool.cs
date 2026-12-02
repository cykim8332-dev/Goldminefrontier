// -----------------------------------------------------------------------------
// (c) Drop Bear Games 2026. All rights reserved.
// -----------------------------------------------------------------------------
using System;
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ClaudeCode.Unity.Editor
{
    internal sealed class PrefabTool : IClaudeTool
    {
        public string Name => "prefab_action";
        public string Description =>
            "Edit prefabs. Stage actions: 'open' loads a .prefab into isolation mode (the prefab " +
            "stage) — while it is open, gameobject_action/component_action/get_hierarchy/take_screenshot " +
            "all operate on the STAGE contents, so edit normally then 'save_stage' and 'close_stage'. " +
            "Prefab-mode Auto Save is suppressed for stages opened by this tool, so nothing reaches the " +
            "asset until save_stage (check stage_info's autoSave line if in doubt). " +
            "NEVER modify an open stage's .prefab file on disk (write_file/asset_action) — the stage " +
            "will reload over your changes or corrupt them. 'stage_info' reports the open stage. " +
            "Instance actions (main scene only): 'apply_overrides' / 'revert_overrides' apply or revert " +
            "ALL overrides on a prefab instance root (undoable); 'list_overrides' shows what would be " +
            "applied; 'apply_property' / 'revert_property' push or pull ONE overridden serialized " +
            "property between an instance and its NEAREST source asset (nested instances allowed — " +
            "no outermost-root requirement; the result names the asset that changed). " +
            "'create_variant' makes a prefab VARIANT of an existing prefab asset (built in a preview " +
            "scene, open scenes untouched).";

        public InputSchema Schema => new InputSchema
        {
            Properties = new Dictionary<string, PropertyDef>
            {
                { "action", PropertyDef.StringEnum(
                    "Action to perform.",
                    "open", "stage_info", "save_stage", "close_stage",
                    "apply_overrides", "revert_overrides", "list_overrides",
                    "apply_property", "revert_property", "create_variant") },
                { "asset_path", PropertyDef.String("Prefab asset path for 'open', or the BASE prefab for 'create_variant'.") },
                { "path",       PropertyDef.String("Hierarchy path of a prefab INSTANCE in the scene for the override actions.") },
                { "force",      PropertyDef.Bool("For 'close_stage': discard unsaved stage changes (default false — a dirty stage refuses to close).") },
                { "component_type",  PropertyDef.String("For apply_property/revert_property: component type name (simple or fully-qualified), matched like component_action.") },
                { "component_index", PropertyDef.Int("Which instance when several components share the type (default 0).") },
                { "property_path",   PropertyDef.String("Serialized property path for apply_property/revert_property, e.g. 'm_Volume' (see component_action get_properties).") },
                { "variant_path",    PropertyDef.String("Destination .prefab path for 'create_variant', e.g. 'Assets/_App/Prefabs/EnemyFast.prefab'.") }
            },
            Required = new List<string> { "action" }
        };

        public string Execute(string inputJson)
        {
            SimpleJson.TryGetString(inputJson, "action", out string action);

            switch (action)
            {
                case "open":             return Open(inputJson);
                case "stage_info":       return StageInfo();
                case "save_stage":       return SaveStage();
                case "close_stage":      return CloseStage(inputJson);
                case "apply_overrides":  return ApplyOverrides(inputJson);
                case "revert_overrides": return RevertOverrides(inputJson);
                case "list_overrides":   return ListOverrides(inputJson);
                case "apply_property":   return PropertyOverride(inputJson, apply: true);
                case "revert_property":  return PropertyOverride(inputJson, apply: false);
                case "create_variant":   return CreateVariant(inputJson);
                default: throw new ToolExecutionException($"Unknown action '{action}'.");
            }
        }

        #region Private Methods

        private static string Open(string inputJson)
        {
            SimpleJson.TryGetString(inputJson, "asset_path", out string assetPath);
            if (string.IsNullOrEmpty(assetPath))
                throw new ToolExecutionException("'asset_path' is required for open.");

            if (PrefabStages.TryGetInfo(out _, out string openPath, out _, out bool dirty))
            {
                if (openPath == assetPath)
                    return $"Prefab stage already open: {StageInfo()}";
                if (dirty)
                    throw new ToolExecutionException(
                        $"A different prefab stage is open with unsaved changes ('{openPath}'). " +
                        "save_stage or close_stage (force=true) first.");
                PrefabStages.CloseOpenStage(false);
            }

            string warning = PrefabStages.Open(assetPath);
            string prefix = warning != null ? warning + " " : "";
            return $"{prefix}Opened prefab stage. {StageInfo()}";
        }

        private static string StageInfo()
        {
            if (!PrefabStages.TryGetInfo(out _, out string assetPath, out GameObject root, out bool dirty))
                return "No prefab stage is open.";

            string variantNote = "";
            var asset = AssetDatabase.LoadMainAssetAtPath(assetPath) as GameObject;
            if (asset != null && PrefabUtility.GetPrefabAssetType(asset) == PrefabAssetType.Variant)
            {
                // GetCorrespondingObjectFromSource on a variant root yields its IMMEDIATE base.
                var baseObj = PrefabUtility.GetCorrespondingObjectFromSource(asset);
                if (baseObj != null)
                    variantNote = $", variant of '{AssetDatabase.GetAssetPath(baseObj)}'";
            }

            return $"Stage: '{assetPath}', root '{root.name}'{variantNote}, dirty={dirty}, " +
                   $"autoSave: {PrefabStages.DescribeAutoSave()}. " +
                   "Path-based tools now target the stage contents.";
        }

        private static string SaveStage()
        {
            if (!PrefabStages.TryGetInfo(out _, out string assetPath, out _, out bool dirty))
                throw new ToolExecutionException("No prefab stage is open.");
            if (!dirty)
                return $"Stage '{assetPath}' has no unsaved changes.";

            bool ok = PrefabStages.SaveOpenStage();
            if (!ok)
                throw new ToolExecutionException($"Saving stage '{assetPath}' failed — see the Unity console.");
            return $"Saved stage to '{assetPath}'.";
        }

        private static string CloseStage(string inputJson)
        {
            if (!PrefabStages.TryGetInfo(out _, out string assetPath, out _, out bool dirty))
                throw new ToolExecutionException("No prefab stage is open.");

            SimpleJson.TryGetBool(inputJson, "force", out bool force);
            if (dirty && !force)
                throw new ToolExecutionException(
                    $"Stage '{assetPath}' has unsaved changes. save_stage first, or pass force=true to discard them.");

            PrefabStages.CloseOpenStage(dirty);
            return dirty
                ? $"Closed stage '{assetPath}' — unsaved changes DISCARDED."
                : $"Closed stage '{assetPath}'.";
        }

        private static string ApplyOverrides(string inputJson)
        {
            GameObject root = RequireInstanceRoot(inputJson);
            string path = SceneObjects.GetPath(root);
            // UserAction registers the operation with Undo itself.
            PrefabUtility.ApplyPrefabInstance(root, InteractionMode.UserAction);
            return $"Applied all overrides of '{path}' to '{PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(root)}'.";
        }

        private static string RevertOverrides(string inputJson)
        {
            GameObject root = RequireInstanceRoot(inputJson);
            string path = SceneObjects.GetPath(root);
            PrefabUtility.RevertPrefabInstance(root, InteractionMode.UserAction);
            return $"Reverted all overrides of '{path}' to the prefab asset state.";
        }

        private static string ListOverrides(string inputJson)
        {
            GameObject root = RequireInstanceRoot(inputJson);
            const int MAX_LINES = 100;
            int lines = 0;

            var sb = new StringBuilder();
            sb.AppendLine($"Overrides on '{SceneObjects.GetPath(root)}' " +
                          $"(asset '{PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(root)}'):");

            var propertyOverrides = PrefabUtility.GetObjectOverrides(root, false);
            sb.AppendLine($"Modified objects: {propertyOverrides.Count}");
            foreach (var o in propertyOverrides)
            {
                if (lines++ >= MAX_LINES) break;
                if (o.instanceObject == null) continue;
                sb.AppendLine($"  ~ {o.instanceObject.GetType().Name} '{o.instanceObject.name}'");
            }

            var addedComponents = PrefabUtility.GetAddedComponents(root);
            sb.AppendLine($"Added components: {addedComponents.Count}");
            foreach (var a in addedComponents)
            {
                if (lines++ >= MAX_LINES) break;
                if (a.instanceComponent == null) continue;
                sb.AppendLine($"  + {a.instanceComponent.GetType().Name} on '{a.instanceComponent.gameObject.name}'");
            }

            var removedComponents = PrefabUtility.GetRemovedComponents(root);
            sb.AppendLine($"Removed components: {removedComponents.Count}");
            foreach (var r in removedComponents)
            {
                if (lines++ >= MAX_LINES) break;
                if (r.assetComponent == null) continue;
                sb.AppendLine($"  - {r.assetComponent.GetType().Name}");
            }

            var addedObjects = PrefabUtility.GetAddedGameObjects(root);
            sb.AppendLine($"Added GameObjects: {addedObjects.Count}");
            foreach (var a in addedObjects)
            {
                if (lines++ >= MAX_LINES) break;
                if (a.instanceGameObject == null) continue;
                sb.AppendLine($"  + '{SceneObjects.GetPath(a.instanceGameObject)}'");
            }

#if UNITY_2022_2_OR_NEWER
            var removedObjects = PrefabUtility.GetRemovedGameObjects(root);
            sb.AppendLine($"Removed GameObjects: {removedObjects.Count}");
            foreach (var r in removedObjects)
            {
                if (lines++ >= MAX_LINES) break;
                if (r.assetGameObject == null) continue;
                sb.AppendLine($"  - '{r.assetGameObject.name}'");
            }
#endif

            if (lines >= MAX_LINES)
                sb.AppendLine($"... truncated at {MAX_LINES} entries.");
            return sb.ToString();
        }

        /// <summary>
        /// Applies or reverts ONE overridden serialized property between a scene
        /// instance and its NEAREST source asset (Unity's "Apply to nearest" — in
        /// nested prefabs that may be an inner prefab, not the outermost, which is
        /// why the result always names the asset that changed).
        /// </summary>
        private static string PropertyOverride(string inputJson, bool apply)
        {
            GameObject go = SceneObjects.Require(inputJson);
            RejectStageContents(go);
            if (!PrefabUtility.IsPartOfPrefabInstance(go))
                throw new ToolExecutionException($"'{SceneObjects.GetPath(go)}' is not part of a prefab instance.");

            Component comp = SceneObjects.RequireComponent(go, inputJson);
            SimpleJson.TryGetString(inputJson, "property_path", out string propertyPath);
            if (string.IsNullOrEmpty(propertyPath))
                throw new ToolExecutionException(
                    "'property_path' is required (see component_action get_properties for the paths).");

            var so = new SerializedObject(comp);
            SerializedProperty prop = so.FindProperty(propertyPath);
            if (prop == null)
                throw new ToolExecutionException(
                    $"Property '{propertyPath}' not found on {comp.GetType().Name}. " +
                    "Use component_action get_properties to see paths.");

            if (!prop.prefabOverride)
                throw new ToolExecutionException(
                    $"{comp.GetType().Name}.{propertyPath} is not overridden on this instance — " +
                    $"nothing to {(apply ? "apply" : "revert")}. (For arrays, target the array's root path.)");

            string warning = prop.isDefaultOverride
                ? "\nNOTE: this is a default override (root transform values always read as overridden) — " +
                  "applying one is usually unintended."
                : "";

            string assetPath = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(comp);
            string before = SerializedValues.RenderValue(prop);

            // UserAction registers the operation with Undo itself.
            if (apply)
                PrefabUtility.ApplyPropertyOverride(prop, assetPath, InteractionMode.UserAction);
            else
                PrefabUtility.RevertPropertyOverride(prop, InteractionMode.UserAction);

            // The property object is stale after the apply/revert — refetch for the after-value.
            so.Update();
            prop = so.FindProperty(propertyPath);
            string after = prop != null ? SerializedValues.RenderValue(prop) : "<gone>";

            return apply
                ? $"Applied override {comp.GetType().Name}.{propertyPath} = {before} on " +
                  $"'{SceneObjects.GetPath(go)}' to asset '{assetPath}'.{warning}"
                : $"Reverted {comp.GetType().Name}.{propertyPath} on '{SceneObjects.GetPath(go)}': " +
                  $"{before} -> {after} (asset value from '{assetPath}').{warning}";
        }

        /// <summary>
        /// Creates a prefab VARIANT of an existing prefab asset. Built inside a
        /// preview scene so the user's open scenes are never touched or dirtied.
        /// </summary>
        private static string CreateVariant(string inputJson)
        {
            SimpleJson.TryGetString(inputJson, "asset_path", out string basePath);
            SimpleJson.TryGetString(inputJson, "variant_path", out string variantPath);
            if (string.IsNullOrEmpty(basePath))
                throw new ToolExecutionException("'asset_path' (the BASE prefab) is required for create_variant.");
            if (string.IsNullOrEmpty(variantPath))
                throw new ToolExecutionException("'variant_path' is required for create_variant.");

            AssetPaths.RequireAssetPath(basePath);
            AssetPaths.RequireAssetPath(variantPath);
            if (!variantPath.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase))
                throw new ToolExecutionException("'variant_path' must end with '.prefab'.");
            if (string.Equals(variantPath, basePath, StringComparison.OrdinalIgnoreCase))
                throw new ToolExecutionException("'variant_path' must differ from the base prefab's path.");

            var baseAsset = AssetDatabase.LoadMainAssetAtPath(basePath) as GameObject;
            if (baseAsset == null)
                throw new ToolExecutionException($"Prefab not found at '{basePath}'.");
            var baseType = PrefabUtility.GetPrefabAssetType(baseAsset);
            if (baseType == PrefabAssetType.NotAPrefab || baseType == PrefabAssetType.MissingAsset)
                throw new ToolExecutionException($"'{basePath}' is not a usable prefab (type={baseType}).");
            if (AssetDatabase.LoadMainAssetAtPath(variantPath) != null)
                throw new ToolExecutionException($"An asset already exists at '{variantPath}'. Choose a different path.");
            AssetPaths.EnsureDirectory(variantPath);

            // A linked instance saved to a new path becomes a variant of its source.
            var tmp = EditorSceneManager.NewPreviewScene();
            GameObject instance = null;
            try
            {
                instance = PrefabUtility.InstantiatePrefab(baseAsset, tmp) as GameObject;
                if (instance == null)
                    throw new ToolExecutionException($"Failed to instantiate '{basePath}'.");

                bool ok;
                GameObject variant = PrefabUtility.SaveAsPrefabAsset(instance, variantPath, out ok);
                if (!ok || variant == null)
                    throw new ToolExecutionException(
                        $"SaveAsPrefabAsset failed for '{variantPath}' — see the Unity console.");
                AssetPaths.GuardLineEndings(variantPath);

                // Runtime self-check of the variant semantic (not machine-verifiable from DLLs).
                var resultType = PrefabUtility.GetPrefabAssetType(variant);
                string prefix = resultType == PrefabAssetType.Variant ? "" : "WARNING: expected Variant. ";
                return $"{prefix}Created prefab variant '{variantPath}' of base '{basePath}' (type={resultType}).";
            }
            finally
            {
                if (instance != null) UnityEngine.Object.DestroyImmediate(instance);
                EditorSceneManager.ClosePreviewScene(tmp);
            }
        }

        /// <summary>Rejects objects living inside the open prefab stage — instance actions target real scenes.</summary>
        private static void RejectStageContents(GameObject go)
        {
            if (PrefabStages.TryGetInfo(out var stageScene, out string stageAssetPath, out _, out _) &&
                go.scene == stageScene)
                throw new ToolExecutionException(
                    $"'{SceneObjects.GetPath(go)}' is inside the open prefab stage ('{stageAssetPath}'), " +
                    "not a scene instance. Override actions target instances in the main scene; " +
                    "stage contents are edited directly and saved with save_stage.");
        }

        /// <summary>
        /// Resolves 'path' to a scene prefab-instance ROOT, rejecting stage contents
        /// (whole-instance override actions only make sense on instance roots in a real scene).
        /// </summary>
        private static GameObject RequireInstanceRoot(string inputJson)
        {
            GameObject go = SceneObjects.Require(inputJson);
            RejectStageContents(go);

            if (!PrefabUtility.IsPartOfPrefabInstance(go))
                throw new ToolExecutionException($"'{SceneObjects.GetPath(go)}' is not part of a prefab instance.");

            if (!PrefabUtility.IsOutermostPrefabInstanceRoot(go))
            {
                GameObject outermost = PrefabUtility.GetOutermostPrefabInstanceRoot(go);
                string hint = outermost != null ? SceneObjects.GetPath(outermost) : "<unknown>";
                throw new ToolExecutionException(
                    $"'{SceneObjects.GetPath(go)}' is not the outermost prefab instance root — target '{hint}' instead.");
            }

            return go;
        }

        #endregion
    }
}
