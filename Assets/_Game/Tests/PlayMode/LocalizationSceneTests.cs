using System.Collections;
using GoldMineFrontier.Core;
using GoldMineFrontier.UI;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace GoldMineFrontier.Tests.PlayMode
{
    /// <summary>
    /// STEP 126-B Korean in the real scene: the Stats window's Language button turns every fixed text, the top bar and the tutorial into
    /// Korean at once (titles drawn bold) and back to English, and is remembered on the phone; every translated fixed text is in the table.
    /// (한국어 장면 테스트: 언어 버튼·고정 글자·위쪽 막대·튜토리얼)
    /// </summary>
    public class LocalizationSceneTests
    {
        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            LanguageSettings.Set(GameLanguage.English);
            yield return SceneManager.LoadSceneAsync("TestMine", LoadSceneMode.Single);
            yield return null;
            TutorialGuide.Current?.Progress.ResetToNewGame();
            yield return null;
        }

        [TearDown]
        public void TearDown()
        {
            LanguageSettings.Set(GameLanguage.English);
            TutorialGuide.Current?.Progress.ResetToNewGame();
        }

        private static void Press(Button button) =>
            ExecuteEvents.Execute(button.gameObject, new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left },
                ExecuteEvents.pointerClickHandler);

        private static StatsPanel Stats => Object.FindAnyObjectByType<StatsPanel>(FindObjectsInactive.Include);

        private static TMP_Text Fixed(string english) =>
            System.Array.Find(Object.FindObjectsByType<LocalizedText>(FindObjectsInactive.Include, FindObjectsSortMode.None), l => l.English == english)
                ?.GetComponent<TMP_Text>();

        // the menu button itself (cards in the windows have buttons with the same name)
        private static TMP_Text MenuLabel(string button) =>
            GameObject.Find("HUD/SafeArea/" + button).GetComponentInChildren<LocalizedText>(true).GetComponent<TMP_Text>();

        [UnityTest]
        public IEnumerator LanguageButton_TurnsTextsTopBarAndTutorialKorean_AndBack()
        {
            StatsPanel stats = Stats;
            stats.Open();
            Assert.AreEqual("Language: English", stats.LanguageText.text);
            TMP_Text hire = MenuLabel("HireButton");
            Assert.AreEqual("Hire", hire.text);

            Press(stats.LanguageButton);
            yield return null;
            Assert.AreEqual(GameLanguage.Korean, LanguageSettings.Language);
            Assert.AreEqual("언어: 한국어", stats.LanguageText.text);
            Assert.AreEqual("통계", Fixed("Statistics").text, "the window title");
            Assert.AreEqual(PlayerPrefs.GetInt(LanguageSettings.Key, -1), (int)GameLanguage.Korean, "remembered on the phone");
            stats.Close();
            yield return null;
            // the menu buttons hide while the window is open and follow the language when they show again
            Assert.AreEqual("고용", hire.text, "a menu button");
            Assert.IsTrue((hire.fontStyle & FontStyles.Bold) != 0, "Korean on a button is bold");
            var hud = Object.FindAnyObjectByType<HudController>();
            hud.Refresh();
            StringAssert.Contains("일차", hud.TimeText.text, "the top bar");
            StringAssert.StartsWith("금 ", hud.GoldText.text);
            TutorialGuide guide = TutorialGuide.Current;
            guide.CheckNow();
            guide.Refresh();
            // earlier tests may leave miners in the scene, so the box can be on any step or flashing "Done!"
            var korean = new System.Collections.Generic.List<string> { Loc.T(TutorialRules.DoneText) };
            foreach (TutorialStep step in System.Enum.GetValues(typeof(TutorialStep)))
                korean.Add(TutorialRules.Text(step));
            CollectionAssert.Contains(korean, guide.StepText.text, "the tutorial");
            Assert.AreEqual("고용을 눌러 첫 광부를 고용하세요.", TutorialRules.Text(TutorialStep.HireMiner), "the tutorial in Korean");
            Assert.AreEqual("완료!", Loc.T(TutorialRules.DoneText));

            stats.Open();
            Press(stats.LanguageButton);
            yield return null;
            Assert.AreEqual("Language: English", stats.LanguageText.text);
            Assert.AreEqual("Statistics", Fixed("Statistics").text);
            stats.Close();
            yield return null;
            Assert.AreEqual("Hire", hire.text);
            Assert.IsTrue((hire.fontStyle & FontStyles.Bold) == 0, "English stays as it was");
            hud.Refresh();
            StringAssert.StartsWith("Day ", hud.TimeText.text);
        }

        [Test]
        public void EveryTranslatedFixedText_IsInTheTable_AndTheLanguageButtonIsThere()
        {
            LocalizedText[] texts = Object.FindObjectsByType<LocalizedText>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            Assert.Greater(texts.Length, 90, "menu buttons, window titles, labels");
            foreach (LocalizedText text in texts)
            {
                Assert.IsTrue(Loc.Korean.ContainsKey(text.English), "\"" + text.English + "\" is in the table");
                Assert.AreEqual(text.English, text.GetComponent<TMP_Text>().text, "English while English is chosen");
            }
            Assert.IsNotNull(Stats.LanguageButton);
            Assert.IsNotNull(Stats.LanguageButton.GetComponent<ClickSound>(), "clicks like every button");
        }
    }
}
