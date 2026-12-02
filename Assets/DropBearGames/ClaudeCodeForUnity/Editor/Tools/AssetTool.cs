// -----------------------------------------------------------------------------
// (c) Drop Bear Games 2026. All rights reserved.
// -----------------------------------------------------------------------------
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace ClaudeCode.Unity.Editor
{
    internal sealed class AssetTool : IClaudeTool
    {
        public string Name => "asset_action";
        public string Description =>
            "Create and manage Unity assets. Creation: 'create_scriptableobject', 'save_prefab'. " +
            "Query: 'list_assets', 'ping_asset'. Management: 'move' (also renames), 'duplicate', " +
            "'reimport', and 'delete' — delete moves the asset to the OS trash (recoverable) and is " +
            "gated behind 'Allow asset deletion' (off by default); deleting an in-use asset leaves " +
            "missing references (find them with find_references missing_scan). Importer settings: " +
            "'get_importer' dumps an asset's importer properties (texture compression, audio load " +
            "type, model options...), 'set_importer_property' changes one by property path and " +
            "reimports — ALWAYS run get_importer first to learn the paths; importer edits are NOT " +
            "undoable and the reimport runs synchronously.";

        public InputSchema Schema => new InputSchema
        {
            Properties = new Dictionary<string, PropertyDef>
            {
                { "action", PropertyDef.StringEnum(
                    "Action to perform.",
                    "create_scriptableobject", "save_prefab", "list_assets", "ping_asset",
                    "delete", "move", "duplicate", "reimport", "get_importer", "set_importer_property") },
                { "type_name",     PropertyDef.String("Fully-qualified or simple C# type name for create/list actions, e.g. 'EquipmentSO'.") },
                { "asset_path",    PropertyDef.String("Target asset path: destination for create_scriptableobject, the asset to act on for the management/importer actions.") },
                { "dest_path",     PropertyDef.String("Destination path for 'move' and 'duplicate', e.g. 'Assets/_App/Data/Copy.asset'.") },
                { "go_path",       PropertyDef.String("Hierarchy path of the GameObject to save as a prefab.") },
                { "prefab_path",   PropertyDef.String("Project-relative path for the new prefab, e.g. 'Assets/_App/Prefabs/MyPrefab.prefab'.") },
                { "search_filter", PropertyDef.String("Optional AssetDatabase search filter for list_assets, e.g. 't:EquipmentSO Assets/_App'.") },
                { "property_path", PropertyDef.String("Importer property path for set_importer_property — run get_importer first to see the paths.") },
                { "value",         PropertyDef.String(
                    "New value for set_importer_property, same formats as component_action: bool true/false, " +
                    "numbers, enum name or index, 'x,y(,z,w)' vectors, '#RRGGBB(AA)' colors, object references by path.") }
            },
            Required = new List<string> { "action" }
        };

        public string Execute(string inputJson)
        {
            SimpleJson.TryGetString(inputJson, "action", out string action);

            switch (action)
            {
                case "create_scriptableobject": return CreateScriptableObject(inputJson);
                case "save_prefab":             return SavePrefab(inputJson);
                case "list_assets":             return ListAssets(inputJson);
                case "ping_asset":              return PingAsset(inputJson);
                case "delete":                  return Delete(inputJson);
                case "move":                    return Move(inputJson);
                case "duplicate":               return Duplicate(inputJson);
                case "reimport":                return Reimport(inputJson);
                case "get_importer":            return GetImporter(inputJson);
                case "set_importer_property":   return SetImporterProperty(inputJson);
                default:
                    throw new ToolExecutionException($"Unknown action '{action}'.");
            }
        }

        #region Creation / query actions

        private static string CreateScriptableObject(string inputJson)
        {
            SimpleJson.TryGetString(inputJson, "type_name", out string typeName);
            SimpleJson.TryGetString(inputJson, "asset_path", out string assetPath);

            if (string.IsNullOrEmpty(typeName))
                throw new ToolExecutionException("'type_name' is required.");
            if (string.IsNullOrEmpty(assetPath))
                throw new ToolExecutionException("'asset_path' is required.");

            Type type = FindType(typeName);
            if (type == null)
                throw new ToolExecutionException($"Type not found: '{typeName}'");
            if (!type.IsSubclassOf(typeof(ScriptableObject)))
                throw new ToolExecutionException($"'{typeName}' does not derive from ScriptableObject.");

            AssetPaths.RequireAssetPath(assetPath);
            if (AssetDatabase.LoadMainAssetAtPath(assetPath) != null)
                throw new ToolExecutionException($"An asset already exists at '{assetPath}'. Choose a different path.");

            AssetPaths.EnsureDirectory(assetPath);
            var so = ScriptableObject.CreateInstance(type);
            AssetDatabase.CreateAsset(so, assetPath);
            AssetDatabase.SaveAssets();
            AssetPaths.GuardLineEndings(assetPath);
            EditorUtility.FocusProjectWindow();
            Selection.activeObject = so;

            return $"Created {typeName} asset at '{assetPath}'";
        }

        private static string SavePrefab(string inputJson)
        {
            SimpleJson.TryGetString(inputJson, "go_path",     out string goPath);
            SimpleJson.TryGetString(inputJson, "prefab_path", out string prefabPath);

            if (string.IsNullOrEmpty(goPath))
                throw new ToolExecutionException("'go_path' is required.");
            if (string.IsNullOrEmpty(prefabPath))
                throw new ToolExecutionException("'prefab_path' is required.");

            var go = SceneObjects.FindByPath(goPath);
            if (go == null)
                throw new ToolExecutionException($"GameObject not found: '{goPath}'");

            AssetPaths.RequireAssetPath(prefabPath);
            AssetPaths.EnsureDirectory(prefabPath);
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, prefabPath);
            AssetDatabase.SaveAssets();
            AssetPaths.GuardLineEndings(prefabPath);

            return prefab != null
                ? $"Saved prefab at '{prefabPath}'"
                : $"SaveAsPrefabAsset returned null for '{goPath}'";
        }

        private static string ListAssets(string inputJson)
        {
            SimpleJson.TryGetString(inputJson, "type_name",     out string typeName);
            SimpleJson.TryGetString(inputJson, "search_filter", out string filter);

            if (string.IsNullOrEmpty(filter))
                filter = string.IsNullOrEmpty(typeName) ? "" : $"t:{typeName}";

            string[] guids = AssetDatabase.FindAssets(filter);
            var sb = new System.Text.StringBuilder();
            sb.AppendLine($"Found {guids.Length} asset(s) matching '{filter}':");
            foreach (string g in guids)
                sb.AppendLine($"  {AssetDatabase.GUIDToAssetPath(g)}");
            return sb.ToString();
        }

        private static string PingAsset(string inputJson)
        {
            string assetPath = RequireExistingAsset(inputJson);
            var obj = AssetDatabase.LoadMainAssetAtPath(assetPath);
            EditorGUIUtility.PingObject(obj);
            Selection.activeObject = obj;
            return $"Pinged '{assetPath}'";
        }

        #endregion

        #region Management actions

        private static string Delete(string inputJson)
        {
            var settings = ClaudeCodeSettings.GetOrCreate();
            if (!settings.AllowAssetDeletion)
                throw new ToolExecutionException(
                    "asset_action 'delete' is disabled. Enable 'Allow asset deletion' in " +
                    "Project Settings > MCP for Unity (off by default — recoverable via the OS trash, " +
                    "but deleting shared assets breaks references project-wide).");

            string assetPath = RequireExistingAsset(inputJson);
            GuardSelfProtection(assetPath, "delete");

            bool isFolder = AssetDatabase.IsValidFolder(assetPath);
            if (!AssetDatabase.MoveAssetToTrash(assetPath))
                throw new ToolExecutionException($"MoveAssetToTrash failed for '{assetPath}' — see the Unity console.");

            return $"Moved '{assetPath}' to the OS trash (recoverable via Recycle Bin)" +
                   (isFolder ? " (folder, contents included)." : ".");
        }

        private static string Move(string inputJson)
        {
            string assetPath = RequireExistingAsset(inputJson);
            SimpleJson.TryGetString(inputJson, "dest_path", out string destPath);
            if (string.IsNullOrEmpty(destPath))
                throw new ToolExecutionException("'dest_path' is required for move.");
            AssetPaths.RequireAssetPath(destPath);
            // Moving a plugin file out strands the server mid-request; moving files in
            // mixes user assets into the package folder.
            GuardSelfProtection(assetPath, "move");
            GuardSelfProtection(destPath, "move into");

            // The parent folder must exist BEFORE validation — ValidateMoveAsset
            // reports a missing destination folder as an error.
            AssetPaths.EnsureDirectory(destPath);

            string error = AssetDatabase.ValidateMoveAsset(assetPath, destPath);
            if (!string.IsNullOrEmpty(error))
                throw new ToolExecutionException(error);
            error = AssetDatabase.MoveAsset(assetPath, destPath);
            if (!string.IsNullOrEmpty(error))
                throw new ToolExecutionException(error);

            return $"Moved '{assetPath}' -> '{destPath}' (GUID and references preserved).";
        }

        private static string Duplicate(string inputJson)
        {
            string assetPath = RequireExistingAsset(inputJson);
            SimpleJson.TryGetString(inputJson, "dest_path", out string destPath);
            if (string.IsNullOrEmpty(destPath))
                throw new ToolExecutionException("'dest_path' is required for duplicate.");
            AssetPaths.RequireAssetPath(destPath);

            if (AssetDatabase.LoadMainAssetAtPath(destPath) != null)
                throw new ToolExecutionException($"An asset already exists at '{destPath}'. Choose a different path.");
            // A changed extension would silently hand the copy to a different importer.
            if (!string.Equals(Path.GetExtension(assetPath), Path.GetExtension(destPath),
                    StringComparison.OrdinalIgnoreCase))
                throw new ToolExecutionException(
                    $"'dest_path' must keep the source extension '{Path.GetExtension(assetPath)}'.");

            AssetPaths.EnsureDirectory(destPath);
            if (!AssetDatabase.CopyAsset(assetPath, destPath))
                throw new ToolExecutionException($"CopyAsset failed for '{assetPath}' -> '{destPath}'.");
            AssetPaths.GuardLineEndings(destPath);

            return $"Duplicated '{assetPath}' -> '{destPath}' (new GUID).";
        }

        private static string Reimport(string inputJson)
        {
            string assetPath = RequireExistingAsset(inputJson);
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
            return $"Reimported '{assetPath}'.";
        }

        #endregion

        #region Importer actions

        private static string GetImporter(string inputJson)
        {
            string assetPath = RequireExistingAsset(inputJson);
            AssetImporter importer = RequireImporter(assetPath);

            var so = new SerializedObject(importer);
            var sb = new System.Text.StringBuilder();
            sb.AppendLine($"{importer.GetType().Name} for '{assetPath}':");

            SerializedProperty prop = so.GetIterator();
            int count = 0;
            const int MAX = 250;
            bool enterChildren = true;
            while (prop.NextVisible(enterChildren) && count < MAX)
            {
                enterChildren = prop.propertyType == SerializedPropertyType.Generic && prop.depth < 2;
                string indent = new string(' ', 2 + prop.depth * 2);
                sb.AppendLine($"{indent}{prop.propertyPath} ({prop.propertyType}) = {SerializedValues.RenderValue(prop)}");
                count++;
            }
            if (count >= MAX) sb.AppendLine($"  ... truncated at {MAX} properties.");
            return sb.ToString().TrimEnd();
        }

        private static string SetImporterProperty(string inputJson)
        {
            string assetPath = RequireExistingAsset(inputJson);
            AssetImporter importer = RequireImporter(assetPath);

            SimpleJson.TryGetString(inputJson, "property_path", out string propertyPath);
            if (string.IsNullOrEmpty(propertyPath))
                throw new ToolExecutionException("'property_path' is required — run get_importer first to see the paths.");
            SimpleJson.TryGetString(inputJson, "value", out string value);
            if (value == null)
                throw new ToolExecutionException("'value' is required for set_importer_property.");

            var so = new SerializedObject(importer);
            SerializedProperty prop = so.FindProperty(propertyPath);
            if (prop == null)
                throw new ToolExecutionException(
                    $"Property '{propertyPath}' not found on {importer.GetType().Name}. Run get_importer to see the paths.");

            string oldValue = SerializedValues.RenderValue(prop);
            SerializedValues.ApplyValue(prop, value);
            so.ApplyModifiedProperties();
            // Importer edits only take effect on reimport; synchronous, can be slow
            // for large textures/models, and is NOT undoable.
            importer.SaveAndReimport();

            so.Update();
            prop = so.FindProperty(propertyPath);
            string newValue = prop != null ? SerializedValues.RenderValue(prop) : "<gone>";
            return $"{importer.GetType().Name}.{propertyPath}: {oldValue} -> {newValue} (saved and reimported)";
        }

        #endregion

        #region Private helpers

        /// <summary>Reads 'asset_path' and requires it to name an existing asset under Assets/.</summary>
        private static string RequireExistingAsset(string inputJson)
        {
            SimpleJson.TryGetString(inputJson, "asset_path", out string assetPath);
            AssetPaths.RequireAssetPath(assetPath);
            if (AssetDatabase.LoadMainAssetAtPath(assetPath) == null && !AssetDatabase.IsValidFolder(assetPath))
                throw new ToolExecutionException($"Asset not found: '{assetPath}'");
            return assetPath;
        }

        /// <summary>
        /// Refuses delete/move paths that contain or belong to this plugin — a deleted
        /// or moved plugin cannot answer the next request, let alone undo the damage.
        /// </summary>
        private static void GuardSelfProtection(string assetPath, string verb)
        {
            string settingsPath = AssetDatabase.GetAssetPath(ClaudeCodeSettings.GetOrCreate());
            if (string.IsNullOrEmpty(settingsPath)) return;

            int idx = settingsPath.IndexOf("/Editor/Settings/", StringComparison.OrdinalIgnoreCase);
            string pluginRoot = idx > 0 ? settingsPath.Substring(0, idx) : null;

            string norm = assetPath.TrimEnd('/');
            bool hitsPlugin =
                string.Equals(norm, settingsPath, StringComparison.OrdinalIgnoreCase) ||
                (pluginRoot != null &&
                 (string.Equals(norm, pluginRoot, StringComparison.OrdinalIgnoreCase) ||
                  norm.StartsWith(pluginRoot + "/", StringComparison.OrdinalIgnoreCase) ||
                  pluginRoot.StartsWith(norm + "/", StringComparison.OrdinalIgnoreCase)));
            if (hitsPlugin)
                throw new ToolExecutionException(
                    $"Refusing to {verb} '{assetPath}': it contains or belongs to the MCP for Unity plugin itself.");
        }

        private static AssetImporter RequireImporter(string assetPath)
        {
            AssetImporter importer = AssetImporter.GetAtPath(assetPath);
            if (importer == null)
                throw new ToolExecutionException($"No importer for '{assetPath}' (folders and some asset kinds have none).");
            return importer;
        }

        private static Type FindType(string name) => SceneObjects.FindType(name);

        #endregion
    }
}
