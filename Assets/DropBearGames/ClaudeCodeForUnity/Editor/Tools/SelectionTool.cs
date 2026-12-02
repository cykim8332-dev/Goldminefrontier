// -----------------------------------------------------------------------------
// (c) Drop Bear Games 2026. All rights reserved.
// -----------------------------------------------------------------------------
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace ClaudeCode.Unity.Editor
{
    internal sealed class SelectionTool : IClaudeTool
    {
        public string Name => "selection";
        public string Description =>
            "Read or change the editor Selection, ping objects in the Project/Hierarchy, and frame " +
            "objects in the Scene view. Actions: 'get' lists the current selection; 'set' selects the " +
            "given 'paths' (hierarchy paths like 'Canvas/Panel', or asset paths starting with 'Assets/' " +
            "or 'Packages/') atomically — if any entry fails to resolve, nothing is selected; 'clear' " +
            "empties the selection; 'ping' highlights one 'path'; 'frame' moves the Scene view camera " +
            "to an object (default: the current selection) and LEAVES it there — use take_screenshot's " +
            "frame_path instead when you only want a framed capture without moving the user's view. " +
            "Hierarchy paths resolve inside an open prefab stage first, then the active scene.";

        public InputSchema Schema => new InputSchema
        {
            Properties = new Dictionary<string, PropertyDef>
            {
                { "action", PropertyDef.StringEnum(
                    "Action to perform.", "get", "set", "clear", "ping", "frame") },
                { "paths", new PropertyDef {
                    Type = "array",
                    Description = "For 'set': array of hierarchy paths and/or asset paths to select." } },
                { "path", PropertyDef.String(
                    "For 'ping' and 'frame': a single hierarchy path or asset path. " +
                    "'frame' defaults to the current selection when omitted.") }
            },
            Required = new List<string> { "action" }
        };

        public string Execute(string inputJson)
        {
            SimpleJson.TryGetString(inputJson, "action", out string action);

            switch (action)
            {
                case "get":   return Get();
                case "set":   return Set(inputJson);
                case "clear": return Clear();
                case "ping":  return Ping(inputJson);
                case "frame": return Frame(inputJson);
                default: throw new ToolExecutionException($"Unknown action '{action}'.");
            }
        }

        #region Private Methods

        private static string Get()
        {
            var objects = Selection.objects;
            if (objects == null || objects.Length == 0)
                return "Selection is empty.";

            var sb = new StringBuilder();
            sb.AppendLine($"Selected ({objects.Length}):");
            foreach (var obj in objects)
                sb.AppendLine($"  {Describe(obj)}{(obj == Selection.activeObject ? "  [active]" : "")}");
            return sb.ToString();
        }

        private static string Set(string inputJson)
        {
            if (!SimpleJson.TryGetArrayJson(inputJson, "paths", out string pathsArray))
                throw new ToolExecutionException("'paths' is required for set and must be a JSON array of strings.");

            List<string> elements = SimpleJson.SplitTopLevelArrayElements(pathsArray);
            if (elements.Count == 0)
                throw new ToolExecutionException("'paths' must contain at least one path (use 'clear' to empty the selection).");

            // Atomic: resolve everything before touching Selection so a typo can't
            // leave a half-applied selection.
            var resolved = new List<Object>(elements.Count);
            var failures = new List<string>();
            foreach (string element in elements)
            {
                if (!SimpleJson.TryParseStringElement(element, out string path) || string.IsNullOrEmpty(path))
                {
                    failures.Add($"not a string: {element}");
                    continue;
                }
                Object obj = Resolve(path);
                if (obj == null) failures.Add(path);
                else resolved.Add(obj);
            }

            if (failures.Count > 0)
                throw new ToolExecutionException(
                    "Selection unchanged — could not resolve: " + string.Join("; ", failures.ToArray()));

            UserActivityMonitor.IgnoreNextSelectionChange();
            Selection.objects = resolved.ToArray();
            return $"Selected {resolved.Count} object(s). Active: {Describe(Selection.activeObject)}";
        }

        private static string Clear()
        {
            UserActivityMonitor.IgnoreNextSelectionChange();
            Selection.objects = new Object[0];
            return "Selection cleared.";
        }

        private static string Ping(string inputJson)
        {
            Object obj = RequireSingle(inputJson);
            EditorGUIUtility.PingObject(obj);
            return $"Pinged {Describe(obj)}";
        }

        private static string Frame(string inputJson)
        {
            SimpleJson.TryGetString(inputJson, "path", out string path);

            GameObject go;
            if (!string.IsNullOrEmpty(path))
            {
                go = SceneObjects.FindByPath(path);
                if (go == null)
                    throw new ToolExecutionException($"GameObject not found: '{path}' (frame works on scene objects, not assets).");
            }
            else
            {
                go = Selection.activeGameObject;
                if (go == null)
                    throw new ToolExecutionException("Nothing to frame: no 'path' given and no GameObject is selected.");
            }

            var sceneView = SceneView.lastActiveSceneView;
            if (sceneView == null)
                throw new ToolExecutionException("No Scene view is open to frame in.");

            Bounds bounds = SceneObjects.ComputeBounds(go);
            sceneView.Frame(bounds, true);
            sceneView.Repaint();
            return $"Framed '{SceneObjects.GetPath(go)}' in the Scene view (center {bounds.center}, size {bounds.size}).";
        }

        /// <summary>Asset paths load from the AssetDatabase; anything else is a hierarchy path.</summary>
        private static Object Resolve(string path)
        {
            if (path.StartsWith("Assets/") || path.StartsWith("Packages/"))
                return AssetDatabase.LoadMainAssetAtPath(path);
            return SceneObjects.FindByPath(path);
        }

        private static Object RequireSingle(string inputJson)
        {
            SimpleJson.TryGetString(inputJson, "path", out string path);
            if (string.IsNullOrEmpty(path))
                throw new ToolExecutionException("'path' is required.");
            Object obj = Resolve(path);
            if (obj == null)
                throw new ToolExecutionException($"Not found: '{path}'");
            return obj;
        }

        private static string Describe(Object obj)
        {
            if (obj == null) return "<none>";
            var go = obj as GameObject;
            if (go != null && go.scene.IsValid())
                return $"{SceneObjects.GetPath(go)}  (scene object)";
            string assetPath = AssetDatabase.GetAssetPath(obj);
            if (!string.IsNullOrEmpty(assetPath))
                return $"{assetPath}  ({obj.GetType().Name})";
            return $"{obj.name}  ({obj.GetType().Name})";
        }

        #endregion
    }
}
