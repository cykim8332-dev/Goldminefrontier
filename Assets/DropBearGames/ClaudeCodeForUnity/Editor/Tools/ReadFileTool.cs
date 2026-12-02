// -----------------------------------------------------------------------------
// (c) Drop Bear Games 2026. All rights reserved.
// -----------------------------------------------------------------------------
using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace ClaudeCode.Unity.Editor
{
    internal sealed class ReadFileTool : IClaudeTool
    {
        public string Name => "read_file";
        public string Description =>
            "Read the text contents of a file in the Unity project. Optionally specify a line range. " +
            "Output is capped at 2000 lines / 100000 characters per call; use start_line/end_line to page through larger files.";

        // Caps keep a single read from flooding the MCP client's context window.
        private const int MAX_LINES = 2000;
        private const int MAX_CHARS = 100_000;

        public InputSchema Schema => new InputSchema
        {
            Properties = new Dictionary<string, PropertyDef>
            {
                { "path", PropertyDef.String("Project-relative path, e.g. Assets/_App/Scripts/Systems/GameManager.cs") },
                { "start_line", PropertyDef.Int("1-based line to start reading from (optional, defaults to 1)") },
                { "end_line",   PropertyDef.Int("1-based line to stop reading at inclusive (optional, defaults to end of file)") }
            },
            Required = new List<string> { "path" }
        };

        public string Execute(string inputJson)
        {
            SimpleJson.TryGetString(inputJson, "path", out string path);
            if (string.IsNullOrEmpty(path))
                throw new ToolExecutionException("'path' is required.");

            string fullPath = ProjectPaths.ResolveAndContain(path);
            if (!File.Exists(fullPath))
                throw new ToolExecutionException($"File not found: {path}");

            string[] lines = File.ReadAllLines(fullPath);

            SimpleJson.TryGetInt(inputJson, "start_line", out int startLine);
            SimpleJson.TryGetInt(inputJson, "end_line", out int endLine);

            int first = startLine > 0 ? startLine - 1 : 0;
            int last  = endLine  > 0 ? endLine  - 1 : lines.Length - 1;
            first = Math.Max(0, Math.Min(first, lines.Length - 1));
            last  = Math.Max(first, Math.Min(last, lines.Length - 1));

            var sb = new System.Text.StringBuilder();
            int lineCount = 0;
            int truncatedAt = -1;
            for (int i = first; i <= last; i++)
            {
                if (lineCount >= MAX_LINES || sb.Length >= MAX_CHARS)
                {
                    truncatedAt = i; // 0-based index of the first line NOT returned
                    break;
                }
                sb.AppendLine($"{i + 1}: {lines[i]}");
                lineCount++;
            }

            if (truncatedAt >= 0)
                sb.AppendLine($"... output truncated at line {truncatedAt} of {lines.Length}. " +
                              $"Call read_file again with start_line={truncatedAt + 1} to continue.");

            return sb.ToString();
        }
    }
}
