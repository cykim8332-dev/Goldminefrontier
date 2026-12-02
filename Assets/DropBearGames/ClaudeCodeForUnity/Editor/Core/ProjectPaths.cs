// -----------------------------------------------------------------------------
// (c) Drop Bear Games 2026. All rights reserved.
// -----------------------------------------------------------------------------
using System;
using System.IO;
using UnityEngine;

namespace ClaudeCode.Unity.Editor
{
    /// <summary>
    /// Path validation shared by the file/asset tools. Confines every resolved path to the
    /// Unity project root so a tool call cannot read or write files outside the project
    /// (e.g. ~/.claude/.credentials.json) via an absolute path or "../" traversal.
    /// </summary>
    internal static class ProjectPaths
    {
        /// <summary>Absolute path to the project root (the folder that contains Assets/).</summary>
        public static string ProjectRoot =>
            Path.GetFullPath(Path.Combine(Application.dataPath, ".."));

        /// <summary>
        /// Resolves a project-relative path to an absolute path and guarantees it stays inside
        /// the project root. Rooted/absolute inputs and "../" escapes are rejected.
        /// </summary>
        /// <exception cref="ToolExecutionException">If the path is absolute or escapes the project.</exception>
        public static string ResolveAndContain(string relativePath)
        {
            if (string.IsNullOrEmpty(relativePath))
                throw new ToolExecutionException("Path is required.");

            if (Path.IsPathRooted(relativePath))
                throw new ToolExecutionException(
                    $"Absolute paths are not allowed: '{relativePath}'. Use a project-relative path such as 'Assets/...'.");

            string root = ProjectRoot;
            string full = Path.GetFullPath(Path.Combine(root, relativePath));

            if (!IsInside(root, full))
                throw new ToolExecutionException(
                    $"Path escapes the project directory: '{relativePath}'.");

            return full;
        }

        /// <summary>
        /// True when <paramref name="relativePath"/> points inside the project's Assets/ folder.
        /// Used to validate AssetDatabase destinations (CreateAsset/SaveAsPrefabAsset require Assets/).
        /// </summary>
        public static bool IsUnderAssets(string relativePath)
        {
            if (string.IsNullOrEmpty(relativePath) || Path.IsPathRooted(relativePath))
                return false;

            string full = Path.GetFullPath(Path.Combine(ProjectRoot, relativePath));
            return IsInside(Application.dataPath, full);
        }

        private static bool IsInside(string root, string candidate)
        {
            // Normalise separators and ensure a trailing separator so "Assets" doesn't match "AssetsFoo".
            root = Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                   + Path.DirectorySeparatorChar;
            candidate = Path.GetFullPath(candidate);

            return candidate.StartsWith(root, StringComparison.OrdinalIgnoreCase)
                || string.Equals(candidate, root.TrimEnd(Path.DirectorySeparatorChar), StringComparison.OrdinalIgnoreCase);
        }
    }
}
