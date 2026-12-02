// -----------------------------------------------------------------------------
// (c) Drop Bear Games 2026. All rights reserved.
// -----------------------------------------------------------------------------
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ClaudeCode.Unity.Editor
{
    /// <summary>
    /// Inspect and edit serialized component properties — the same fields the Inspector
    /// shows — including wiring object references to scene objects or assets. This is the
    /// programmatic alternative to hand-editing scene files for reference setup.
    /// Value rendering/parsing and component lookup live in Core (SerializedValues,
    /// SceneObjects) since 1.4.0 — shared with asset_action and prefab_action; this
    /// file keeps one-line shims.
    /// </summary>
    internal sealed class ComponentTool : IClaudeTool
    {
        public string Name => "component_action";

        public string Description =>
            "Inspect and edit serialized component properties on a GameObject (what the Inspector shows): " +
            "list components, read property values, or set a property — including object references, " +
            "which can be wired to a scene object (by hierarchy path) or an asset (by 'Assets/...' path). " +
            "Edits are Undo-registered and mark the scene dirty. " +
            "NOTE: changes made in Play mode are discarded when Play mode ends.";

        public InputSchema Schema => new InputSchema
        {
            Properties = new Dictionary<string, PropertyDef>
            {
                { "action", PropertyDef.StringEnum(
                    "Action to perform.",
                    "list", "get_properties", "set_property") },
                { "path",            PropertyDef.String("Hierarchy path of the GameObject, e.g. 'Canvas/Panel/Button'.") },
                { "component_type",  PropertyDef.String("Component type name (simple or fully-qualified) for get_properties/set_property, e.g. 'AudioSource'.") },
                { "component_index", PropertyDef.Int("Which instance when several components share the type (default 0; see 'list').") },
                { "property_path",   PropertyDef.String("Serialized property path for set_property, e.g. 'm_Volume' or 'myField.nested' (see get_properties output).") },
                { "value",           PropertyDef.String(
                    "New value as a string. bool: true/false; numbers: '1.5'; enum: name or index; " +
                    "Vector2/3/4: '1,2,3'; Color: '#RRGGBB(AA)' or 'r,g,b,a' floats; " +
                    "object reference: scene hierarchy path, 'Assets/...' asset path, or 'none' to clear.") }
            },
            Required = new List<string> { "action", "path" }
        };

        public string Execute(string inputJson)
        {
            SimpleJson.TryGetString(inputJson, "action", out string action);
            var go = RequireObject(inputJson);

            string result;
            switch (action)
            {
                case "list":
                    result = ListComponents(go);
                    break;
                case "get_properties":
                    result = GetProperties(go, inputJson);
                    break;
                case "set_property":
                    result = SetProperty(go, inputJson);
                    break;
                default:
                    throw new ToolExecutionException($"Unknown action '{action}'. Use: list, get_properties, set_property");
            }

            if (EditorApplication.isPlaying && action == "set_property")
                result += "\nWARNING: the editor is in Play mode — this change will be DISCARDED when Play mode ends.";
            return result;
        }

        #region Actions

        private static string ListComponents(GameObject go)
        {
            var sb = new System.Text.StringBuilder();
            Component[] comps = go.GetComponents<Component>();
            sb.AppendLine($"Components on '{go.name}' ({comps.Length}):");

            var seen = new Dictionary<string, int>();
            for (int i = 0; i < comps.Length; i++)
            {
                if (comps[i] == null) { sb.AppendLine($"  <missing script>"); continue; }
                string typeName = comps[i].GetType().Name;
                int dupIndex;
                seen.TryGetValue(typeName, out dupIndex);
                seen[typeName] = dupIndex + 1;
                sb.AppendLine($"  {typeName} (component_index={dupIndex})  [{comps[i].GetType().FullName}]");
            }
            return sb.ToString().TrimEnd();
        }

        private static string GetProperties(GameObject go, string inputJson)
        {
            Component comp = RequireComponent(go, inputJson);
            var so = new SerializedObject(comp);
            var sb = new System.Text.StringBuilder();
            sb.AppendLine($"Serialized properties of {comp.GetType().Name} on '{go.name}':");

            SerializedProperty prop = so.GetIterator();
            int count = 0;
            const int MAX = 250;
            bool enterChildren = true;
            while (prop.NextVisible(enterChildren) && count < MAX)
            {
                enterChildren = prop.propertyType == SerializedPropertyType.Generic && prop.depth < 2;
                string indent = new string(' ', 2 + prop.depth * 2);
                sb.AppendLine($"{indent}{prop.propertyPath} ({prop.propertyType}) = {RenderValue(prop)}");
                count++;
            }
            if (count >= MAX) sb.AppendLine($"  ... truncated at {MAX} properties.");
            return sb.ToString().TrimEnd();
        }

        private static string SetProperty(GameObject go, string inputJson)
        {
            Component comp = RequireComponent(go, inputJson);
            SimpleJson.TryGetString(inputJson, "property_path", out string propertyPath);
            if (string.IsNullOrEmpty(propertyPath))
                throw new ToolExecutionException("'property_path' is required for set_property.");
            SimpleJson.TryGetString(inputJson, "value", out string value);
            if (value == null)
                throw new ToolExecutionException("'value' is required for set_property.");

            var so = new SerializedObject(comp);
            SerializedProperty prop = so.FindProperty(propertyPath);
            if (prop == null)
                throw new ToolExecutionException(
                    $"Property '{propertyPath}' not found on {comp.GetType().Name}. Use get_properties to see paths.");

            string oldValue = RenderValue(prop);
            ApplyValue(prop, value);
            // ApplyModifiedProperties registers its own undo step; a manual Undo.RecordObject
            // here would double-register and make the edit take two undo presses to revert.
            so.ApplyModifiedProperties();
            // MarkSceneDirty throws in Play mode — and play-mode edits are transient anyway,
            // so there is nothing to dirty. Only mark in edit mode.
            if (!Application.isPlaying)
                EditorSceneManager.MarkSceneDirty(go.scene);

            return $"{comp.GetType().Name}.{propertyPath}: {oldValue} -> {RenderValue(prop)}";
        }

        #endregion

        #region Lookup / value shims (implementations live in Core)

        private static GameObject RequireObject(string inputJson) => SceneObjects.Require(inputJson);

        private static Component RequireComponent(GameObject go, string inputJson) =>
            SceneObjects.RequireComponent(go, inputJson);

        private static string RenderValue(SerializedProperty prop) => SerializedValues.RenderValue(prop);

        private static void ApplyValue(SerializedProperty prop, string value) => SerializedValues.ApplyValue(prop, value);

        #endregion
    }
}
