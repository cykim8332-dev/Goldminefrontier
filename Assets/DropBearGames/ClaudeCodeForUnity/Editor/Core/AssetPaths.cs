// -----------------------------------------------------------------------------
// (c) Drop Bear Games 2026. All rights reserved.
// -----------------------------------------------------------------------------
using System.IO;
using UnityEditor;

namespace ClaudeCode.Unity.Editor
{
    /// <summary>
    /// Asset-path validation and post-write hygiene shared by the asset-writing
    /// tools (asset_action, prefab_action, scene_control). Extracted from AssetTool
    /// so every tool applies the same containment and line-ending rules.
    /// </summary>
    internal static class AssetPaths
    {
        /// <summary>Validates that an AssetDatabase destination is a project-relative path under Assets/.</summary>
        public static void RequireAssetPath(string assetPath)
        {
            if (string.IsNullOrEmpty(assetPath))
                throw new ToolExecutionException("An asset path is required.");
            if (!ProjectPaths.IsUnderAssets(assetPath))
                throw new ToolExecutionException(
                    $"Asset path must be inside the project's Assets/ folder: '{assetPath}'.");
        }

        /// <summary>Creates the destination's parent folders when missing (with the required Refresh).</summary>
        public static void EnsureDirectory(string assetPath)
        {
            string dir = Path.GetDirectoryName(assetPath);
            if (string.IsNullOrEmpty(dir)) return;

            // ResolveAndContain guarantees the directory stays inside the project root.
            string full = ProjectPaths.ResolveAndContain(dir);
            if (!Directory.Exists(full))
            {
                Directory.CreateDirectory(full);
                // Refresh is a full import scan — only pay for it when a folder was created.
                AssetDatabase.Refresh();
            }
        }

        /// <summary>
        /// Belt-and-suspenders: Unity writes asset/prefab YAML with LF, but if a CR ever slips
        /// through we rewrite the file as LF and re-import so the AssetDatabase cache matches disk.
        /// NormalizeFileOnDisk is extension-gated, so binary assets pass through untouched.
        /// </summary>
        public static void GuardLineEndings(string assetPath)
        {
            if (string.IsNullOrEmpty(assetPath))
                return;

            string full = ProjectPaths.ResolveAndContain(assetPath);
            if (YamlAssetText.NormalizeFileOnDisk(full))
                AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
        }
    }
}
