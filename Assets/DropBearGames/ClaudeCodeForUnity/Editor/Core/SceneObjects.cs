// -----------------------------------------------------------------------------
// (c) Drop Bear Games 2026. All rights reserved.
// -----------------------------------------------------------------------------
using System;
using System.Collections.Generic;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ClaudeCode.Unity.Editor
{
    /// <summary>
    /// Scene-object and type lookup shared by the GameObject/Component/Asset tools.
    /// Previously each tool carried its own copy of these helpers; keeping them here
    /// means duplicate-name handling and bug fixes apply to every tool at once.
    /// </summary>
    internal static class SceneObjects
    {
        // Type lookups scan every loaded assembly; cache results (including misses —
        // no new types can appear without a domain reload, which resets this).
        private static readonly Dictionary<string, Type> _typeCache = new Dictionary<string, Type>(StringComparer.Ordinal);

        /// <summary>
        /// Reads the 'path' argument and resolves it to a GameObject, throwing a
        /// client-visible error when missing or not found.
        /// </summary>
        public static GameObject Require(string inputJson)
        {
            SimpleJson.TryGetString(inputJson, "path", out string path);
            if (string.IsNullOrEmpty(path))
                throw new ToolExecutionException("'path' is required.");
            var go = FindByPath(path);
            if (go == null)
                throw new ToolExecutionException($"GameObject not found: '{path}'");
            return go;
        }

        /// <summary>
        /// Resolves the 'component_type' / 'component_index' arguments to a component
        /// on the given object — the shared addressing scheme of component_action and
        /// prefab_action, so both tools name the same component the same way.
        /// </summary>
        public static Component RequireComponent(GameObject go, string inputJson)
        {
            SimpleJson.TryGetString(inputJson, "component_type", out string typeName);
            if (string.IsNullOrEmpty(typeName))
                throw new ToolExecutionException("'component_type' is required (use 'list' to see what is on the object).");
            SimpleJson.TryGetInt(inputJson, "component_index", out int wantIndex);

            int seen = 0;
            foreach (Component c in go.GetComponents<Component>())
            {
                if (c == null) continue;
                Type t = c.GetType();
                if (t.Name != typeName && t.FullName != typeName) continue;
                if (seen == wantIndex) return c;
                seen++;
            }
            throw new ToolExecutionException(
                seen == 0
                    ? $"No '{typeName}' component on '{go.name}'. Use action 'list' to see components."
                    : $"'{go.name}' has only {seen} '{typeName}' component(s); component_index {wantIndex} not found.");
        }

        /// <summary>
        /// Resolves a 'Root/Child/Leaf' hierarchy path. Search order: (1) the open
        /// prefab stage's scene (FIRST, so a same-named main-scene object can never
        /// shadow stage content); (2) the GameObject.Find fast path (all loaded
        /// scenes, active objects only); (3) the active scene's roots; (4) every
        /// other loaded scene's roots (additive scenes). The manual root walks find
        /// INACTIVE objects too, which GameObject.Find ignores. LAST RESORT: when
        /// nothing matched and the path has 2+ segments, a leading segment equal to
        /// a loaded scene's NAME is stripped and only that scene is searched
        /// ('SceneName/Root/Child') — note a root OBJECT named like a scene shadows
        /// this, since unprefixed resolution always wins. When several siblings
        /// share a name, the FIRST match wins; disambiguate by renaming or
        /// restructuring before targeting such objects.
        /// </summary>
        public static GameObject FindByPath(string path)
        {
            if (string.IsNullOrEmpty(path)) return null;

            string[] parts = path.Split('/');

            if (PrefabStages.TryGetInfo(out var stageScene, out _, out _, out _))
            {
                var inStage = FindInScene(stageScene, parts);
                if (inStage != null) return inStage;
            }

            var fast = GameObject.Find(path);
            if (fast != null) return fast;

            var active = EditorSceneManager.GetActiveScene();
            var inActive = FindInScene(active, parts);
            if (inActive != null) return inActive;

            // Additively loaded scenes.
            for (int i = 0; i < EditorSceneManager.sceneCount; i++)
            {
                var scene = EditorSceneManager.GetSceneAt(i);
                if (!scene.IsValid() || !scene.isLoaded || scene == active) continue;
                var found = FindInScene(scene, parts);
                if (found != null) return found;
            }

            // 'SceneName/Root/Child' prefix, only as a last resort.
            if (parts.Length >= 2)
            {
                for (int i = 0; i < EditorSceneManager.sceneCount; i++)
                {
                    var scene = EditorSceneManager.GetSceneAt(i);
                    if (!scene.IsValid() || !scene.isLoaded || scene.name != parts[0]) continue;
                    var rest = new string[parts.Length - 1];
                    Array.Copy(parts, 1, rest, 0, rest.Length);
                    return FindInScene(scene, rest);
                }
            }

            return null;
        }

        /// <summary>Walks one scene's roots for a split hierarchy path (inactive objects included).</summary>
        private static GameObject FindInScene(UnityEngine.SceneManagement.Scene scene, string[] parts)
        {
            if (!scene.IsValid()) return null;

            foreach (var root in scene.GetRootGameObjects())
            {
                if (root.name != parts[0]) continue;
                Transform current = root.transform;
                bool ok = true;
                for (int i = 1; i < parts.Length && ok; i++)
                {
                    Transform next = current.Find(parts[i]);
                    if (next == null) { ok = false; break; }
                    current = next;
                }
                if (ok) return current.gameObject;
            }
            return null;
        }

        /// <summary>Builds the full 'Root/Child/Leaf' hierarchy path of a GameObject.</summary>
        public static string GetPath(GameObject go)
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

        /// <summary>
        /// World-space bounds of an object for framing: the encapsulated bounds of all
        /// active child Renderers, else Colliders, else a small box at the transform
        /// position so framing always has something to aim at.
        /// </summary>
        public static Bounds ComputeBounds(GameObject go)
        {
            var renderers = go.GetComponentsInChildren<Renderer>(false);
            if (renderers.Length > 0)
            {
                Bounds b = renderers[0].bounds;
                for (int i = 1; i < renderers.Length; i++)
                    b.Encapsulate(renderers[i].bounds);
                return b;
            }

            var colliders = go.GetComponentsInChildren<Collider>(false);
            if (colliders.Length > 0)
            {
                Bounds b = colliders[0].bounds;
                for (int i = 1; i < colliders.Length; i++)
                    b.Encapsulate(colliders[i].bounds);
                return b;
            }

            return new Bounds(go.transform.position, Vector3.one * 2f);
        }

        /// <summary>
        /// Resolves a type by fully-qualified name first, then by simple name across all
        /// loaded assemblies. Results are cached for the lifetime of the domain.
        /// </summary>
        public static Type FindType(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            if (_typeCache.TryGetValue(name, out Type cached)) return cached;

            // Assembly-qualified names ("Ns.Type, AssemblyName") resolve directly.
            Type found = Type.GetType(name);
            if (found == null)
            {
                foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
                {
                    found = asm.GetType(name);
                    if (found != null) break;
                }
            }

            if (found == null)
            {
                // Unqualified search. Guard GetTypes() against assemblies with unloadable
                // types (ReflectionTypeLoadException) so the search still works.
                foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
                {
                    Type[] types;
                    try { types = asm.GetTypes(); }
                    catch (System.Reflection.ReflectionTypeLoadException ex) { types = Array.FindAll(ex.Types, x => x != null); }
                    catch (Exception) { continue; }

                    foreach (var t in types)
                        if (t != null && t.Name == name) { found = t; break; }
                    if (found != null) break;
                }
            }

            _typeCache[name] = found;
            return found;
        }
    }
}
