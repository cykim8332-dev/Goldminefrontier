// -----------------------------------------------------------------------------
// (c) Drop Bear Games 2026. All rights reserved.
// -----------------------------------------------------------------------------
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace ClaudeCode.Unity.Editor
{
    internal sealed class GameObjectTool : IClaudeTool
    {
        public string Name => "gameobject_action";
        public string Description =>
            "Perform actions on GameObjects in the active scene: create, destroy, rename, set active state, " +
            "add a component, set transform position/rotation/scale, or restructure the hierarchy " +
            "(reparent, set sibling order, duplicate, instantiate a prefab, unpack a prefab instance). " +
            "All destructive operations are registered with Undo.";

        public InputSchema Schema => new InputSchema
        {
            Properties = new Dictionary<string, PropertyDef>
            {
                { "action", PropertyDef.StringEnum(
                    "Action to perform.",
                    "create", "destroy", "rename", "set_active", "add_component",
                    "set_position", "set_rotation", "set_scale", "get_info",
                    "reparent", "set_sibling_index", "duplicate", "instantiate_prefab",
                    "unpack_prefab", "unpack_prefab_completely") },
                { "path",           PropertyDef.String("Hierarchy path to the target object, e.g. 'Canvas/Panel/Button'. Use '/' separators.") },
                { "name",           PropertyDef.String("New name for 'create', 'rename', 'duplicate' or 'instantiate_prefab'.") },
                { "parent_path",    PropertyDef.String("Hierarchy path of the parent for 'create', 'reparent' or 'instantiate_prefab' (empty/omitted = scene root).") },
                { "component_type", PropertyDef.String("Fully-qualified or simple component type name for 'add_component', e.g. 'UnityEngine.BoxCollider'.") },
                { "active",         PropertyDef.Bool("Active state for 'set_active'.") },
                { "x", PropertyDef.String("X component as string (float) for transform actions.") },
                { "y", PropertyDef.String("Y component as string (float) for transform actions.") },
                { "z", PropertyDef.String("Z component as string (float) for transform actions.") },
                { "world_position_stays", PropertyDef.Bool("For 'reparent': keep the world position when changing parent (default true).") },
                { "sibling_index",  PropertyDef.Int("Target index among siblings for 'set_sibling_index' (0 = first).") },
                { "asset_path",     PropertyDef.String("Prefab asset path for 'instantiate_prefab', e.g. 'Assets/Prefabs/Enemy.prefab'.") },
                { "scene",          PropertyDef.String("For 'create': name of a loaded scene to create in (default: active scene). Must match parent_path's scene when both are given; not allowed while a prefab stage is open.") }
            },
            Required = new List<string> { "action" }
        };

        public string Execute(string inputJson)
        {
            SimpleJson.TryGetString(inputJson, "action", out string action);

            switch (action)
            {
                case "create":
                    return Create(inputJson);
                case "destroy":
                    return Destroy(inputJson);
                case "rename":
                    return Rename(inputJson);
                case "set_active":
                    return SetActive(inputJson);
                case "add_component":
                    return AddComponent(inputJson);
                case "set_position":
                    return SetTransform(inputJson, TransformField.Position);
                case "set_rotation":
                    return SetTransform(inputJson, TransformField.Rotation);
                case "set_scale":
                    return SetTransform(inputJson, TransformField.Scale);
                case "get_info":
                    return GetInfo(inputJson);
                case "reparent":
                    return Reparent(inputJson);
                case "set_sibling_index":
                    return SetSiblingIndex(inputJson);
                case "duplicate":
                    return Duplicate(inputJson);
                case "instantiate_prefab":
                    return InstantiatePrefab(inputJson);
                case "unpack_prefab":
                    return UnpackPrefab(inputJson, PrefabUnpackMode.OutermostRoot);
                case "unpack_prefab_completely":
                    return UnpackPrefab(inputJson, PrefabUnpackMode.Completely);
                default:
                    throw new ToolExecutionException($"Unknown action '{action}'.");
            }
        }

        private static string Reparent(string inputJson)
        {
            var go = RequireObject(inputJson);
            SimpleJson.TryGetString(inputJson, "parent_path", out string parentPath);
            bool worldStays = true;
            if (SimpleJson.TryGetBool(inputJson, "world_position_stays", out bool wps)) worldStays = wps;

            Transform newParent = null;
            if (!string.IsNullOrEmpty(parentPath))
            {
                var parent = FindByPath(parentPath);
                if (parent == null)
                    throw new ToolExecutionException($"Parent not found: '{parentPath}'");
                if (parent.transform == go.transform || parent.transform.IsChildOf(go.transform))
                    throw new ToolExecutionException("Cannot parent an object to itself or to one of its own children.");
                newParent = parent.transform;
            }

            Undo.SetTransformParent(go.transform, newParent, $"Reparent {go.name}");
            if (!worldStays)
            {
                Undo.RecordObject(go.transform, "Reset local transform");
                go.transform.localPosition = Vector3.zero;
                go.transform.localRotation = Quaternion.identity;
            }
            string dest = newParent == null ? "<scene root>" : GetPath(newParent.gameObject);
            return $"Reparented '{go.name}' under '{dest}' (now at '{GetPath(go)}', worldPositionStays={worldStays})";
        }

        private static string SetSiblingIndex(string inputJson)
        {
            var go = RequireObject(inputJson);
            if (!SimpleJson.TryGetInt(inputJson, "sibling_index", out int index))
                throw new ToolExecutionException("'sibling_index' (integer) is required for set_sibling_index.");

            int siblingCount = go.transform.parent != null
                ? go.transform.parent.childCount
                : go.scene.rootCount;
            index = Mathf.Clamp(index, 0, Mathf.Max(0, siblingCount - 1));

            Undo.RegisterFullObjectHierarchyUndo(go, $"Set sibling index of {go.name}");
            go.transform.SetSiblingIndex(index);
            return $"'{go.name}' sibling index set to {go.transform.GetSiblingIndex()} (of {siblingCount})";
        }

        private static string Duplicate(string inputJson)
        {
            var source = RequireObject(inputJson);
            SimpleJson.TryGetString(inputJson, "name", out string newName);

            var copy = CreateInScene(source.scene, () => UnityEngine.Object.Instantiate(source, source.transform.parent));
            copy.name = string.IsNullOrEmpty(newName) ? source.name : newName;   // strip "(Clone)"
            copy.transform.SetSiblingIndex(source.transform.GetSiblingIndex() + 1);
            Undo.RegisterCreatedObjectUndo(copy, $"Duplicate {source.name}");
            return $"Duplicated '{GetPath(source)}' as '{GetPath(copy)}'";
        }

        private static string InstantiatePrefab(string inputJson)
        {
            SimpleJson.TryGetString(inputJson, "asset_path", out string assetPath);
            if (string.IsNullOrEmpty(assetPath))
                throw new ToolExecutionException("'asset_path' is required for instantiate_prefab.");

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
            if (prefab == null)
                throw new ToolExecutionException($"Prefab not found at '{assetPath}'.");

            SimpleJson.TryGetString(inputJson, "parent_path", out string parentPath);
            var parent = string.IsNullOrEmpty(parentPath) ? null : FindByPath(parentPath);

            // PrefabUtility (not Object.Instantiate) so the scene instance keeps its prefab link.
            var instance = CreateInScene(parent != null ? parent.scene : default,
                () => PrefabUtility.InstantiatePrefab(prefab) as GameObject);
            if (instance == null)
                throw new ToolExecutionException($"Failed to instantiate prefab '{assetPath}'.");
            Undo.RegisterCreatedObjectUndo(instance, $"Instantiate {prefab.name}");

            if (!string.IsNullOrEmpty(parentPath))
            {
                if (parent == null)
                    throw new ToolExecutionException($"Parent not found: '{parentPath}' (prefab was instantiated at scene root).");
                Undo.SetTransformParent(instance.transform, parent.transform, "Parent prefab instance");
            }

            SimpleJson.TryGetString(inputJson, "name", out string newName);
            if (!string.IsNullOrEmpty(newName))
            {
                instance.name = newName;
                // Without this the name is not a recorded override, and the next prefab
                // merge (e.g. apply_property) silently restores the asset's name.
                PrefabUtility.RecordPrefabInstancePropertyModifications(instance);
            }

            return $"Instantiated prefab '{assetPath}' as '{GetPath(instance)}' (prefab link kept)";
        }

        // Mirrors the hierarchy right-click "Unpack Prefab" / "Unpack Prefab Completely".
        // OutermostRoot unpacks one level (nested prefabs stay linked); Completely unpacks
        // the whole tree. Always targets the outermost prefab-instance root so passing a
        // child still unpacks the instance it belongs to.
        private static string UnpackPrefab(string inputJson, PrefabUnpackMode mode)
        {
            var go = RequireObject(inputJson);
            if (!PrefabUtility.IsPartOfPrefabInstance(go))
                throw new ToolExecutionException($"'{GetPath(go)}' is not part of a prefab instance; nothing to unpack.");

            var root = PrefabUtility.GetOutermostPrefabInstanceRoot(go);
            if (root == null) root = go;
            string path = GetPath(root);
            // InteractionMode.UserAction registers the operation with Undo itself.
            PrefabUtility.UnpackPrefabInstance(root, mode, InteractionMode.UserAction);
            return $"Unpacked prefab instance '{path}' (mode={mode})";
        }

        private static string Create(string inputJson)
        {
            SimpleJson.TryGetString(inputJson, "name", out string name);
            SimpleJson.TryGetString(inputJson, "parent_path", out string parentPath);
            SimpleJson.TryGetString(inputJson, "scene", out string sceneName);

            if (string.IsNullOrEmpty(name)) name = "New GameObject";

            // Resolve the target scene up front so a bad request creates nothing.
            var targetScene = default(UnityEngine.SceneManagement.Scene);
            bool hasTargetScene = false;
            if (!string.IsNullOrEmpty(sceneName))
            {
                if (PrefabStages.IsOpen)
                    throw new ToolExecutionException(
                        "'scene' cannot be used while a prefab stage is open — creations go into the stage.");
                targetScene = UnityEngine.SceneManagement.SceneManager.GetSceneByName(sceneName);
                if (!targetScene.IsValid() || !targetScene.isLoaded)
                {
                    var loaded = new List<string>();
                    for (int i = 0; i < UnityEngine.SceneManagement.SceneManager.sceneCount; i++)
                    {
                        var s = UnityEngine.SceneManagement.SceneManager.GetSceneAt(i);
                        if (s.IsValid() && s.isLoaded) loaded.Add(s.name);
                    }
                    throw new ToolExecutionException(
                        $"No loaded scene named '{sceneName}'. Loaded: {string.Join(", ", loaded.ToArray())}");
                }
                hasTargetScene = true;
            }

            GameObject parent = null;
            if (!string.IsNullOrEmpty(parentPath))
            {
                parent = FindByPath(parentPath);
                if (hasTargetScene)
                {
                    // With an explicit scene, a bad parent must not silently change placement.
                    if (parent == null)
                        throw new ToolExecutionException($"Parent not found: '{parentPath}'");
                    if (parent.scene != targetScene)
                        throw new ToolExecutionException(
                            $"Parent '{parentPath}' is in scene '{parent.scene.name}', not '{sceneName}'. " +
                            "Omit 'scene' (the parent decides it) or pick a parent in that scene.");
                }
            }

            var destScene = hasTargetScene ? targetScene : parent != null ? parent.scene : default;
            var go = CreateInScene(destScene, () => new GameObject(name));
            Undo.RegisterCreatedObjectUndo(go, $"Create {name}");

            if (hasTargetScene)
            {
                // Must run while go is still a scene ROOT (MoveGameObjectToScene requirement),
                // i.e. before any SetParent.
                if (go.scene != targetScene)
                    UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, targetScene);
                if (!Application.isPlaying)
                    UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(targetScene);
            }

            if (parent != null)
            {
                go.transform.SetParent(parent.transform, false);
            }
            else if (!hasTargetScene &&
                     PrefabStages.TryGetInfo(out var stageScene, out _, out GameObject stageRoot, out _))
            {
                // new GameObject() lands in the main scene even while a prefab stage is
                // open; parent it into the stage (prefabs need a single root anyway).
                // The undo-less SetParent does not dirty the stage scene, so mark it —
                // otherwise save_stage thinks there is nothing to save.
                go.transform.SetParent(stageRoot.transform, false);
                if (!Application.isPlaying)
                    UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(stageScene);
            }

            string sceneNote = hasTargetScene ? $" in scene '{sceneName}'" : "";
            return $"Created '{name}' at path '{GetPath(go)}'{sceneNote}";
        }

        private static string Destroy(string inputJson)
        {
            var go = RequireObject(inputJson);
            string path = GetPath(go);
            Undo.DestroyObjectImmediate(go);
            return $"Destroyed '{path}'";
        }

        private static string Rename(string inputJson)
        {
            var go = RequireObject(inputJson);
            SimpleJson.TryGetString(inputJson, "name", out string newName);
            if (string.IsNullOrEmpty(newName))
                throw new ToolExecutionException("'name' is required for rename.");
            Undo.RecordObject(go, $"Rename to {newName}");
            go.name = newName;
            return $"Renamed to '{newName}'";
        }

        private static string SetActive(string inputJson)
        {
            var go = RequireObject(inputJson);
            if (!SimpleJson.TryGetBool(inputJson, "active", out bool active))
                throw new ToolExecutionException("'active' (true/false) is required for set_active.");
            Undo.RecordObject(go, active ? "Activate" : "Deactivate");
            go.SetActive(active);
            return $"'{go.name}' active={active}";
        }

        private static string AddComponent(string inputJson)
        {
            var go = RequireObject(inputJson);
            SimpleJson.TryGetString(inputJson, "component_type", out string typeName);
            if (string.IsNullOrEmpty(typeName))
                throw new ToolExecutionException("'component_type' is required.");

            Type type = FindType(typeName);
            if (type == null)
                throw new ToolExecutionException($"Type not found: '{typeName}'");
            if (!typeof(Component).IsAssignableFrom(type))
                throw new ToolExecutionException($"'{typeName}' is not a Component and cannot be added to a GameObject.");

            Undo.AddComponent(go, type);
            return $"Added {type.Name} to '{go.name}'";
        }

        private enum TransformField { Position, Rotation, Scale }

        private static string SetTransform(string inputJson, TransformField field)
        {
            var go = RequireObject(inputJson);
            SimpleJson.TryGetString(inputJson, "x", out string xs);
            SimpleJson.TryGetString(inputJson, "y", out string ys);
            SimpleJson.TryGetString(inputJson, "z", out string zs);

            float x = ParseFloat(xs, 0f);
            float y = ParseFloat(ys, 0f);
            float z = ParseFloat(zs, 0f);

            Undo.RecordObject(go.transform, $"Set {field}");
            switch (field)
            {
                case TransformField.Position: go.transform.localPosition = new Vector3(x, y, z); break;
                case TransformField.Rotation: go.transform.localEulerAngles = new Vector3(x, y, z); break;
                case TransformField.Scale:    go.transform.localScale    = new Vector3(x, y, z); break;
            }
            return $"'{go.name}' {field} set to ({x}, {y}, {z})";
        }

        private static string GetInfo(string inputJson)
        {
            var go = RequireObject(inputJson);
            var sb = new System.Text.StringBuilder();
            sb.AppendLine($"Name: {go.name}");
            sb.AppendLine($"Active: {go.activeSelf}");
            sb.AppendLine($"Tag: {go.tag}");
            sb.AppendLine($"Layer: {LayerMask.LayerToName(go.layer)}");
            sb.AppendLine($"Position: {go.transform.localPosition}");
            sb.AppendLine($"Rotation: {go.transform.localEulerAngles}");
            sb.AppendLine($"Scale: {go.transform.localScale}");
            sb.AppendLine("Components:");
            foreach (var c in go.GetComponents<Component>())
                if (c != null) sb.AppendLine($"  {c.GetType().FullName}");
            return sb.ToString();
        }

        private static GameObject RequireObject(string inputJson) => SceneObjects.Require(inputJson);

        private static GameObject FindByPath(string path) => SceneObjects.FindByPath(path);

        private static string GetPath(GameObject go) => SceneObjects.GetPath(go);

        private static Type FindType(string name) => SceneObjects.FindType(name);

        // new GameObject() and Instantiate land in the ACTIVE scene, which marks it dirty
        // even when the object is moved on straight away. Creating with the destination
        // scene briefly active keeps every other scene clean. Preview (prefab stage)
        // scenes cannot be made active, so those fall through to the old behaviour.
        private static T CreateInScene<T>(UnityEngine.SceneManagement.Scene scene, Func<T> create)
        {
            var active = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if (!scene.IsValid() || !scene.isLoaded || scene == active ||
                UnityEditor.SceneManagement.EditorSceneManager.IsPreviewScene(scene))
                return create();

            UnityEngine.SceneManagement.SceneManager.SetActiveScene(scene);
            try
            {
                return create();
            }
            finally
            {
                UnityEngine.SceneManagement.SceneManager.SetActiveScene(active);
            }
        }

        private static float ParseFloat(string s, float fallback)
        {
            if (string.IsNullOrEmpty(s)) return fallback;
            return float.TryParse(s, System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture, out float v) ? v : fallback;
        }
    }
}
