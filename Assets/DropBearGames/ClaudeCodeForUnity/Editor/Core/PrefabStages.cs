// -----------------------------------------------------------------------------
// (c) Drop Bear Games 2026. All rights reserved.
// -----------------------------------------------------------------------------
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

// PrefabStage moved namespaces in 2021.2 (UnityEditor.Experimental.SceneManagement
// → UnityEditor.SceneManagement). This file owns that #if via aliases so no other
// file in the package needs to mention either namespace.
#if UNITY_2021_2_OR_NEWER
using PrefabStage        = UnityEditor.SceneManagement.PrefabStage;
using PrefabStageUtility = UnityEditor.SceneManagement.PrefabStageUtility;
#else
using PrefabStage        = UnityEditor.Experimental.SceneManagement.PrefabStage;
using PrefabStageUtility = UnityEditor.Experimental.SceneManagement.PrefabStageUtility;
#endif

namespace ClaudeCode.Unity.Editor
{
    /// <summary>
    /// Prefab-stage (isolation mode) access shared by prefab_action and the
    /// stage-aware lookups in SceneObjects/HierarchyTool. Every signature is
    /// alias-free so callers stay version-agnostic.
    /// </summary>
    internal static class PrefabStages
    {
        #region Public Methods

        /// <summary>True while a prefab is open for editing in isolation.</summary>
        public static bool IsOpen => PrefabStageUtility.GetCurrentPrefabStage() != null;

        /// <summary>
        /// Snapshot of the open stage. Returns false (with default outs) when no
        /// stage is open, so callers can use it as both a test and an accessor.
        /// </summary>
        public static bool TryGetInfo(out Scene scene, out string assetPath, out GameObject root, out bool dirty)
        {
            var stage = PrefabStageUtility.GetCurrentPrefabStage();
            if (stage == null)
            {
                scene = default;
                assetPath = null;
                root = null;
                dirty = false;
                return false;
            }

            scene = stage.scene;
            assetPath = GetAssetPath(stage);
            root = stage.prefabContentsRoot;
            dirty = stage.scene.isDirty;
            return true;
        }

        /// <summary>
        /// Opens a prefab asset in isolation mode and returns once the stage exists.
        /// Throws a client-visible error when the asset is missing or does not
        /// produce a stage (e.g. not a prefab). Prefab-mode Auto Save (ON by Unity
        /// default) is suppressed for the opened stage so edits only reach the asset
        /// via an explicit save — otherwise every edit writes to disk immediately
        /// and a discarding close is a lie. Returns a warning string when the
        /// suppression could not be applied, else null.
        /// </summary>
        public static string Open(string assetPath)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (prefab == null)
                throw new ToolExecutionException($"Prefab not found at '{assetPath}'.");

#if UNITY_2020_1_OR_NEWER
            PrefabStageUtility.OpenPrefab(assetPath);
#else
            // 2019.4: PrefabStageUtility.OpenPrefab is internal; OpenAsset is the
            // public double-click path and opens the same stage.
            AssetDatabase.OpenAsset(prefab);
#endif
            var stage = PrefabStageUtility.GetCurrentPrefabStage();
            if (stage == null || GetAssetPath(stage) != assetPath)
                throw new ToolExecutionException($"Opening '{assetPath}' did not produce a prefab stage.");

            if (!SuppressAutoSave(stage))
                return "WARNING: could not suppress prefab-mode Auto Save on this Unity version. If the " +
                       "Auto Save checkbox is on, every edit writes to the asset immediately and a " +
                       "discarding close cannot protect the asset.";
            return null;
        }

        /// <summary>
        /// Human-readable Auto Save state of the open stage, for stage_info.
        /// </summary>
        public static string DescribeAutoSave()
        {
            var stage = PrefabStageUtility.GetCurrentPrefabStage();
            if (stage == null) return "n/a";

            if (ReadBoolMember(stage, "temporarilyDisableAutoSave", "m_TemporarilyDisableAutoSave", out bool suppressed) && suppressed)
                return "suppressed for this stage session";
            if (ReadBoolMember(stage, "autoSave", null, out bool autoSave))
                return autoSave
                    ? "ON (edits write to the asset immediately; close cannot discard)"
                    : "off";
            return "unknown";
        }

