using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;

namespace GoldMineFrontier.Tests.EditMode
{
    /// <summary>
    /// Enforces the module dependency rules from PROJECT_STRUCTURE.md section 4 (STEP 021/022).
    /// (설계도 4절의 참조 규칙·네임스페이스 규칙을 자동으로 검사)
    /// When a new module or reference is approved, update AllowedReferences and the document together.
    /// </summary>
    public class ArchitectureTests
    {
        private const string Prefix = "GoldMineFrontier.";

        // Module -> game modules it may reference directly. Must match PROJECT_STRUCTURE.md 4.2.
        private static readonly Dictionary<string, string[]> AllowedReferences = new Dictionary<string, string[]>
        {
            { "Core",         new string[0] },
            { "Data",         new[] { "Core" } },
            { "AI",           new[] { "Core" } },
            { "Input",        new[] { "Core" } },
            { "Economy",      new[] { "Core", "Data" } },
            { "Mining",       new[] { "Core", "Data", "Economy" } },
            { "Vehicles",     new[] { "Core", "Data", "AI", "Economy" } },
            { "Processing",   new[] { "Core", "Data", "Economy" } },
            { "Combat",       new[] { "Core", "Data", "AI" } },
            { "Workers",      new[] { "Core", "Data", "AI", "Economy", "Mining", "Vehicles", "Combat" } },
            { "Logistics",    new[] { "Core", "Data", "Economy", "Vehicles" } },
            { "Raid",         new[] { "Core", "Data", "AI", "Economy", "Combat" } },
            { "Construction", new[] { "Core", "Data", "Economy", "Mining", "Processing", "Logistics", "Vehicles" } },
            { "Save",         new[] { "Core" } },
            { "Online",       new[] { "Core", "Economy" } },
            { "Stats",        new[] { "Core", "Data", "Economy", "Mining", "Vehicles", "Processing", "Workers", "Logistics" } },
            { "UI",           new[] { "Core", "Data", "AI", "Input", "Economy", "Mining", "Vehicles", "Processing", "Combat",
                                      "Workers", "Logistics", "Stats", "Raid", "Construction", "Save", "Online" } },
        };

        // Presentation-only Unity assemblies that game logic must not use (rule 4.4-7).
        private static readonly string[] PresentationAssemblies = { "UnityEngine.UI", "Unity.TextMeshPro", "Unity.InputSystem" };

        // Exceptions: UI may use all of them; Input (STEP 032) may use only the Input System to read devices.
        private static readonly Dictionary<string, string[]> PresentationAllowed = new Dictionary<string, string[]>
        {
            { "UI",    PresentationAssemblies },
            { "Input", new[] { "Unity.InputSystem" } },
        };

        private static string GameRoot => Path.Combine(Application.dataPath, "_Game");

        [Serializable]
        private class AsmdefData
        {
            public string name;
            public string[] references;
        }

        private static AsmdefData ReadAsmdef(string module)
        {
            string path = Path.Combine(GameRoot, module, Prefix + module + ".asmdef");
            Assert.IsTrue(File.Exists(path), "Missing assembly definition: " + path);
            return JsonUtility.FromJson<AsmdefData>(File.ReadAllText(path));
        }

        [Test]
        public void EveryModule_HasAsmdef_WithExpectedName()
        {
            foreach (string module in AllowedReferences.Keys)
            {
                Assert.AreEqual(Prefix + module, ReadAsmdef(module).name, module);
            }
        }

        [Test]
        public void ModuleReferences_FollowDependencyTable()
        {
            var violations = new List<string>();
            foreach (var pair in AllowedReferences)
            {
                var refs = ReadAsmdef(pair.Key).references ?? new string[0];
                foreach (string r in refs.Where(r => r.StartsWith(Prefix)))
                {
                    string target = r.Substring(Prefix.Length);
                    if (!pair.Value.Contains(target))
                        violations.Add(pair.Key + " -> " + target);
                }
            }
            Assert.IsEmpty(violations, "Forbidden module references: " + string.Join(", ", violations));
        }

        [Test]
        public void GameLogic_DoesNotReferencePresentationAssemblies()
        {
            var violations = new List<string>();
            foreach (string module in AllowedReferences.Keys)
            {
                string[] allowed = PresentationAllowed.TryGetValue(module, out string[] a) ? a : new string[0];
                var refs = ReadAsmdef(module).references ?? new string[0];
                violations.AddRange(refs.Where(r => PresentationAssemblies.Contains(r) && !allowed.Contains(r)).Select(r => module + " -> " + r));
            }
            Assert.IsEmpty(violations, "Only UI may use UI assemblies, and only Input/UI may use the Input System: " + string.Join(", ", violations));
        }

        [Test]
        public void GameTypeNames_DoNotClashWithUnityEngineTypes()
        {
            // STEP 024: UnityEngine.EntityId clashed with our id type. Any game script uses
            // "using UnityEngine;", so a same-named public type causes ambiguous-reference errors.
            var unityNames = new HashSet<string>(
                AppDomain.CurrentDomain.GetAssemblies()
                    .Where(a => a.GetName().Name.StartsWith("UnityEngine"))
                    .SelectMany(SafeTypes)
                    .Where(t => t.IsPublic && t.Namespace == "UnityEngine")
                    .Select(t => t.Name));

            var clashes = AppDomain.CurrentDomain.GetAssemblies()
                .Where(a => a.GetName().Name.StartsWith(Prefix) && !a.GetName().Name.StartsWith(Prefix + "Tests"))
                .SelectMany(SafeTypes)
                .Where(t => t.IsPublic && unityNames.Contains(t.Name))
                .Select(t => t.FullName)
                .ToList();

            Assert.IsEmpty(clashes, "Rename these types; UnityEngine has the same name: " + string.Join(", ", clashes));
        }

        private static IEnumerable<Type> SafeTypes(System.Reflection.Assembly assembly)
        {
            try
            {
                return assembly.GetTypes();
            }
            catch (System.Reflection.ReflectionTypeLoadException e)
            {
                return e.Types.Where(t => t != null);
            }
        }

        [Test]
        public void ScriptsUnderGame_UseMatchingNamespace()
        {
            var nsPattern = new Regex(@"^\s*namespace\s+([\w\.]+)", RegexOptions.Multiline);
            var violations = new List<string>();
            foreach (string file in Directory.GetFiles(GameRoot, "*.cs", SearchOption.AllDirectories))
            {
                string relative = file.Substring(GameRoot.Length + 1).Replace('\\', '/');
                string module = relative.Split('/')[0];
                string expected = Prefix + module;
                Match match = nsPattern.Match(File.ReadAllText(file));
                if (!match.Success)
                    violations.Add(relative + " (no namespace)");
                else if (match.Groups[1].Value != expected && !match.Groups[1].Value.StartsWith(expected + "."))
                    violations.Add(relative + " (" + match.Groups[1].Value + ", expected " + expected + ")");
            }
            Assert.IsEmpty(violations, "Namespace rule broken: " + string.Join("; ", violations));
        }
    }
}
