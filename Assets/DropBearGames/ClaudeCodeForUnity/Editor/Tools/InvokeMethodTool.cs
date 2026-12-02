// -----------------------------------------------------------------------------
// (c) Drop Bear Games 2026. All rights reserved.
// -----------------------------------------------------------------------------
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Text;
using UnityEngine;

namespace ClaudeCode.Unity.Editor
{
    /// <summary>
    /// Invoke a method by name on a live component (or a static method on a type) via
    /// reflection. This is the play-mode-testing companion to the other tools: instead of
    /// writing a throwaway [MenuItem] script every time you want to poke a game or editor
    /// method (spawn an enemy, advance the day, add currency, force a save), the MCP client
    /// calls it directly. Works in edit and play mode.
    /// </summary>
    internal sealed class InvokeMethodTool : IClaudeTool
    {
        public string Name => "invoke_method";

        public string Description =>
            "Invoke a public or non-public method on a component (by hierarchy path + component type), " +
            "or a static method on a type (by fully-qualified name), via reflection. " +
            "Use it to drive play-mode testing — call game or editor methods directly (e.g. spawn a unit, " +
            "advance the day/night cycle, grant currency, trigger a save) without writing throwaway " +
            "MenuItem scripts. Supports 0-4 primitive arguments (string, number, bool, enum) matched to " +
            "the method's parameters; the overload with the matching parameter count whose arguments all " +
            "convert is chosen. Returns the method's return value as text ('(void)' for void methods). " +
            "Works in edit and play mode. DISABLED by default — enable 'Allow play-mode automation' in " +
            "Project Settings > MCP for Unity (it can invoke arbitrary project code).";

        public InputSchema Schema => new InputSchema
        {
            Properties = new Dictionary<string, PropertyDef>
            {
                { "method",          PropertyDef.String("Name of the method to invoke (case-sensitive). Required.") },
                { "path",            PropertyDef.String("Hierarchy path of the GameObject for an instance call, e.g. 'Systems/GameManager'. Omit for a static call.") },
                { "component_type",  PropertyDef.String("Component type name (simple or fully-qualified) holding the instance method, e.g. 'GameManager'. Required for an instance call.") },
                { "component_index", PropertyDef.Int("Which instance when several components share the type (default 0).") },
                { "static_type",     PropertyDef.String("Fully-qualified type name for a static call, e.g. 'MyGame.SaveSystem'. When set, the call is static and path/component_type are ignored.") },
                { "args",            new PropertyDef {
                    Type = "array",
                    Description = "Optional JSON array of primitive arguments (strings/numbers/bools), e.g. [3, \"Worker\", true]. " +
                                  "Each element is converted to the matching parameter type (including enums by name or index). Max 4." } }
            },
            Required = new List<string> { "method" }
        };

        public string Execute(string inputJson)
        {
            var settings = ClaudeCodeSettings.GetOrCreate();
            if (!settings.AllowPlayModeAutomation)
                throw new ToolExecutionException(
                    "invoke_method is disabled. Enable 'Allow play-mode automation' in " +
                    "Project Settings > MCP for Unity.");

            SimpleJson.TryGetString(inputJson, "method", out string methodName);
            if (string.IsNullOrEmpty(methodName))
                throw new ToolExecutionException("'method' is required.");

            List<string> rawArgs = ReadArgs(inputJson);
            if (rawArgs.Count > 4)
                throw new ToolExecutionException(
                    $"Too many arguments ({rawArgs.Count}); invoke_method supports 0-4 primitive arguments.");

            SimpleJson.TryGetString(inputJson, "static_type", out string staticType);
            bool isStatic = !string.IsNullOrEmpty(staticType);

            Type type;
            object target;
            string targetLabel;

            if (isStatic)
            {
                type = SceneObjects.FindType(staticType);
                if (type == null)
                    throw new ToolExecutionException($"Type not found: '{staticType}'.");
                target = null;
                targetLabel = type.FullName;
            }
            else
            {
                var go = SceneObjects.Require(inputJson); // resolves & validates 'path'
                Component comp = ResolveComponent(go, inputJson);
                type = comp.GetType();
                target = comp;
                targetLabel = $"{SceneObjects.GetPath(go)} ({type.Name})";
            }

            List<MethodInfo> candidates = GatherMethods(type, methodName, isStatic);
            if (candidates.Count == 0)
                throw new ToolExecutionException(
                    $"No {(isStatic ? "static" : "instance")} method named '{methodName}' found on {type.FullName}.");

            MethodInfo chosen = SelectOverload(candidates, rawArgs, out object[] converted);
            if (chosen == null)
                throw new ToolExecutionException(BuildOverloadError(candidates, methodName, rawArgs, type));

            object result;
            try
            {
                result = chosen.Invoke(target, converted);
            }
            catch (TargetInvocationException tie)
            {
                Exception inner = tie.InnerException ?? tie;
                throw new ToolExecutionException(
                    $"{methodName} threw {inner.GetType().Name}: {inner.Message}");
            }
            catch (Exception ex)
            {
                throw new ToolExecutionException($"Failed to invoke {methodName}: {ex.Message}");
            }

            string returned = chosen.ReturnType == typeof(void)
                ? "(void)"
                : (result == null ? "null" : result.ToString());

            return $"Invoked {targetLabel}.{methodName}({DescribeArgs(chosen, converted)}) -> {returned}";
        }

