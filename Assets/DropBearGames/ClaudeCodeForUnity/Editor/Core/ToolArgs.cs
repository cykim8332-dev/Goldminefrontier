// -----------------------------------------------------------------------------
// (c) Drop Bear Games 2026. All rights reserved.
// -----------------------------------------------------------------------------
namespace ClaudeCode.Unity.Editor
{
    /// <summary>
    /// Public helpers for reading parameters out of the <c>inputJson</c> string passed to
    /// <see cref="IClaudeTool.Execute"/>. Custom tools in other assemblies should use this
    /// class — the underlying JSON plumbing is internal to the package.
    ///
    /// All lookups match top-level keys of the arguments object only; keys inside nested
    /// objects or arrays are never matched.
    /// </summary>
    public static class ToolArgs
    {
        /// <summary>Reads a string argument. Returns false when the key is absent or not a string.</summary>
        public static bool TryGetString(string inputJson, string key, out string value) =>
            SimpleJson.TryGetString(inputJson, key, out value);

        /// <summary>Reads an integer argument. Returns false when the key is absent or not an integer.</summary>
        public static bool TryGetInt(string inputJson, string key, out int value) =>
            SimpleJson.TryGetInt(inputJson, key, out value);

        /// <summary>Reads a boolean argument. Returns false when the key is absent or not a boolean.</summary>
        public static bool TryGetBool(string inputJson, string key, out bool value) =>
            SimpleJson.TryGetBool(inputJson, key, out value);

        /// <summary>Reads a string argument, or returns null when the key is absent or not a string.</summary>
        public static string GetString(string inputJson, string key) =>
            SimpleJson.TryGetString(inputJson, key, out string value) ? value : null;

        /// <summary>
        /// Extracts a nested JSON object argument as its raw <c>{...}</c> substring,
        /// which can then be queried with the other helpers.
        /// </summary>
        public static bool TryGetObjectJson(string inputJson, string key, out string objectJson) =>
            SimpleJson.TryGetObjectJson(inputJson, key, out objectJson);
    }
}
