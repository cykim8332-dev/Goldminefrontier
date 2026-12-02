// -----------------------------------------------------------------------------
// (c) Drop Bear Games 2026. All rights reserved.
// -----------------------------------------------------------------------------
// Place this file in any Editor folder in your project (e.g. Assets/_App/Editor/)
// to register a custom tool that an MCP client can call. No registration required.
// ToolRegistry auto-discovers all IClaudeTool implementations via reflection.

using System.Collections.Generic;
using ClaudeCode.Unity.Editor;
using UnityEditor;

public sealed class ExampleCustomTool : IClaudeTool
{
    public string Name => "example_project_action";
    public string Description => "An example project-specific tool. Replace this with your own logic.";

    public InputSchema Schema => new InputSchema
    {
        Properties = new Dictionary<string, PropertyDef>
        {
            { "message", PropertyDef.String("A message to echo back.") }
        },
        Required = new List<string> { "message" }
    };

    public string Execute(string inputJson)
    {
        ToolArgs.TryGetString(inputJson, "message", out string message);
        // TODO: replace with your actual project-specific action
        return $"ExampleCustomTool received: {message}";
    }
}
