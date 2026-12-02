// -----------------------------------------------------------------------------
// (c) Drop Bear Games 2026. All rights reserved.
// -----------------------------------------------------------------------------
using System;
using System.Collections.Generic;
using System.Text;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ClaudeCode.Unity.Editor
{
    internal sealed class HierarchyTool : IClaudeTool
    {
        public string Name => "get_hierarchy";
        public string Description =>
            "Return the scene hierarchy as an indented text tree showing GameObject names, active " +
            "state, tag, and (optionally) attached component types. " +
            "Optional filters: 'root_path' limits output to one object's subtree; 'name_contains' " +
            "(case-insensitive) keeps only objects whose name matches PLUS their ancestors; " +
            "'with_component' keeps only objects carrying that component type (simple or fully-" +
            "qualified name, matched like component_action) PLUS their ancestors. When both name and " +
            "component filters are given, an object must satisfy BOTH to count as a match. " +
            "Sibling collapsing is ON by default (pass collapse=false to disable): when more than 5 " +
            "consecutive siblings share the same base name (a trailing ' (N)' or trailing digits are " +
            "ignored) AND the same component set, the first is shown followed by a single " +
            "'<name> (xN more similar siblings collapsed)' line, so cloned props don't drown the tree.";

        public InputSchema Schema => new InputSchema
        {
            Properties = new Dictionary<string, PropertyDef>
            {
                { "max_depth",       PropertyDef.Int("Maximum depth to traverse (default 5, max 20). Depth is measured from the traversal root ('root_path' if given, else the scene roots).") },
                { "show_components", PropertyDef.Bool("Include component list for each object (default false).") },
                { "root_path",       PropertyDef.String("Optional hierarchy path (e.g. 'Canvas/Panel'); when set, only that object and its subtree are returned.") },
                { "name_contains",   PropertyDef.String("Optional case-insensitive name filter. Only objects whose name contains this text (and their ancestors) are shown.") },
                { "with_component",  PropertyDef.String("Optional component type name (simple or fully-qualified, e.g. 'Camera'). Only objects with that component (and their ancestors) are shown.") },
                { "collapse",        PropertyDef.Bool("Collapse runs of >5 similar consecutive siblings into one summary line (default true).") }
            },
            Required = new List<string>()
        };

        // Caps the tree so one huge scene can't flood the MCP client's context window.
        private const int MAX_NODES = 2000;

        // A run of MORE THAN this many similar consecutive siblings collapses to one summary line.
        private const int COLLAPSE_THRESHOLD = 5;

        public string Execute(string inputJson)
        {
            SimpleJson.TryGetInt(inputJson, "max_depth", out int maxDepth);
            SimpleJson.TryGetBool(inputJson, "show_components", out bool showComponents);
            SimpleJson.TryGetString(inputJson, "root_path", out string rootPath);
            SimpleJson.TryGetString(inputJson, "name_contains", out string nameContains);
            SimpleJson.TryGetString(inputJson, "with_component", out string withComponent);

            // collapse defaults to true — only turned off when the key is present and false.
            bool collapse = true;
            if (SimpleJson.TryGetBool(inputJson, "collapse", out bool collapseArg))
                collapse = collapseArg;

            if (maxDepth <= 0)  maxDepth = 5;
            if (maxDepth > 20)  maxDepth = 20;

            // Empty strings mean "no filter".
            if (string.IsNullOrEmpty(nameContains)) nameContains = null;
            if (string.IsNullOrEmpty(withComponent)) withComponent = null;

            // Resolve the component type name to a canonical form (simple + full) once, and fail
            // early if it names nothing — matched the way component_action matches (Name/FullName).
            string compSimpleName = null;
            string compFullName   = null;
            if (withComponent != null)
            {
                Type compType = SceneObjects.FindType(withComponent);
                if (compType != null)
                {
                    compSimpleName = compType.Name;
                    compFullName   = compType.FullName;
                }
                else
                {
                    // Not a resolvable type — still allow a literal match against component type
                    // names so a slightly-off query degrades gracefully rather than erroring.
                    compSimpleName = withComponent;
                    compFullName   = withComponent;
                }
            }

            var sb = new StringBuilder();

            // Group the roots to walk under per-group header lines: the open prefab
            // stage takes over entirely; a root_path pins one subtree; otherwise
            // EVERY loaded scene is walked (additive scenes included) with its own
            // 'Scene:' header so multi-scene setups read unambiguously.
            var groups = new List<KeyValuePair<string, List<GameObject>>>();
            bool inStage = PrefabStages.TryGetInfo(
                out var stageScene, out string stageAssetPath, out _, out _);
            if (!string.IsNullOrEmpty(rootPath))
            {
                GameObject rootGo = SceneObjects.FindByPath(rootPath);
                if (rootGo == null)
                    throw new ToolExecutionException($"root_path not found: '{rootPath}'");
                string header = inStage && rootGo.scene == stageScene
                    ? $"Prefab Stage: {stageAssetPath}\nSubtree: {rootPath}"
                    : $"Scene: {rootGo.scene.name} ({rootGo.scene.path})\nSubtree: {rootPath}";
                groups.Add(new KeyValuePair<string, List<GameObject>>(header,
                    new List<GameObject> { rootGo }));
            }
            else if (inStage)
            {
                groups.Add(new KeyValuePair<string, List<GameObject>>(
                    $"Prefab Stage: {stageAssetPath}",
                    new List<GameObject>(stageScene.GetRootGameObjects())));
            }
            else
            {
                var active = EditorSceneManager.GetActiveScene();
                for (int i = 0; i < EditorSceneManager.sceneCount; i++)
                {
                    var scene = EditorSceneManager.GetSceneAt(i);
                    if (!scene.IsValid() || !scene.isLoaded) continue;
                    string mark = scene == active ? "[active]" : "[additive]";
                    groups.Add(new KeyValuePair<string, List<GameObject>>(
                        $"Scene: {scene.name} ({scene.path}) {mark}",
                        new List<GameObject>(scene.GetRootGameObjects())));
                }
            }

            bool filterActive = nameContains != null || compSimpleName != null;

            // When filtering, precompute the set of objects to render: every match plus all its
            // ancestors up to the traversal root. Nodes not in the set are skipped entirely.
            HashSet<GameObject> include = null;
            if (filterActive)
            {
                include = new HashSet<GameObject>();
                bool anyMatch = false;
                foreach (var group in groups)
                    foreach (var root in group.Value)
                        anyMatch |= ComputeInclude(root, nameContains, compSimpleName, compFullName, include);

                if (!anyMatch)
                {
                    sb.AppendLine("(no objects matched the given filters)");
                    return sb.ToString();
                }
            }

            int budget = MAX_NODES;
            foreach (var group in groups)
            {
                sb.AppendLine(group.Key);
                bool budgetExhausted = false;
                foreach (var root in group.Value)
                {
                    if (include != null && !include.Contains(root)) continue;
                    if (!WriteObject(sb, root, 0, maxDepth, showComponents, collapse, include, ref budget))
                    {
                        budgetExhausted = true;
                        break;
                    }
                }
                if (budgetExhausted) break;
            }

            if (budget <= 0)
                sb.AppendLine($"... truncated at {MAX_NODES} GameObjects. " +
                              "Lower max_depth, filter with name_contains/with_component, or inspect a " +
                              "subtree with root_path or gameobject_action/component_action instead.");

            return sb.ToString();
        }

        #region Private Methods

        /// <summary>
        /// Marks <paramref name="go"/> for rendering if it (or any descendant) matches the filters,
        /// adding every ancestor of a match along the way. Returns true if the subtree contains a match.
        /// </summary>
        private static bool ComputeInclude(GameObject go, string nameContains, string compSimpleName,
                                           string compFullName, HashSet<GameObject> include)
        {
            bool anyDescendant = false;
            Transform t = go.transform;
            for (int i = 0; i < t.childCount; i++)
                anyDescendant |= ComputeInclude(t.GetChild(i).gameObject, nameContains, compSimpleName, compFullName, include);

            bool selfMatches = Matches(go, nameContains, compSimpleName, compFullName);

            // A matched node's own descendants are NOT auto-included (we render matches + ancestors
            // only), but ancestors of any match are pulled in via the propagating return value.
            if (selfMatches || anyDescendant)
            {
                include.Add(go);
                return true;
            }
            return false;
        }

        /// <summary>Applies the (AND-combined) name and component filters to a single object.</summary>
        private static bool Matches(GameObject go, string nameContains, string compSimpleName, string compFullName)
        {
            if (nameContains != null &&
                go.name.IndexOf(nameContains, StringComparison.OrdinalIgnoreCase) < 0)
                return false;

            if (compSimpleName != null && !HasComponent(go, compSimpleName, compFullName))
                return false;

            return true;
        }

        /// <summary>True if the object carries a component whose Name or FullName matches — same rule as component_action.</summary>
        private static bool HasComponent(GameObject go, string simpleName, string fullName)
        {
            var comps = go.GetComponents<Component>();
            foreach (var c in comps)
            {
                if (c == null) continue;
                Type ct = c.GetType();
                if (ct.Name == simpleName || ct.FullName == fullName)
                    return true;
            }
            return false;
        }

        /// <summary>Returns false once the node budget is exhausted so callers stop walking.</summary>
        private static bool WriteObject(StringBuilder sb, GameObject go, int depth, int maxDepth,
                                        bool showComps, bool collapse, HashSet<GameObject> include, ref int budget)
        {
            if (budget <= 0) return false;
            budget--;

            string indent  = new string(' ', depth * 2);
            string active  = go.activeSelf ? "" : " [inactive]";
            string tag     = go.tag != "Untagged" ? $" [{go.tag}]" : "";
            sb.AppendLine($"{indent}{go.name}{active}{tag}");

            if (showComps)
            {
                var comps = go.GetComponents<Component>();
                foreach (var c in comps)
                {
                    if (c == null) continue;
                    string typeName = c.GetType().Name;
                    if (typeName != "Transform")
                        sb.AppendLine($"{indent}  <{typeName}>");
                }
            }

            if (depth >= maxDepth) return true;

            // Gather the children we will actually render (respecting the include set when filtering).
            Transform t = go.transform;
            var visible = new List<GameObject>(t.childCount);
            for (int i = 0; i < t.childCount; i++)
            {
                GameObject child = t.GetChild(i).gameObject;
                if (include != null && !include.Contains(child)) continue;
                visible.Add(child);
            }

            string childIndent = new string(' ', (depth + 1) * 2);

            int idx = 0;
            while (idx < visible.Count)
            {
                if (budget <= 0) return false;
                GameObject child = visible[idx];

                if (collapse)
                {
                    string baseName = NormalizeBaseName(child.name);
                    string sig      = ComponentSignature(child);

                    // Extend a run of consecutive (in render order) siblings sharing base name + signature.
                    int j = idx + 1;
                    while (j < visible.Count &&
                           NormalizeBaseName(visible[j].name) == baseName &&
                           ComponentSignature(visible[j]) == sig)
                        j++;

                    int runLen = j - idx;
                    if (runLen > COLLAPSE_THRESHOLD)
                    {
                        // Render the first representative in full (including its own subtree)...
                        if (!WriteObject(sb, child, depth + 1, maxDepth, showComps, collapse, include, ref budget))
                            return false;

                        // ...then one summary line standing in for the remaining N clones.
                        if (budget <= 0) return false;
                        budget--;
                        sb.AppendLine($"{childIndent}{baseName} (x{runLen - 1} more similar siblings collapsed)");

                        idx = j;
                        continue;
                    }
                }

                if (!WriteObject(sb, child, depth + 1, maxDepth, showComps, collapse, include, ref budget))
                    return false;
                idx++;
            }

            return true;
        }

        /// <summary>
        /// Strips a Unity-style clone suffix so cloned siblings share a base name:
        /// a trailing " (N)" (e.g. "Tree (3)" → "Tree"), or failing that a trailing run of digits
        /// (e.g. "Tree3" → "Tree"). Non-numeric suffixes like "(Clone)" are left intact — identical
        /// clone names already collapse on their own.
        /// </summary>
        private static string NormalizeBaseName(string name)
        {
            if (string.IsNullOrEmpty(name)) return name;
            string s = name.TrimEnd();

            // Trailing " (N)" pattern.
            if (s.Length > 0 && s[s.Length - 1] == ')')
            {
                int open = s.LastIndexOf('(');
                if (open > 0)
                {
                    bool allDigits = true;
                    int inner = open + 1;
                    int innerEnd = s.Length - 1;
                    if (inner >= innerEnd) allDigits = false; // empty "()"
                    for (int i = inner; i < innerEnd && allDigits; i++)
                        if (!char.IsDigit(s[i])) allDigits = false;

                    if (allDigits)
                        return s.Substring(0, open).TrimEnd();
                }
            }

            // Otherwise strip a trailing run of digits.
            int end = s.Length;
            while (end > 0 && char.IsDigit(s[end - 1])) end--;
            if (end > 0 && end < s.Length)
                return s.Substring(0, end).TrimEnd();

            return s;
        }

        /// <summary>
        /// A stable, order-independent signature of the object's component set, used to decide
        /// whether cloned siblings are "the same". Includes every component type (Transform vs
        /// RectTransform is meaningful), sorted so declaration order does not matter.
        /// </summary>
        private static string ComponentSignature(GameObject go)
        {
            var comps = go.GetComponents<Component>();
            var names = new List<string>(comps.Length);
            foreach (var c in comps)
            {
                if (c == null) { names.Add("<missing>"); continue; }
                names.Add(c.GetType().Name);
            }
            names.Sort(StringComparer.Ordinal);
            return string.Join(",", names.ToArray());
        }

        #endregion
    }
}
