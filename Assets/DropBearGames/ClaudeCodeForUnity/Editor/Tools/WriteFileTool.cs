// -----------------------------------------------------------------------------
// (c) Drop Bear Games 2026. All rights reserved.
// -----------------------------------------------------------------------------
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace ClaudeCode.Unity.Editor
{
    internal sealed class WriteFileTool : IClaudeTool
    {
        public string Name => "write_file";
        public string Description =>
            "Write or overwrite a text file in the Unity project. Creates parent directories as needed. " +
            "Automatically refreshes the AssetDatabase so the file appears in the Project window.";

        public InputSchema Schema => new InputSchema
        {
            Properties = new Dictionary<string, PropertyDef>
            {
                { "path",    PropertyDef.String("Project-relative path, e.g. Assets/_App/Scripts/MyScript.cs") },
                { "content", PropertyDef.String("Full text content to write to the file") }
            },
            Required = new List<string> { "path", "content" }
        };

        public string Execute(string inputJson)
        {
            SimpleJson.TryGetString(inputJson, "path", out string path);
            SimpleJson.TryGetString(inputJson, "content", out string content);

            if (string.IsNullOrEmpty(path))
                throw new ToolExecutionException("'path' is required.");
            if (content == null)
                content = "";

            string fullPath = ProjectPaths.ResolveAndContain(path);
            string dir = Path.GetDirectoryName(fullPath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                Directory.CreateDirectory(dir);

            if (YamlAssetText.IsYamlAsset(fullPath))
            {
                // Force LF and write without a BOM so the YAML asset matches Unity's own output.
                content = YamlAssetText.NormalizeToLf(content);
                YamlAssetText.WriteLf(fullPath, content);
            }
            else
            {
                // BOM-free: Encoding.UTF8 would prepend a BOM, which compilers, linters and
                // diff tools treat as a content change on .cs/.json/shader files.
                File.WriteAllText(fullPath, content, YamlAssetText.Utf8NoBom);
            }
            AssetDatabase.Refresh();

            return $"Written {content.Length} characters to {path}";
        }
    }
}