        #region Method resolution

        /// <summary>
        /// Collects every method with the given name declared on the type or any of its base types.
        /// Walks the hierarchy with DeclaredOnly so inherited protected/private methods are found too
        /// (plain GetMethods only surfaces inherited *public* members).
        /// </summary>
        private static List<MethodInfo> GatherMethods(Type type, string name, bool isStatic)
        {
            BindingFlags flags = BindingFlags.DeclaredOnly | BindingFlags.Public | BindingFlags.NonPublic |
                                 (isStatic ? BindingFlags.Static : BindingFlags.Instance);
            var list = new List<MethodInfo>();
            Type t = type;
            while (t != null)
            {
                foreach (MethodInfo m in t.GetMethods(flags))
                {
                    if (m.Name == name && !m.IsGenericMethodDefinition && !m.ContainsGenericParameters)
                        list.Add(m);
                }
                t = t.BaseType;
            }
            return list;
        }

        /// <summary>
        /// Picks the first overload whose parameter count matches the supplied arguments and whose
        /// parameters all convert from the raw string tokens. Returns null when none qualifies.
        /// </summary>
        private static MethodInfo SelectOverload(List<MethodInfo> candidates, List<string> rawArgs, out object[] converted)
        {
            converted = null;
            foreach (MethodInfo m in candidates)
            {
                ParameterInfo[] ps = m.GetParameters();
                if (ps.Length != rawArgs.Count) continue;

                var vals = new object[ps.Length];
                bool ok = true;
                for (int i = 0; i < ps.Length; i++)
                {
                    if (!TryConvert(rawArgs[i], ps[i].ParameterType, out vals[i])) { ok = false; break; }
                }
                if (ok) { converted = vals; return m; }
            }
            return null;
        }

        private static string BuildOverloadError(List<MethodInfo> candidates, string methodName, List<string> rawArgs, Type type)
        {
            var sb = new StringBuilder();
            sb.Append($"No overload of '{methodName}' on {type.Name} accepts the {rawArgs.Count} supplied argument(s). Available:");
            foreach (MethodInfo m in candidates)
            {
                ParameterInfo[] ps = m.GetParameters();
                var names = new List<string>(ps.Length);
                foreach (ParameterInfo p in ps) names.Add($"{p.ParameterType.Name} {p.Name}");
                sb.Append($"\n  {methodName}({string.Join(", ", names.ToArray())})");
            }
            return sb.ToString();
        }

        /// <summary>
        /// Resolves the component named by 'component_type' (simple or fully-qualified) on the object,
        /// honouring 'component_index' when several of the type are present. Mirrors ComponentTool.
        /// </summary>
        private static Component ResolveComponent(GameObject go, string inputJson)
        {
            SimpleJson.TryGetString(inputJson, "component_type", out string typeName);
            if (string.IsNullOrEmpty(typeName))
                throw new ToolExecutionException(
                    "'component_type' is required for an instance call (or provide 'static_type' for a static call).");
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
                    ? $"No '{typeName}' component on '{go.name}'. Use component_action 'list' to see components."
                    : $"'{go.name}' has only {seen} '{typeName}' component(s); component_index {wantIndex} not found.");
        }

