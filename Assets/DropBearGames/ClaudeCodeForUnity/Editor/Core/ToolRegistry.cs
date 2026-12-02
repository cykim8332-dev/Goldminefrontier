// -----------------------------------------------------------------------------
// (c) Drop Bear Games 2026. All rights reserved.
// -----------------------------------------------------------------------------
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace ClaudeCode.Unity.Editor
{
    /// <summary>
    /// Discovers all IClaudeTool implementations in Editor assemblies on domain
    /// reload, and dispatches tool calls from the MCP server (UnityMcpServer).
    /// </summary>
    [InitializeOnLoad]
    internal static class ToolRegistry
    {
        #region Public

        public static IReadOnlyDictionary<string, IClaudeTool> Tools => _tools;

        public static List<ToolDefinition> GetToolDefinitions()
        {
            var defs = new List<ToolDefinition>(_tools.Count);
            foreach (var kv in _tools)
            {
                defs.Add(new ToolDefinition
                {
                    Name = kv.Value.Name,
                    Description = kv.Value.Description,
                    Schema = kv.Value.Schema
                });
            }
            return defs;
        }

        public static string Dispatch(string toolName, string inputJson)
        {
            if (!_tools.TryGetValue(toolName, out IClaudeTool tool))
                return $"{{\"error\":\"Unknown tool '{toolName}'\"}}";

            try
            {
                return tool.Execute(inputJson);
            }
            catch (ToolExecutionException ex)
            {
                return $"{{\"error\":\"{SimpleJson.EscapeString(ex.Message)}\"}}";
            }
            catch (Exception ex)
            {
                // Log the full detail to the Editor console (server-side) but return a generic
                // message to the client — ex.Message / stack can leak absolute paths and internals.
                Debug.LogError($"[ClaudeCode] Tool '{toolName}' threw an unexpected exception: {ex}");
                return $"{{\"error\":\"Internal error while executing '{SimpleJson.EscapeString(toolName)}'. See the Unity console.\"}}";
            }
        }

        #endregion

        #region Private

        private static readonly Dictionary<string, IClaudeTool> _tools =
            new Dictionary<string, IClaudeTool>(StringComparer.Ordinal);

        static ToolRegistry()
        {
            DiscoverStaticTools();
        }

        private static void DiscoverStaticTools()
        {
            _tools.Clear();

            // TypeCache reads Unity's prebuilt type index instead of scanning every loaded
            // assembly with reflection, so discovery adds ~nothing to domain-reload time and
            // assemblies with unloadable types can't break it.
            foreach (Type t in TypeCache.GetTypesDerivedFrom<IClaudeTool>())
            {
                if (t.IsInterface || t.IsAbstract) continue;
                try
                {
                    var instance = (IClaudeTool)Activator.CreateInstance(t);
                    if (_tools.TryGetValue(instance.Name, out IClaudeTool existing))
                        Debug.LogWarning($"[ClaudeCode] Duplicate tool name '{instance.Name}': " +
                                         $"{t.FullName} replaces {existing.GetType().FullName}.");
                    _tools[instance.Name] = instance;
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[ClaudeCode] Could not instantiate tool '{t.FullName}': {ex.Message}");
                }
            }
        }

        #endregion
    }
}
