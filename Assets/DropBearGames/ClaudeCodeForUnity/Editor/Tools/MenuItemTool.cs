// -----------------------------------------------------------------------------
// (c) Drop Bear Games 2026. All rights reserved.
// -----------------------------------------------------------------------------
using System.Collections.Generic;
using UnityEditor;

namespace ClaudeCode.Unity.Editor
{
    internal sealed class MenuItemTool : IClaudeTool
    {
        public string Name => "execute_menu_item";
        public string Description =>
            "Execute any Unity Editor menu item by its full path. " +
            "Useful for triggering custom editor bootstrappers or built-in Unity operations. " +
            "Example: 'Assets/Reimport All' or 'Window/General/Console'.";

        public InputSchema Schema => new InputSchema
        {
            Properties = new Dictionary<string, PropertyDef>
            {
                { "menu_path", PropertyDef.String(
                    "Full menu path as it appears in the Unity menu bar, e.g. 'Tools/My Game/Setup HUD UI'.") }
            },
            Required = new List<string> { "menu_path" }
        };

        // Menu paths that are destructive or irreversible enough to refuse outright,
        // even when execute_menu_item is enabled. Matched case-insensitively by prefix.
        private static readonly string[] DeniedPrefixes =
        {
            "File/Build",
            "File/Quit",
            "Edit/Quit",
            "Assets/Delete",
            "Edit/Clear All PlayerPrefs",
            "Edit/Project Settings", // can rewrite project-wide settings
        };

        public string Execute(string inputJson)
        {
            SimpleJson.TryGetString(inputJson, "menu_path", out string menuPath);
            if (string.IsNullOrEmpty(menuPath))
                throw new ToolExecutionException("'menu_path' is required.");

            var settings = ClaudeCodeSettings.GetOrCreate();
            if (!settings.AllowMenuItemExecution)
                throw new ToolExecutionException(
                    "execute_menu_item is disabled. Enable it in Project Settings → MCP for Unity " +
                    "(it is off by default because menu items are not sandboxed).");

            foreach (string denied in DeniedPrefixes)
            {
                if (menuPath.StartsWith(denied, System.StringComparison.OrdinalIgnoreCase))
                    throw new ToolExecutionException(
                        $"Menu item '{menuPath}' is blocked for safety (matches denied prefix '{denied}').");
            }

            bool executed = EditorApplication.ExecuteMenuItem(menuPath);
            return executed
                ? $"Executed menu item: '{menuPath}'"
                : $"Menu item not found or could not be executed: '{menuPath}'";
        }
    }
}