        #endregion

        #region Argument handling

        private static List<string> ReadArgs(string inputJson)
        {
            var result = new List<string>();
            if (!SimpleJson.TryGetArrayJson(inputJson, "args", out string arrayJson))
                return result; // args omitted -> zero arguments

            int i = 0;
            while (i < arrayJson.Length && arrayJson[i] != '[') i++;
            if (i >= arrayJson.Length) return result;
            i++; // step past '['

            while (i < arrayJson.Length)
            {
                while (i < arrayJson.Length && char.IsWhiteSpace(arrayJson[i])) i++;
                if (i >= arrayJson.Length || arrayJson[i] == ']') break;
                if (arrayJson[i] == ',') { i++; continue; }

                if (arrayJson[i] == '"')
                {
                    var sb = new StringBuilder();
                    i++; // past opening quote
                    while (i < arrayJson.Length)
                    {
                        char c = arrayJson[i];
                        if (c == '\\' && i + 1 < arrayJson.Length)
                        {
                            char e = arrayJson[i + 1];
                            switch (e)
                            {
                                case '"':  sb.Append('"');  break;
                                case '\\': sb.Append('\\'); break;
                                case '/':  sb.Append('/');  break;
                                case 'n':  sb.Append('\n'); break;
                                case 'r':  sb.Append('\r'); break;
                                case 't':  sb.Append('\t'); break;
                                case 'b':  sb.Append('\b'); break;
                                case 'f':  sb.Append('\f'); break;
                                default:   sb.Append(e);    break;
                            }
                            i += 2;
                            continue;
                        }
                        if (c == '"') { i++; break; }
                        sb.Append(c);
                        i++;
                    }
                    result.Add(sb.ToString());
                }
                else
                {
                    int start = i;
                    while (i < arrayJson.Length && arrayJson[i] != ',' && arrayJson[i] != ']' &&
                           !char.IsWhiteSpace(arrayJson[i]))
                        i++;
                    result.Add(arrayJson.Substring(start, i - start));
                }
            }
            return result;
        }

        /// <summary>
        /// Converts a raw string token to the target parameter type. Handles string, bool, char,
        /// enum (by name — case-insensitive — or integer index) and the numeric primitives via
        /// invariant-culture Convert. Returns false when the token cannot be represented as that type.
        /// </summary>
        private static bool TryConvert(string raw, Type target, out object value)
        {
            value = null;
            try
            {
                Type underlying = Nullable.GetUnderlyingType(target) ?? target;

                if (underlying == typeof(string)) { value = raw; return true; }

                if (underlying.IsEnum)
                {
                    try { value = Enum.Parse(underlying, raw, true); return true; }
                    catch (Exception) { /* fall through to numeric index */ }
                    if (long.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out long ev))
                    {
                        value = Enum.ToObject(underlying, ev);
                        return true;
                    }
                    return false;
                }

                if (underlying == typeof(bool))
                {
                    if (raw == "1") { value = true;  return true; }
                    if (raw == "0") { value = false; return true; }
                    if (bool.TryParse(raw, out bool b)) { value = b; return true; }
                    return false;
                }

                if (underlying == typeof(char))
                {
                    if (raw.Length == 1) { value = raw[0]; return true; }
                    return false;
                }

                if (underlying == typeof(object)) { value = raw; return true; }

                value = Convert.ChangeType(raw, underlying, CultureInfo.InvariantCulture);
                return true;
            }
            catch (Exception)
            {
                value = null;
                return false;
            }
        }

        private static string DescribeArgs(MethodInfo method, object[] converted)
        {
            if (converted == null || converted.Length == 0) return "";
            var parts = new List<string>(converted.Length);
            foreach (object o in converted)
                parts.Add(o == null ? "null" : o.ToString());
            return string.Join(", ", parts.ToArray());
        }

        #endregion
    }
}
