// -----------------------------------------------------------------------------
// (c) Drop Bear Games 2026. All rights reserved.
// -----------------------------------------------------------------------------
using System;
using UnityEditor;
using UnityEngine;

namespace ClaudeCode.Unity.Editor
{
    /// <summary>
    /// SerializedProperty value rendering and parsing shared by every tool that
    /// reads or writes serialized data (component_action, asset_action's importer
    /// access, prefab_action's per-property overrides). Extracted from
    /// ComponentTool so all tools speak the same value language: bools as
    /// true/false, floats as invariant-culture strings, enums by name or index,
    /// vectors comma-separated, colors as #RRGGBB(AA) or float tuples, object
    /// references by hierarchy path / asset path / 'none'.
    /// </summary>
    internal static class SerializedValues
    {
        #region Public Methods

        /// <summary>Human-readable value of a property for tool results and dumps.</summary>
        public static string RenderValue(SerializedProperty prop)
        {
            switch (prop.propertyType)
            {
                case SerializedPropertyType.Boolean:   return prop.boolValue.ToString();
                case SerializedPropertyType.Integer:   return prop.longValue.ToString();
                case SerializedPropertyType.Float:     return prop.doubleValue.ToString("R");
                case SerializedPropertyType.String:    return $"\"{prop.stringValue}\"";
                case SerializedPropertyType.Enum:
                    return (prop.enumValueIndex >= 0 && prop.enumValueIndex < prop.enumNames.Length)
                        ? prop.enumNames[prop.enumValueIndex]
                        : prop.enumValueIndex.ToString();
                case SerializedPropertyType.Vector2:   return prop.vector2Value.ToString();
                case SerializedPropertyType.Vector3:   return prop.vector3Value.ToString();
                case SerializedPropertyType.Vector4:   return prop.vector4Value.ToString();
                case SerializedPropertyType.Color:     return prop.colorValue.ToString();
                case SerializedPropertyType.LayerMask: return prop.intValue.ToString();
                case SerializedPropertyType.ObjectReference:
                    return DescribeObject(prop.objectReferenceValue);
                case SerializedPropertyType.ArraySize: return prop.intValue.ToString();
                default:
                    if (prop.isArray) return $"<array size={prop.arraySize}>";
                    return $"<{prop.propertyType}>";
            }
        }

        /// <summary>Parses a string into the property, matching the value formats documented on component_action.</summary>
        public static void ApplyValue(SerializedProperty prop, string value)
        {
            switch (prop.propertyType)
            {
                case SerializedPropertyType.Boolean:
                    prop.boolValue = ParseBool(value);
                    break;
                case SerializedPropertyType.Integer:
                case SerializedPropertyType.ArraySize:
                    prop.longValue = ParseLong(value);
                    break;
                case SerializedPropertyType.Float:
                    prop.doubleValue = ParseDouble(value);
                    break;
                case SerializedPropertyType.String:
                    prop.stringValue = value;
                    break;
                case SerializedPropertyType.Enum:
                    ApplyEnum(prop, value);
                    break;
                case SerializedPropertyType.Vector2:
                {
                    float[] v = ParseFloats(value, 2);
                    prop.vector2Value = new Vector2(v[0], v[1]);
                    break;
                }
                case SerializedPropertyType.Vector3:
                {
                    float[] v = ParseFloats(value, 3);
                    prop.vector3Value = new Vector3(v[0], v[1], v[2]);
                    break;
                }
                case SerializedPropertyType.Vector4:
                {
                    float[] v = ParseFloats(value, 4);
                    prop.vector4Value = new Vector4(v[0], v[1], v[2], v[3]);
                    break;
                }
                case SerializedPropertyType.Color:
                    prop.colorValue = ParseColor(value);
                    break;
                case SerializedPropertyType.LayerMask:
                    prop.intValue = (int)ParseLong(value);
                    break;
                case SerializedPropertyType.ObjectReference:
                    prop.objectReferenceValue = ResolveObjectReference(prop, value);
                    break;
                default:
                    throw new ToolExecutionException(
                        $"Setting properties of type {prop.propertyType} is not supported. " +
                        "Supported: bool, int, float, string, enum, Vector2/3/4, Color, LayerMask, object references.");
            }
        }

        /// <summary>Parses 'expected' comma-separated invariant-culture floats.</summary>
        public static float[] ParseFloats(string s, int expected)
        {
            string[] parts = s.Split(',');
            if (parts.Length != expected)
                throw new ToolExecutionException($"Expected {expected} comma-separated numbers, got '{s}'.");
            var result = new float[expected];
            for (int i = 0; i < expected; i++)
            {
                float v;
                if (!float.TryParse(parts[i].Trim(), System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture, out v))
                    throw new ToolExecutionException($"'{parts[i].Trim()}' is not a valid number in '{s}'.");
                result[i] = v;
            }
            return result;
        }

        #endregion

        #region Private Methods

        private static string DescribeObject(UnityEngine.Object obj)
        {
            if (obj == null) return "None";
            string assetPath = AssetDatabase.GetAssetPath(obj);
            if (!string.IsNullOrEmpty(assetPath))
                return $"{obj.name} ({obj.GetType().Name}) [{assetPath}]";
            var comp = obj as Component;
            if (comp != null) return $"{SceneObjects.GetPath(comp.gameObject)} ({obj.GetType().Name})";
            var go = obj as GameObject;
            if (go != null) return $"{SceneObjects.GetPath(go)} (GameObject)";
            return $"{obj.name} ({obj.GetType().Name})";
        }

