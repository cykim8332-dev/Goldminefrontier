using System;
using System.Collections.Generic;
using UnityEngine;

namespace GoldMineFrontier.Data
{
    /// <summary>
    /// Name lists for hiring candidates (STEP 055, developer decision: English names — the UI font has no Korean yet).
    /// A candidate's name is one first name + " " + one last name, so the longest name fits the worker name limit (24).
    /// (채용 후보 이름 목록: 이름 + 성. 영어 — 지금 글꼴에 한글이 없음)
    /// </summary>
    [CreateAssetMenu(menuName = "Gold Mine Frontier/Worker Names Definition", fileName = "WorkerNames_New")]
    public sealed class WorkerNamesDefinition : GameDefinition
    {
        public const int MaxFirstNameLength = 11;
        public const int MaxLastNameLength = 12;

        [SerializeField] private List<string> _firstNames = new List<string> { "Jack" };
        [SerializeField] private List<string> _lastNames = new List<string> { "Miller" };

        public IReadOnlyList<string> FirstNames => _firstNames;
        public IReadOnlyList<string> LastNames => _lastNames;

        /// <summary>How many different full names the lists can make.</summary>
        public int CombinationCount => _firstNames.Count * _lastNames.Count;

        protected override void ValidateValues(List<string> errors)
        {
            CheckList(errors, "First name", _firstNames, MaxFirstNameLength);
            CheckList(errors, "Last name", _lastNames, MaxLastNameLength);
        }

        private static void CheckList(List<string> errors, string label, List<string> names, int maxLength)
        {
            if (names == null || names.Count == 0)
            {
                errors.Add(label + " list is empty.");
                return;
            }
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string name in names)
            {
                if (string.IsNullOrEmpty(name) || name.Length > maxLength)
                {
                    errors.Add(label + " '" + name + "' must be 1 to " + maxLength + " characters.");
                }
                else if (!IsPlainWord(name))
                {
                    errors.Add(label + " '" + name + "' may use letters, - and ' only (no spaces).");
                }
                else if (!seen.Add(name))
                {
                    errors.Add(label + " '" + name + "' is listed twice.");
                }
            }
        }

        private static bool IsPlainWord(string name)
        {
            foreach (char c in name)
            {
                if (!char.IsLetter(c) && c != '-' && c != '\'')
                {
                    return false;
                }
            }
            return true;
        }
    }
}
