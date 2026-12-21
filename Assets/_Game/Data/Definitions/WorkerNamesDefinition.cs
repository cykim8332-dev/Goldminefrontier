using System;
using System.Collections.Generic;
using UnityEngine;

namespace GoldMineFrontier.Data
{
    /// <summary>
    /// Name lists for hiring candidates (STEP 055, developer decision: English names — the UI font has no Korean yet).
    /// A candidate's name is one first name + " " + one last name, so the longest name fits the worker name limit (24).
    /// First names are marked as women's or men's, so a miner's name fits the person the player sees (STEP 114).
    /// (채용 후보 이름 목록: 이름 + 성. 영어 — 지금 글꼴에 한글이 없음. 여성 이름 표시로 모습과 이름을 맞춤)
    /// </summary>
    [CreateAssetMenu(menuName = "Gold Mine Frontier/Worker Names Definition", fileName = "WorkerNames_New")]
    public sealed class WorkerNamesDefinition : GameDefinition
    {
        public const int MaxFirstNameLength = 11;
        public const int MaxLastNameLength = 12;

        [SerializeField] private List<string> _firstNames = new List<string> { "Jack" };

        [Tooltip("Which of the first names are women's; all others are men's.")]
        [SerializeField] private List<string> _womensNames = new List<string>();

        [Tooltip("Chance in % that a candidate is a woman (types that are women only always are).")]
        [SerializeField, Range(0, 100)] private int _womenPercent = 25;

        [SerializeField] private List<string> _lastNames = new List<string> { "Miller" };

        public IReadOnlyList<string> FirstNames => _firstNames;
        public IReadOnlyList<string> LastNames => _lastNames;

        public int WomenPercent => _womenPercent;

        /// <summary>The women's or the men's first names, in list order.</summary>
        public List<string> FirstNamesOf(bool women) => _firstNames.FindAll(n => IsWomans(n) == women);

        /// <summary>Whether a full name is a woman's (true) or a man's (false); null when its first name is not in the list.</summary>
        public bool? IsWomansName(string fullName)
        {
            string first = (fullName ?? "").Split(' ')[0];
            return IsWomans(first) ? true : _firstNames.Contains(first) ? false : (bool?)null;
        }

        private bool IsWomans(string firstName) => _womensNames.Contains(firstName);

        /// <summary>How many different full names the lists can make.</summary>
        public int CombinationCount => _firstNames.Count * _lastNames.Count;

        protected override void ValidateValues(List<string> errors)
        {
            CheckList(errors, "First name", _firstNames, MaxFirstNameLength);
            CheckList(errors, "Last name", _lastNames, MaxLastNameLength);
            foreach (string name in _womensNames)
            {
                if (!_firstNames.Contains(name))
                {
                    errors.Add("Woman's name '" + name + "' is not in the first name list.");
                }
            }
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