        private static void ApplyEnum(SerializedProperty prop, string value)
        {
            string[] names = prop.enumNames;
            for (int i = 0; i < names.Length; i++)
            {
                if (string.Equals(names[i], value, StringComparison.OrdinalIgnoreCase))
                {
                    prop.enumValueIndex = i;
                    return;
                }
            }
            int index;
            if (int.TryParse(value, out index) && index >= 0 && index < names.Length)
            {
                prop.enumValueIndex = index;
                return;
            }
            throw new ToolExecutionException(
                $"'{value}' is not a valid value for this enum. Options: {string.Join(", ", names)}");
        }

        /// <summary>
        /// Resolves an object-reference value from 'none', an 'Assets/...' asset path, or a scene
        /// hierarchy path. Uses the property's expected type (parsed from its "PPtr&lt;$Type&gt;")
        /// to pick the right component on a scene object or the right (sub-)asset.
        /// </summary>
        private static UnityEngine.Object ResolveObjectReference(SerializedProperty prop, string value)
        {
            if (string.IsNullOrEmpty(value) || string.Equals(value, "none", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(value, "null", StringComparison.OrdinalIgnoreCase))
                return null;

            string expectedType = ExpectedReferenceType(prop); // may be "" when unknown

            if (value.StartsWith("Assets/", StringComparison.OrdinalIgnoreCase) ||
                value.StartsWith("Packages/", StringComparison.OrdinalIgnoreCase))
            {
                // Prefer the (sub-)asset whose type matches the property's expectation
                // (e.g. the Sprite inside a Texture2D import).
                UnityEngine.Object[] all = AssetDatabase.LoadAllAssetsAtPath(value);
                if (all == null || all.Length == 0)
                    throw new ToolExecutionException($"Asset not found: '{value}'.");
                if (!string.IsNullOrEmpty(expectedType))
                {
                    foreach (UnityEngine.Object candidate in all)
                        if (candidate != null && candidate.GetType().Name == expectedType)
                            return candidate;
                }
                UnityEngine.Object main = AssetDatabase.LoadMainAssetAtPath(value);
                if (main != null) return main;
                return all[0];
            }

            // Scene object path.
            GameObject sceneGo = SceneObjects.FindByPath(value);
            if (sceneGo == null)
                throw new ToolExecutionException(
                    $"Could not resolve '{value}' as a scene object path or asset path.");

            if (string.IsNullOrEmpty(expectedType) || expectedType == "GameObject")
                return sceneGo;

            Component comp = sceneGo.GetComponent(expectedType);
            if (comp != null) return comp;

            // The expected type may be a base type (e.g. Transform property given a path) —
            // fall back to matching any component assignable by name in its hierarchy of types.
            foreach (Component c in sceneGo.GetComponents<Component>())
            {
                if (c == null) continue;
                Type t = c.GetType();
                while (t != null)
                {
                    if (t.Name == expectedType) return c;
                    t = t.BaseType;
                }
            }
            throw new ToolExecutionException(
                $"'{value}' has no component of type '{expectedType}' (property expects PPtr<${expectedType}>).");
        }

        /// <summary>Extracts "AudioClip" from a property type string like "PPtr&lt;$AudioClip&gt;".</summary>
        private static string ExpectedReferenceType(SerializedProperty prop)
        {
            string t = prop.type;
            if (string.IsNullOrEmpty(t)) return "";
            int dollar = t.IndexOf('$');
            int close  = t.LastIndexOf('>');
            if (dollar >= 0 && close > dollar)
                return t.Substring(dollar + 1, close - dollar - 1);
            return "";
        }

        private static bool ParseBool(string s)
        {
            if (string.Equals(s, "true", StringComparison.OrdinalIgnoreCase) || s == "1") return true;
            if (string.Equals(s, "false", StringComparison.OrdinalIgnoreCase) || s == "0") return false;
            throw new ToolExecutionException($"'{s}' is not a valid bool (use true/false).");
        }

        private static long ParseLong(string s)
        {
            long v;
            if (long.TryParse(s, out v)) return v;
            throw new ToolExecutionException($"'{s}' is not a valid integer.");
        }

        private static double ParseDouble(string s)
        {
            double v;
            if (double.TryParse(s, System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture, out v)) return v;
            throw new ToolExecutionException($"'{s}' is not a valid number.");
        }

        private static Color ParseColor(string s)
        {
            if (s.StartsWith("#"))
            {
                Color html;
                if (ColorUtility.TryParseHtmlString(s, out html)) return html;
                throw new ToolExecutionException($"'{s}' is not a valid HTML colour (#RRGGBB or #RRGGBBAA).");
            }
            string[] parts = s.Split(',');
            if (parts.Length == 3 || parts.Length == 4)
            {
                float[] v = ParseFloats(s, parts.Length);
                return parts.Length == 3 ? new Color(v[0], v[1], v[2]) : new Color(v[0], v[1], v[2], v[3]);
            }
            throw new ToolExecutionException($"'{s}' is not a valid colour. Use '#RRGGBB(AA)' or 'r,g,b(,a)' floats 0-1.");
        }

        #endregion
    }
}
