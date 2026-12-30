using GoldMineFrontier.UI;
using NUnit.Framework;
using UnityEngine;

namespace GoldMineFrontier.Tests.PlayMode
{
    /// <summary>
    /// STEP 126-B: every test runs with English screen texts (the computer may be Korean, which the game would follow), and the language
    /// the developer chose is put back afterwards. (테스트는 영어로, 끝나면 개발자가 고른 언어로 되돌림)
    /// </summary>
    [SetUpFixture]
    public class EnglishDuringTests
    {
        private bool _had;
        private int _value;

        [OneTimeSetUp]
        public void English()
        {
            _had = PlayerPrefs.HasKey(LanguageSettings.Key);
            _value = PlayerPrefs.GetInt(LanguageSettings.Key, 0);
            LanguageSettings.Set(GameLanguage.English);
        }

        [OneTimeTearDown]
        public void PutBack()
        {
            if (_had)
            {
                PlayerPrefs.SetInt(LanguageSettings.Key, _value);
            }
            else
            {
                PlayerPrefs.DeleteKey(LanguageSettings.Key);
            }
            PlayerPrefs.Save();
            LanguageSettings.Reload();
        }
    }
}
