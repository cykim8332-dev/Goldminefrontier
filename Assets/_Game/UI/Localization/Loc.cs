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

        /// <summary>
        /// Outside play mode (editor setup menus that write scene texts) every text stays English, so no Korean is ever saved into the
        /// scene; tests that check the Korean lines turn this on and off again.
        /// </summary>
        public static bool TranslateOutsidePlayMode { get; set; }

        /// <summary>True while the screen shows Korean (the language is Korean and the game is playing, or a test turned it on).</summary>
        public static bool Translating =>
            LanguageSettings.Language == GameLanguage.Korean && (Application.isPlaying || TranslateOutsidePlayMode);

        /// <summary>The text in the chosen language.</summary>
        public static string T(string english)
        {
            if (string.IsNullOrEmpty(english) || !Translating)
            {
                return english;
            }
            return Korean.TryGetValue(english, out string korean) ? korean : english;
        }

        /// <summary>
        /// A sentence with numbers or names: the English pattern ("Workers {0} / {1}") is looked up like <see cref="T"/> and the values are
        /// put in its {0}, {1} … places, so Korean can put them in its own order ("오늘 {0}"). (숫자·이름이 들어가는 문장)
        /// </summary>
        public static string F(string englishPattern, params object[] values) =>
            string.Format(System.Globalization.CultureInfo.InvariantCulture, T(englishPattern), values);

        /// <summary>Game time left: "5h 07m" or "7m" ("5시간 07분", "7분").</summary>
        public static string HoursMinutes(long minutes)
        {
            long hours = minutes / 60;
            long rest = minutes % 60;
            return hours > 0 ? F("{0}h {1:00}m", hours, rest) : F("{0}m", rest);
        }

        /// <summary>
        /// Korean letters come from the regular-weight Noto Sans KR next to the bold Oswald titles, so a title, heading, button label or
        /// number text that shows Korean letters is drawn bold (STEP 126-B); English-only texts (names, numbers) stay as designed.
        /// Checked whenever a text changes (TMP tells every change), so the windows' own texts follow too.
        /// </summary>
        public static void StyleTitle(TMPro.TMP_Text text)
        {
            if (text == null)
            {
                return;
            }
            bool want = Translating && IsTitle(text) && HasKorean(text.text);
            bool isBold = (text.fontStyle & TMPro.FontStyles.Bold) != 0;
            if (want && !isBold)
            {
                text.fontStyle |= TMPro.FontStyles.Bold;
                Bolded.Add(text);
            }
            else if (!want && Bolded.Remove(text) && isBold)
            {
                text.fontStyle &= ~TMPro.FontStyles.Bold; // only the bold this made, never a bold the text has by design
            }
        }

        /// <summary>True for a themed title / heading / button / number text, or an unthemed text that is a fixed label or a button's.</summary>
        public static bool IsTitle(TMPro.TMP_Text text)
        {
            var themed = text.GetComponent<ThemedText>();
            if (themed != null)
            {
                return themed.IsTitle;
            }
            return text.GetComponent<LocalizedText>() != null || text.GetComponentInParent<UnityEngine.UI.Button>(true) != null;
        }

        /// <summary>True if the text has a Hangul syllable.</summary>
        public static bool HasKorean(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return false;
            }
            foreach (char c in text)
            {
                if (c >= '\uAC00' && c <= '\uD7A3')
                {
                    return true;
                }
            }
            return false;
        }

        private static readonly HashSet<TMPro.TMP_Text> Bolded = new HashSet<TMPro.TMP_Text>();
        private static readonly List<TMPro.TMP_Text> Changed = new List<TMPro.TMP_Text>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void WatchTexts()
        {
            Bolded.Clear();
            Changed.Clear();
            TMPro.TMPro_EventManager.TEXT_CHANGED_EVENT.Remove(OnTextChanged);
            TMPro.TMPro_EventManager.TEXT_CHANGED_EVENT.Add(OnTextChanged);
            Canvas.willRenderCanvases -= StyleChanged;
            Canvas.willRenderCanvases += StyleChanged;
        }

        // TMP tells a change at the end of drawing the text, where a new style would be lost; it is applied just before the next drawing
        private static void OnTextChanged(Object changed)
        {
            if (changed is TMPro.TMP_Text text && Translating | Bolded.Contains(text))
            {
                Changed.Add(text);
            }
        }

        private static void StyleChanged()
        {
            if (Changed.Count == 0)
            {
                return;
            }
            for (int i = 0; i < Changed.Count; i++)
            {
                StyleTitle(Changed[i]);
            }
            Changed.Clear();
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
