using System.Collections;
using GoldMineFrontier.Core;
using GoldMineFrontier.Mining;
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

        [UnityTest]
        public IEnumerator Windows_WriteKorean_KoreanButtonTextIsBold_EnglishNamesAreNot()
        {
            LanguageSettings.Set(GameLanguage.Korean);
            var hire = Object.FindAnyObjectByType<HirePanel>(FindObjectsInactive.Include);
            hire.Open();
            yield return null;
            yield return null;
            StringAssert.StartsWith("일꾼 ", hire.WorkerCountText.text, "the worker count");
            StringAssert.StartsWith("새 명단", hire.NextListText.text);
            CandidateCardView card = Object.FindAnyObjectByType<CandidateCardView>();
            StringAssert.Contains("/ 일", card.SalaryText.text, "wage per day");
            Assert.IsTrue(card.HireButtonText.text.StartsWith("고용 ") || card.HireButtonText.text.EndsWith(" 필요") || card.HireButtonText.text == "정원 초과",
                card.HireButtonText.text);
            Assert.IsTrue((card.HireButtonText.fontStyle & FontStyles.Bold) != 0, "Korean on a button is bold");
            Assert.IsTrue((card.NameText.fontStyle & FontStyles.Bold) == 0, "an English name stays as designed");
            hire.Close();

            StatsPanel stats = Stats;
            stats.Open();
            stats.Refresh();
            yield return null;
            StringAssert.Contains("어제", stats.TableText.text, "the table columns");
            StringAssert.Contains("캐낸 광석", stats.TableText.text, "the table rows");
            StringAssert.StartsWith("효과음:", stats.SoundText.text);

            Press(stats.LanguageButton);
            yield return null;
            yield return null;
            StringAssert.Contains("Yesterday", stats.TableText.text, "back to English at once");
            StringAssert.StartsWith("Sound:", stats.SoundText.text);
            stats.Close();
            hire.Open();
            yield return null;
            yield return null;
            StringAssert.StartsWith("Workers ", hire.WorkerCountText.text);
            Assert.IsTrue((card.HireButtonText.fontStyle & FontStyles.Bold) == 0, "English buttons are not made bold");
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

        [UnityTest]
        public IEnumerator BuildingAndVeinWindows_WriteKorean_AndBack()
        {
            // STEP 126-B2-b: the gold vault, guard post, crusher and vein windows write their sentences in Korean
            LanguageSettings.Set(GameLanguage.Korean);
            var selection = Object.FindAnyObjectByType<SelectionController>();
            var vault = Object.FindAnyObjectByType<GoldVaultPanel>(FindObjectsInactive.Include);
            selection.SetSelection(vault.Vault);
            yield return null;
            yield return null;
            Assert.IsTrue(vault.IsOpen);
            Assert.IsTrue(Loc.HasKorean(vault.StatusText.text), vault.StatusText.text);
            Assert.IsTrue(Loc.HasKorean(vault.SellAllText.text), vault.SellAllText.text);
            StringAssert.StartsWith("문", vault.DoorText.text, "the door line");

            var post = Object.FindAnyObjectByType<GuardPostPanel>(FindObjectsInactive.Include);
            selection.SetSelection(post.Post);
            yield return null;
            yield return null;
            Assert.IsTrue(post.IsOpen);
            StringAssert.StartsWith("경비원 ", post.CountText.text);
            StringAssert.StartsWith("초소 주변 ", post.ZoneText.text);
            StringAssert.StartsWith("1명당 ", post.WageText.text);
            Assert.IsTrue(Loc.HasKorean(post.HireText.text), post.HireText.text);

            var crusher = Object.FindAnyObjectByType<CrusherPanel>(FindObjectsInactive.Include);
            selection.SetSelection(crusher.Crusher);
            yield return null;
            yield return null;
            Assert.IsTrue(crusher.IsOpen);
            StringAssert.StartsWith("투입구 ", crusher.HopperText.text);
            StringAssert.StartsWith("파쇄기: ", crusher.CrusherText.text);
            StringAssert.StartsWith("자동 요청: ", crusher.AutoText.text);
            Assert.IsTrue(Loc.HasKorean(crusher.RequestsTitleText.text), crusher.RequestsTitleText.text);

            var veins = Object.FindAnyObjectByType<VeinInfoPanel>(FindObjectsInactive.Include);
            var vein = GameObject.Find("TestMine/OreVeins/Vein_TestB").GetComponent<OreVeinView>();
            vein.Link();
            selection.SetSelection(vein.GetComponent<SelectableObject>());
            yield return null;
            yield return null;
            Assert.IsTrue(veins.IsOpen);
            Assert.IsTrue(Loc.HasKorean(veins.TitleText.text), veins.TitleText.text);
            Assert.IsTrue(Loc.HasKorean(veins.StatusText.text), veins.StatusText.text);
            Assert.IsTrue(Loc.HasKorean(veins.StopButtonText.text), veins.StopButtonText.text);
            Assert.IsTrue((veins.StopButtonText.fontStyle & FontStyles.Bold) != 0, "Korean on a button is bold");

            selection.SetSelection(null);
            yield return null;
            LanguageSettings.Set(GameLanguage.English);
            selection.SetSelection(vault.Vault);
            yield return null;
            yield return null;
            StringAssert.StartsWith("Door", vault.DoorText.text, "English again");
            selection.SetSelection(null);
        }
    }
}