        /// <summary>
        /// Saves the open stage back to its .prefab asset. Prefers the stage's own
        /// internal SavePrefab() (the exact save-button path, non-interactive);
        /// falls back to the public SaveAsPrefabAsset + ClearDirtiness pair.
        /// </summary>
        public static bool SaveOpenStage()
        {
            var stage = RequireStage();

            MethodInfo savePrefab = stage.GetType().GetMethod(
                "SavePrefab", BindingFlags.NonPublic | BindingFlags.Instance);
            if (savePrefab != null && savePrefab.ReturnType == typeof(bool) &&
                savePrefab.GetParameters().Length == 0)
                return (bool)savePrefab.Invoke(stage, null);

            PrefabUtility.SaveAsPrefabAsset(stage.prefabContentsRoot, GetAssetPath(stage), out bool ok);
            if (ok) stage.ClearDirtiness();
            return ok;
        }

        /// <summary>
        /// Closes the open stage and returns to the main scene. Discarding clears
        /// the dirty flag FIRST — closing a dirty stage otherwise pops a modal
        /// save dialog that blocks the main thread (and thus the whole server).
        /// </summary>
        public static void CloseOpenStage(bool discardChanges)
        {
            var stage = RequireStage();
            if (discardChanges && stage.scene.isDirty)
                stage.ClearDirtiness();
            UnityEditor.SceneManagement.StageUtility.GoToMainStage();
        }

        #endregion

        #region Private Methods

        /// <summary>
        /// Disables Auto Save for THIS stage only via the internal
        /// temporarilyDisableAutoSave member (present in 2019.4 through Unity 6) —
        /// the same flag Unity's own "discard changes" flow uses. The user's
        /// persistent Auto Save preference is never touched; it dies with the stage.
        /// </summary>
        private static bool SuppressAutoSave(PrefabStage stage)
        {
            var type = stage.GetType();

            PropertyInfo prop = type.GetProperty("temporarilyDisableAutoSave",
                BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance);
            if (prop != null && prop.CanWrite && prop.PropertyType == typeof(bool))
            {
                prop.SetValue(stage, true);
                return true;
            }

            FieldInfo field = type.GetField("m_TemporarilyDisableAutoSave",
                BindingFlags.NonPublic | BindingFlags.Instance);
            if (field != null && field.FieldType == typeof(bool))
            {
                field.SetValue(stage, true);
                return true;
            }

            return false;
        }

        /// <summary>Reads an internal bool property (or fallback field) off the stage.</summary>
        private static bool ReadBoolMember(PrefabStage stage, string propertyName, string fieldName, out bool value)
        {
            value = false;
            var type = stage.GetType();

            PropertyInfo prop = type.GetProperty(propertyName,
                BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance);
            if (prop != null && prop.CanRead && prop.PropertyType == typeof(bool))
            {
                value = (bool)prop.GetValue(stage);
                return true;
            }

            if (fieldName != null)
            {
                FieldInfo field = type.GetField(fieldName, BindingFlags.NonPublic | BindingFlags.Instance);
                if (field != null && field.FieldType == typeof(bool))
                {
                    value = (bool)field.GetValue(stage);
                    return true;
                }
            }

            return false;
        }

        private static PrefabStage RequireStage()
        {
            var stage = PrefabStageUtility.GetCurrentPrefabStage();
            if (stage == null)
                throw new ToolExecutionException("No prefab stage is open.");
            return stage;
        }

        private static string GetAssetPath(PrefabStage stage)
        {
#if UNITY_2021_2_OR_NEWER
            return stage.assetPath;
#else
            return stage.prefabAssetPath;
#endif
        }

        #endregion
    }
}
