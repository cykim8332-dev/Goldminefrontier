// -----------------------------------------------------------------------------
// (c) Drop Bear Games 2026. All rights reserved.
// -----------------------------------------------------------------------------
using System;
using System.Collections.Generic;

namespace ClaudeCode.Unity.Editor
{
    [Serializable]
    internal sealed class ToolDefinition
    {
        public string Name;
        public string Description;
        public InputSchema Schema;
    }

    [Serializable]
    public sealed class InputSchema
    {
        public string Type = "object";
        public Dictionary<string, PropertyDef> Properties = new Dictionary<string, PropertyDef>();
        public List<string> Required = new List<string>();
    }

    [Serializable]
    public sealed class PropertyDef
    {
        public string Type;
        public string Description;
        public List<string> Enum;

        public static PropertyDef String(string description) =>
            new PropertyDef { Type = "string", Description = description };

        public static PropertyDef Int(string description) =>
            new PropertyDef { Type = "integer", Description = description };

        public static PropertyDef Bool(string description) =>
            new PropertyDef { Type = "boolean", Description = description };

        public static PropertyDef StringEnum(string description, params string[] values) =>
            new PropertyDef { Type = "string", Description = description, Enum = new List<string>(values) };
    }
}
