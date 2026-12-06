using System.Collections.Generic;
using System.Linq;
using GoldMineFrontier.Data;
using UnityEditor;
using UnityEngine;

namespace GoldMineFrontier.Editor
{
    /// <summary>
    /// Checks every GameDefinition asset in the project: invalid values and duplicate definition ids.
    /// Menu: Tools > Gold Mine Frontier > Validate All Definitions.
    /// (모든 설정 카드 검사: 잘못된 값, 고유 키 중복)
    /// </summary>
    public static class DefinitionAudit
    {
        private const string MenuPath = "Tools/Gold Mine Frontier/Validate All Definitions";

        /// <summary>All definition assets currently in the project.</summary>
        public static List<GameDefinition> FindAll()
        {
            return AssetDatabase.FindAssets("t:" + nameof(GameDefinition))
                .Select(AssetDatabase.GUIDToAssetPath)
                .Select(AssetDatabase.LoadAssetAtPath<GameDefinition>)
                .Where(d => d != null)
                .ToList();
        }

        /// <summary>Returns one line per problem; empty when everything is valid.</summary>
        public static List<string> Run(IEnumerable<GameDefinition> definitions)
        {
            var list = definitions.ToList();
            var problems = new List<string>();

            foreach (GameDefinition definition in list)
            {
                foreach (string error in definition.Validate())
                {
                    problems.Add(AssetDatabase.GetAssetPath(definition) + ": " + error);
                }
            }

            foreach (var group in list.Where(d => !string.IsNullOrWhiteSpace(d.DefinitionId))
                                      .GroupBy(d => d.DefinitionId)
                                      .Where(g => g.Count() > 1))
            {
                problems.Add("Duplicate definition id '" + group.Key + "' used by: " +
                             string.Join(", ", group.Select(AssetDatabase.GetAssetPath)));
            }

            return problems;
        }

        [MenuItem(MenuPath)]
        private static void RunFromMenu()
        {
            List<GameDefinition> all = FindAll();
            List<string> problems = Run(all);
            if (problems.Count == 0)
            {
                Debug.Log("[Data] All " + all.Count + " definitions are valid.");
            }
            else
            {
                Debug.LogError("[Data] " + problems.Count + " problem(s) in definitions:\n" + string.Join("\n", problems));
            }
        }
    }
}
