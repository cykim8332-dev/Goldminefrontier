// -----------------------------------------------------------------------------
// (c) Drop Bear Games 2026. All rights reserved.
// -----------------------------------------------------------------------------
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace ClaudeCode.Unity.Editor
{
    internal sealed class ReferencesTool : IClaudeTool
    {
        public string Name => "find_references";
        public string Description =>
            "Asset dependency and reference queries (read-only). Actions: 'dependencies' lists what an " +
            "asset depends on (recursive=true follows the whole chain); 'references_to' finds which " +
            "prefabs/scenes/materials/etc. under 'folder' reference the given asset — a scan over the " +
            "asset database, so narrow 'folder' in large projects; 'missing_scan' finds missing scripts " +
            "and dangling object references (scope 'scene' walks the open prefab stage or active scene, " +
            "optionally under 'root_path'; scope 'prefabs' loads every .prefab under 'folder'); " +
            "'guid_to_path' / 'path_to_guid' convert between GUIDs and asset paths.";

        public InputSchema Schema => new InputSchema
        {
            Properties = new Dictionary<string, PropertyDef>
            {
                { "action", PropertyDef.StringEnum(
                    "Action to perform.",
                    "dependencies", "references_to", "missing_scan", "guid_to_path", "path_to_guid") },
                { "asset_path",  PropertyDef.String("Target asset path, e.g. 'Assets/Materials/Honey.mat'.") },
                { "recursive",   PropertyDef.Bool("For 'dependencies': follow indirect dependencies (default false).") },
                { "folder",      PropertyDef.String("Search root for 'references_to' and 'missing_scan' prefabs scope (default 'Assets').") },
                { "max_results", PropertyDef.Int("For 'references_to': stop after this many referrers (default 50, max 200).") },
                { "scope",       PropertyDef.StringEnum("For 'missing_scan': what to scan.", "scene", "prefabs") },
                { "root_path",   PropertyDef.String("For 'missing_scan' scope=scene: limit the walk to one subtree.") },
                { "guid",        PropertyDef.String("For 'guid_to_path': the 32-char GUID.") }
            },
            Required = new List<string> { "action" }
        };

        // Extensions that can hold object references worth scanning.
        private static readonly string[] CANDIDATE_EXTENSIONS =
        {
            ".prefab", ".unity", ".asset", ".mat", ".controller",
            ".overridecontroller", ".anim", ".playable"
        };

        private const int MAX_CANDIDATES = 5000;
        private const int MAX_DEPENDENCY_LINES = 200;
        private const int MAX_FINDINGS = 100;

        public string Execute(string inputJson)
        {
            SimpleJson.TryGetString(inputJson, "action", out string action);

            switch (action)
            {
                case "dependencies":  return Dependencies(inputJson);
                case "references_to": return ReferencesTo(inputJson);
                case "missing_scan":  return MissingScan(inputJson);
                case "guid_to_path":  return GuidToPath(inputJson);
                case "path_to_guid":  return PathToGuid(inputJson);
                default: throw new ToolExecutionException($"Unknown action '{action}'.");
            }
        }

        #region Private Methods

        private static string Dependencies(string inputJson)
        {
            string assetPath = RequireExistingAsset(inputJson);
            SimpleJson.TryGetBool(inputJson, "recursive", out bool recursive);

            string[] deps = AssetDatabase.GetDependencies(assetPath, recursive);
            var sb = new StringBuilder();
            sb.AppendLine($"Dependencies of '{assetPath}' (recursive={recursive}):");

            int shown = 0;
            foreach (string dep in deps)
            {
                if (dep == assetPath) continue;
                if (shown++ >= MAX_DEPENDENCY_LINES)
                {
                    sb.AppendLine($"... truncated at {MAX_DEPENDENCY_LINES} (of {deps.Length - 1}).");
                    break;
                }
                sb.AppendLine($"  {dep}");
            }
            if (shown == 0) sb.AppendLine("  (none)");
            return sb.ToString();
        }

        private static string ReferencesTo(string inputJson)
        {
            string assetPath = RequireExistingAsset(inputJson);

            SimpleJson.TryGetString(inputJson, "folder", out string folder);
            if (string.IsNullOrEmpty(folder)) folder = "Assets";
            string folderPrefix = folder.TrimEnd('/') + "/";

            if (!SimpleJson.TryGetInt(inputJson, "max_results", out int maxResults) || maxResults <= 0)
                maxResults = 50;
            if (maxResults > 200) maxResults = 200;

            var stopwatch = Stopwatch.StartNew();
            var referrers = new List<string>();
            int scanned = 0;
            bool candidateCapHit = false;

            foreach (string candidate in AssetDatabase.GetAllAssetPaths())
            {
                if (candidate == assetPath) continue;
                if (!candidate.StartsWith(folderPrefix, StringComparison.Ordinal)) continue;
                if (!HasCandidateExtension(candidate)) continue;

                if (scanned >= MAX_CANDIDATES) { candidateCapHit = true; break; }
                scanned++;

                // Direct (non-recursive) dependencies only: we want actual referrers,
                // not everything upstream of one.
                string[] deps = AssetDatabase.GetDependencies(candidate, false);
                for (int i = 0; i < deps.Length; i++)
                {
                    if (deps[i] != assetPath) continue;
                    referrers.Add(candidate);
                    break;
                }
                if (referrers.Count >= maxResults) break;
            }
            stopwatch.Stop();

            var sb = new StringBuilder();
            sb.AppendLine($"Assets under '{folder}' referencing '{assetPath}': {referrers.Count}");
            foreach (string r in referrers)
                sb.AppendLine($"  {r}");
            sb.AppendLine($"(scanned {scanned} candidate(s) in {stopwatch.ElapsedMilliseconds} ms)");
            if (referrers.Count >= maxResults)
                sb.AppendLine($"Stopped at max_results={maxResults}; more referrers may exist.");
            if (candidateCapHit)
                sb.AppendLine($"Candidate cap of {MAX_CANDIDATES} hit — narrow 'folder' to search the rest.");
            return sb.ToString();
        }

        private static string MissingScan(string inputJson)
        {
            SimpleJson.TryGetString(inputJson, "scope", out string scope);

            switch (scope)
            {
                case "scene":   return MissingScanScene(inputJson);
                case "prefabs": return MissingScanPrefabs(inputJson);
                default:
                    throw new ToolExecutionException("'scope' must be 'scene' or 'prefabs' for missing_scan.");
            }
        }

        private static string MissingScanScene(string inputJson)
        {
            SimpleJson.TryGetString(inputJson, "root_path", out string rootPath);

            var roots = new List<GameObject>();
            string label;
            if (!string.IsNullOrEmpty(rootPath))
            {
                GameObject rootGo = SceneObjects.FindByPath(rootPath);
                if (rootGo == null)
                    throw new ToolExecutionException($"root_path not found: '{rootPath}'");
                roots.Add(rootGo);
                label = $"subtree '{rootPath}'";
            }
            else if (PrefabStages.TryGetInfo(out var stageScene, out string stagePath, out _, out _))
            {
                roots.AddRange(stageScene.GetRootGameObjects());
                label = $"prefab stage '{stagePath}'";
            }
            else
            {
                // Every loaded scene, additive ones included.
                var sceneNames = new List<string>();
                int sceneCount = UnityEditor.SceneManagement.EditorSceneManager.sceneCount;
                for (int i = 0; i < sceneCount; i++)
                {
                    var scene = UnityEditor.SceneManagement.EditorSceneManager.GetSceneAt(i);
                    if (!scene.IsValid() || !scene.isLoaded) continue;
                    roots.AddRange(scene.GetRootGameObjects());
                    sceneNames.Add(scene.name);
                }
                label = sceneNames.Count == 1
                    ? $"scene '{sceneNames[0]}'"
                    : $"{sceneNames.Count} loaded scene(s) ({string.Join(", ", sceneNames.ToArray())})";
            }

            var findings = new List<string>();
            int objectsScanned = 0;
            foreach (var root in roots)
                ScanHierarchy(root.transform, findings, ref objectsScanned, null);

            return FormatFindings($"missing_scan of {label}", objectsScanned, findings);
        }

        private static string MissingScanPrefabs(string inputJson)
        {
            SimpleJson.TryGetString(inputJson, "folder", out string folder);
            if (string.IsNullOrEmpty(folder)) folder = "Assets";
            string folderPrefix = folder.TrimEnd('/') + "/";

            var findings = new List<string>();
            int objectsScanned = 0;
            int prefabsScanned = 0;

            foreach (string path in AssetDatabase.GetAllAssetPaths())
            {
                if (!path.StartsWith(folderPrefix, StringComparison.Ordinal)) continue;
                if (!path.EndsWith(".prefab", StringComparison.OrdinalIgnoreCase)) continue;
                if (findings.Count >= MAX_FINDINGS) break;

                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null) continue;
                prefabsScanned++;
                ScanHierarchy(prefab.transform, findings, ref objectsScanned, path);
            }

            return FormatFindings($"missing_scan of {prefabsScanned} prefab(s) under '{folder}'",
                                  objectsScanned, findings);
        }

        /// <summary>Recursively checks one hierarchy for missing scripts and dangling object references.</summary>
        private static void ScanHierarchy(Transform t, List<string> findings, ref int objectsScanned, string assetContext)
        {
            if (findings.Count >= MAX_FINDINGS) return;
            objectsScanned++;

            GameObject go = t.gameObject;
            string where = assetContext != null
                ? $"{assetContext} :: {RelativePath(go)}"
                : SceneObjects.GetPath(go);

            int missingScripts = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(go);
            if (missingScripts > 0)
                findings.Add($"MISSING SCRIPT x{missingScripts}: {where}");

            foreach (var component in go.GetComponents<Component>())
            {
                if (component == null) continue; // counted above
                var so = new SerializedObject(component);
                var prop = so.GetIterator();
                bool enterChildren = true;
                while (prop.Next(enterChildren))
                {
                    enterChildren = true;
                    if (prop.propertyType != SerializedPropertyType.ObjectReference) continue;
                    // A null reference that still carries an instance id is a dangling
                    // reference — the target was deleted or its script/asset is gone.
                    if (prop.objectReferenceValue == null && prop.objectReferenceInstanceIDValue != 0)
                    {
                        findings.Add($"DANGLING REF: {where} <{component.GetType().Name}>.{prop.propertyPath}");
                        if (findings.Count >= MAX_FINDINGS) return;
                    }
                }
            }

            for (int i = 0; i < t.childCount; i++)
                ScanHierarchy(t.GetChild(i), findings, ref objectsScanned, assetContext);
        }

        /// <summary>Path of an object inside a loaded prefab asset, relative to its own root.</summary>
        private static string RelativePath(GameObject go)
        {
            string p = go.name;
            var t = go.transform.parent;
            while (t != null)
            {
                p = t.name + "/" + p;
                t = t.parent;
            }
            return p;
        }

        private static string FormatFindings(string header, int objectsScanned, List<string> findings)
        {
            var sb = new StringBuilder();
            sb.AppendLine($"{header}: {findings.Count} finding(s) across {objectsScanned} GameObject(s).");
            foreach (string f in findings)
                sb.AppendLine($"  {f}");
            if (findings.Count >= MAX_FINDINGS)
                sb.AppendLine($"... stopped at {MAX_FINDINGS} findings; fix and re-run for the rest.");
            if (findings.Count == 0)
                sb.AppendLine("  (clean)");
            return sb.ToString();
        }

        private static string GuidToPath(string inputJson)
        {
            SimpleJson.TryGetString(inputJson, "guid", out string guid);
            if (string.IsNullOrEmpty(guid))
                throw new ToolExecutionException("'guid' is required for guid_to_path.");
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (string.IsNullOrEmpty(path))
                throw new ToolExecutionException($"No asset found for GUID '{guid}'.");
            return $"{guid} -> {path}";
        }

        private static string PathToGuid(string inputJson)
        {
            string assetPath = RequireExistingAsset(inputJson);
            string guid = AssetDatabase.AssetPathToGUID(assetPath);
            if (string.IsNullOrEmpty(guid))
                throw new ToolExecutionException($"No GUID found for '{assetPath}'.");
            return $"{assetPath} -> {guid}";
        }

        private static string RequireExistingAsset(string inputJson)
        {
            SimpleJson.TryGetString(inputJson, "asset_path", out string assetPath);
            if (string.IsNullOrEmpty(assetPath))
                throw new ToolExecutionException("'asset_path' is required.");
            if (AssetDatabase.LoadMainAssetAtPath(assetPath) == null)
                throw new ToolExecutionException($"Asset not found: '{assetPath}'");
            return assetPath;
        }

        private static bool HasCandidateExtension(string path)
        {
            foreach (string ext in CANDIDATE_EXTENSIONS)
                if (path.EndsWith(ext, StringComparison.OrdinalIgnoreCase))
                    return true;
            return false;
        }

        #endregion
    }
}
