#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

namespace ClaudeCode.Unity.Editor
{
    /// <summary>
    /// Copies the Claude Code skills shipped with this package (Skills~/) into the
    /// project's .claude/skills/ directory so Claude Code sessions pick them up.
    /// Skills~ is invisible to the asset database (trailing ~), so this is a plain
    /// file copy. Re-running overwrites with the packaged version.
    /// </summary>
    public static class ClaudeSkillInstaller
    {
        [MenuItem("Window/MCP for Unity/Install Claude Skills", priority = 20)]
        public static void InstallSkills()
        {
            string packageRoot = FindPackageRoot();
            if (packageRoot == null)
            {
                Debug.LogError("[MCP for Unity] Could not locate the ClaudeCodeForUnity package folder.");
                return;
            }

            string source = Path.Combine(packageRoot, "Skills~");
            if (!Directory.Exists(source))
            {
                Debug.LogWarning($"[MCP for Unity] No Skills~ folder at {source} — nothing to install.");
                return;
            }

            string projectRoot = Path.GetDirectoryName(Application.dataPath);
            string target = Path.Combine(projectRoot, ".claude", "skills");

            int copied = 0;
            foreach (string file in Directory.GetFiles(source, "*", SearchOption.AllDirectories))
            {
                string relative = file.Substring(source.Length + 1);
                string destination = Path.Combine(target, relative);
                Directory.CreateDirectory(Path.GetDirectoryName(destination));
                File.Copy(file, destination, overwrite: true);
                copied++;
            }

            Debug.Log($"[MCP for Unity] Installed {copied} skill file(s) into {target}. " +
                      "New Claude Code sessions in this project can now use them.");
        }

        private static string FindPackageRoot()
        {
            // The package may live anywhere under Assets — find our own folder.
            string[] candidates = Directory.GetDirectories(Application.dataPath, "ClaudeCodeForUnity", SearchOption.AllDirectories);
            return candidates.Length > 0 ? candidates[0] : null;
        }
    }
}
#endif
