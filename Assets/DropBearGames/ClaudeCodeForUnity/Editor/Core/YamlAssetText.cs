// -----------------------------------------------------------------------------
// (c) Drop Bear Games 2026. All rights reserved.
// -----------------------------------------------------------------------------
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace ClaudeCode.Unity.Editor
{
    /// <summary>
    /// Helpers for keeping Unity YAML text assets free of CR bytes and BOMs.
    ///
    /// Unity serialises these asset types as YAML and writes them with LF on every platform.
    /// A CRLF-smudged YAML asset deserialises with blank fields, and this repo runs
    /// core.autocrlf=false / "* -text" so git won't normalise it back. We therefore force LF
    /// (and a BOM-free UTF-8 stream — the "%YAML 1.1" header must not be preceded by a BOM)
    /// wherever the plugin produces one. .cs and other source files are left as-authored.
    /// </summary>
    internal static class YamlAssetText
    {
        private static readonly HashSet<string> Extensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            ".unity", ".prefab", ".asset", ".mat", ".meta", ".controller", ".overrideController",
            ".anim", ".mask", ".physicMaterial", ".physicsMaterial2D", ".preset", ".playable",
            ".signal", ".guiskin", ".fontsettings", ".flare", ".renderTexture", ".cubemap",
            ".mixer", ".spriteatlas", ".spriteatlasv2", ".terrainlayer", ".brush",
            ".shadervariants", ".lighting", ".giparams", ".scenetemplate"
        };

        /// <summary>BOM-free UTF-8, matching Unity's own asset output. Shared with WriteFileTool
        /// so source/text files are also written without a BOM.</summary>
        internal static readonly UTF8Encoding Utf8NoBom = new UTF8Encoding(false);

        /// <summary>True when the path's extension is a Unity YAML asset type.</summary>
        public static bool IsYamlAsset(string path) =>
            !string.IsNullOrEmpty(path) && Extensions.Contains(Path.GetExtension(path));

        /// <summary>Collapses CRLF and lone CR to LF.</summary>
        public static string NormalizeToLf(string text) =>
            text == null ? null : text.Replace("\r\n", "\n").Replace("\r", "\n");

        /// <summary>Writes <paramref name="content"/> as BOM-free UTF-8 with LF line endings.</summary>
        public static void WriteLf(string fullPath, string content) =>
            File.WriteAllText(fullPath, NormalizeToLf(content ?? ""), Utf8NoBom);

        /// <summary>
        /// Belt-and-suspenders guard: if a YAML asset that Unity just wrote contains any CR byte,
        /// rewrite it as LF/BOM-free. Unity normally writes LF, so this is a no-op in the common
        /// case and only acts if something upstream slipped a CR in.
        /// </summary>
        /// <returns>True if the file was rewritten; false if it was already clean or absent.</returns>
        public static bool NormalizeFileOnDisk(string fullPath)
        {
            if (string.IsNullOrEmpty(fullPath) || !IsYamlAsset(fullPath) || !File.Exists(fullPath))
                return false;

            // Cheap pre-check on the raw bytes — avoids a string rewrite when there's no CR.
            byte[] bytes = File.ReadAllBytes(fullPath);
            if (Array.IndexOf(bytes, (byte)'\r') < 0)
                return false;

            string text = new StreamReader(new MemoryStream(bytes), Encoding.UTF8, true).ReadToEnd();
            File.WriteAllText(fullPath, NormalizeToLf(text), Utf8NoBom);
            return true;
        }
    }
}
