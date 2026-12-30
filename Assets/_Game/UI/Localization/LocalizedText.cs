using TMPro;
using UnityEngine;

namespace GoldMineFrontier.UI
{
    /// <summary>
    /// A fixed scene text (a button name, a window title) shown in the chosen language (STEP 126-B): it keeps the English text and writes
    /// <see cref="Loc.T"/> of it when it turns on and when the language changes. Only on texts the code never writes.
    /// (장면 고정 글자 번역: 영어 원문을 기억하고 언어가 바뀌면 다시 씀)
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(TMP_Text))]
    public sealed class LocalizedText : MonoBehaviour
    {
        [SerializeField] private string _english;

        public string English => _english;

        /// <summary>Sets the English text (Set Up Localization; the scene keeps the English text, it is translated when the game runs).</summary>
        public void Set(string english)
        {
            _english = english;
            if (Application.isPlaying)
            {
                Apply();
            }
        }

        private void OnEnable()
        {
            LanguageSettings.Changed += Apply;
            Apply();
        }

        private void OnDisable() => LanguageSettings.Changed -= Apply;

        public void Apply()
        {
            var text = GetComponent<TMP_Text>();
            string shown = Loc.T(_english);
            if (text != null && !string.IsNullOrEmpty(_english) && text.text != shown)
            {
                text.text = shown;
            }
            if (text != null)
            {
                Loc.StyleTitle(text);
            }
        }
    }
}
