using System;
using UnityEngine;

namespace GoldMineFrontier.UI
{
    /// <summary>
    /// The screen language (STEP 126-B, developer decision): until the player picks one it follows the phone (a Korean phone shows Korean,
    /// any other English); the Stats window's Language button picks and remembers it on the phone with PlayerPrefs, apart from the save file.
    /// (언어 설정: 처음엔 폰 언어, 고르면 폰에 기억)
    /// </summary>
    public static class LanguageSettings
    {
        public const string Key = "settings.language";

        private static bool _loaded;
        private static GameLanguage _language;

        /// <summary>Called after the language changed.</summary>
        public static event Action Changed;

        public static GameLanguage Language
        {
            get
            {
                Load();
                return _language;
            }
        }

        /// <summary>The language a phone language starts with: Korean for Korean, English for every other.</summary>
        public static GameLanguage FromPhone(SystemLanguage phone) => phone == SystemLanguage.Korean ? GameLanguage.Korean : GameLanguage.English;

        /// <summary>English ↔ Korean (the Language button).</summary>
        public static GameLanguage Next(GameLanguage language) => language == GameLanguage.Korean ? GameLanguage.English : GameLanguage.Korean;

        /// <summary>The Language button: "Language: English" or "언어: 한국어" (always in its own language).</summary>
        public static string Label(GameLanguage language) => language == GameLanguage.Korean ? "언어: 한국어" : "Language: English";

        /// <summary>Picks and remembers the language.</summary>
        public static void Set(GameLanguage language)
        {
            bool changed = Language != language;
            _language = language;
            PlayerPrefs.SetInt(Key, (int)language);
            PlayerPrefs.Save();
            if (changed)
            {
                Changed?.Invoke();
            }
        }

        /// <summary>Forgets the cached value so the next read comes from PlayerPrefs again (tests).</summary>
        public static void Reload() => _loaded = false;

        private static void Load()
        {
            if (_loaded)
            {
                return;
            }
            int stored = PlayerPrefs.GetInt(Key, -1);
            _language = stored == (int)GameLanguage.English || stored == (int)GameLanguage.Korean
                ? (GameLanguage)stored
                : FromPhone(Application.systemLanguage);
            _loaded = true;
        }
    }
}
