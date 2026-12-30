using System.Collections.Generic;
using UnityEngine;

namespace GoldMineFrontier.UI
{
    /// <summary>
    /// Screen text in the chosen language (STEP 126-B): English is written in the code and the scene; <see cref="T"/> gives the Korean line
    /// from the table (Resources/Localization/ko.txt, one "English[TAB]Korean" pair a line) when Korean is chosen, and the English text
    /// when Korean is not chosen or the line is not in the table — never an empty or broken text. (화면 글자 번역: 영어 → 한국어 표)
    /// </summary>
    public static class Loc
    {
        /// <summary>The Korean table under a Resources folder.</summary>
        public const string KoreanTablePath = "Localization/ko";

        private static Dictionary<string, string> _korean;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => _korean = null;

        /// <summary>The Korean table (loaded once).</summary>
        public static IReadOnlyDictionary<string, string> Korean
        {
            get
            {
                if (_korean == null)
                {
                    var asset = Resources.Load<TextAsset>(KoreanTablePath);
                    _korean = Parse(asset != null ? asset.text : "", null);
                }
                return _korean;
            }
        }

        /// <summary>The text in the chosen language.</summary>
        public static string T(string english)
        {
            if (string.IsNullOrEmpty(english) || LanguageSettings.Language != GameLanguage.Korean)
            {
                return english;
            }
            return Korean.TryGetValue(english, out string korean) ? korean : english;
        }

        /// <summary>
        /// Korean letters come from the regular-weight Noto Sans KR next to the bold Oswald titles, so in Korean a title, heading, button
        /// label or number text is drawn bold; in English it is not.
        /// </summary>
        public static void StyleTitle(TMPro.TMP_Text text)
        {
            var themed = text.GetComponent<ThemedText>();
            bool title = themed == null || themed.Role != TextRole.Body && themed.Role != TextRole.Small;
            bool bold = title && LanguageSettings.Language == GameLanguage.Korean;
            TMPro.FontStyles style = bold ? text.fontStyle | TMPro.FontStyles.Bold : text.fontStyle & ~TMPro.FontStyles.Bold;
            if (style != text.fontStyle)
            {
                text.fontStyle = style;
            }
        }

        /// <summary>
        /// Reads a table: one "English[TAB]translation" pair a line; empty lines and lines starting with # are skipped; "\n" in a text is a
        /// new line. English texts listed twice go into <paramref name="duplicates"/> (the last one wins).
        /// </summary>
        public static Dictionary<string, string> Parse(string text, List<string> duplicates)
        {
            var table = new Dictionary<string, string>(System.StringComparer.Ordinal);
            foreach (string raw in (text ?? "").Split('\n'))
            {
                string line = raw.TrimEnd('\r');
                if (line.Length == 0 || line[0] == '#')
                {
                    continue;
                }
                int tab = line.IndexOf('\t');
                if (tab <= 0 || tab == line.Length - 1)
                {
                    continue;
                }
                string english = line.Substring(0, tab).Replace("\\n", "\n");
                string translated = line.Substring(tab + 1).Replace("\\n", "\n");
                if (table.ContainsKey(english))
                {
                    duplicates?.Add(english);
                }
                table[english] = translated;
            }
            return table;
        }
    }
}
