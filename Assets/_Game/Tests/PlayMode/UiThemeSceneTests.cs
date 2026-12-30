using System.Collections;
using GoldMineFrontier.Core;
using GoldMineFrontier.UI;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace GoldMineFrontier.Tests.PlayMode
{
    /// <summary>
    /// STEP 120 sample screens in the game: the top bar shows the money, time, gold and ore icons and its numbers in the theme font,
    /// the speed button in use is yellow; the fuel tank window has the theme panel and buttons (easy to touch, close icon) and opens
    /// and closes with its short transition — also while the game is paused.
    /// (샘플 화면: 상단 바 아이콘·숫자 글꼴·노란 배속 버튼, 연료 탱크 창 테마·버튼 크기·닫기 아이콘·일시정지 중 열기/닫기 전환)
    /// </summary>
    public class UiThemeSceneTests
    {
        private HudController _hud;
        private FuelTankPanel _fuel;
        private SelectionController _selection;

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            yield return SceneManager.LoadSceneAsync("TestMine", LoadSceneMode.Single);
            yield return null;
            _hud = Object.FindAnyObjectByType<HudController>();
            _fuel = Object.FindAnyObjectByType<FuelTankPanel>();
            _selection = Object.FindAnyObjectByType<SelectionController>();
            Assert.IsNotNull(_hud);
            Assert.IsNotNull(_fuel);
            Assert.IsNotNull(_selection);
        }

        [TearDown]
        public void TearDown()
        {
            if (GameTimeSystem.Current != null)
            {
                GameTimeSystem.Current.SetSpeed(1f);
                GameTimeSystem.Current.Resume();
            }
            Object.FindAnyObjectByType<SelectionController>()?.SetSelection(null);
        }

        [Test]
        public void TopBar_ShowsIcons_AndThemeNumbers()
        {
            Transform bar = _hud.MoneyText.transform.parent;
            UiTheme theme = bar.GetComponent<ThemedImage>().Theme;
            Assert.IsNotNull(theme, "the top bar uses the theme");
            foreach (string name in new[] { "MoneyIcon", "TimeIcon", "GoldIcon", "OreIcon" })
            {
                Transform icon = bar.Find(name);
                Assert.IsNotNull(icon, name);
                Assert.AreSame(theme.IconFont, icon.GetComponent<TMP_Text>().font, name + " draws with the icon font");
                Assert.AreEqual(UiTheme.Glyph(icon.GetComponent<ThemedIcon>().Icon), icon.GetComponent<TMP_Text>().text);
            }
            Assert.AreEqual(UiIcon.Money, bar.Find("MoneyIcon").GetComponent<ThemedIcon>().Icon);
            Assert.AreEqual(UiIcon.Gold, bar.Find("GoldIcon").GetComponent<ThemedIcon>().Icon);
            foreach (TMP_Text value in new[] { _hud.MoneyText, _hud.TimeText, _hud.GoldText, _hud.OreText })
            {
                Assert.AreSame(theme.HeadingFont, value.font, value.name + " uses the number font");
            }
            Assert.AreEqual(theme.ColorOf(UiColorRole.Money), _hud.MoneyText.color);
            Assert.AreEqual(theme.ColorOf(UiColorRole.Gold), _hud.GoldText.color);
        }

        [UnityTest]
        public IEnumerator SpeedButtonInUse_IsYellow()
        {
            UiTheme theme = _hud.MoneyText.transform.parent.GetComponent<ThemedImage>().Theme;
            GameTimeSystem.Current.Resume();
            GameTimeSystem.Current.SetSpeed(1f);
            yield return null;
            Button[] speeds = _hud.SpeedButtons;
            Assert.AreEqual(theme.ButtonColorOf(ButtonRole.Primary), speeds[0].targetGraphic.color, "1x in use");
            Assert.AreEqual(theme.ButtonColorOf(ButtonRole.Secondary), speeds[1].targetGraphic.color, "2x not in use");
            GameTimeSystem.Current.Pause();
            yield return null;
            Assert.AreEqual(theme.ButtonColorOf(ButtonRole.Primary), _hud.PauseButton.targetGraphic.color, "pause in use");
            Assert.AreSame(theme.IconFont, _hud.PauseButton.GetComponentInChildren<TMP_Text>().font, "pause shows the icon");
        }

        [UnityTest]
        public IEnumerator FuelTankWindow_UsesTheTheme_AndOpensAndClosesWhilePaused()
        {
            GameTimeSystem.Current.Pause();
            _selection.SetSelection(_fuel.FuelTank);
            _fuel.Refresh();
            Assert.IsTrue(_fuel.IsOpen);
            Assert.IsNotNull(_fuel.Transition, "the window has its transition");
            var group = _fuel.Panel.GetComponent<CanvasGroup>();
            Assert.Less(group.alpha, 1f, "it starts faded");
            yield return new WaitForSecondsRealtime(0.3f);
            Assert.AreEqual(1f, group.alpha, 0.001f, "fully shown although the game is paused");
            Assert.AreEqual(Vector3.one, _fuel.Panel.transform.localScale);

            UiTheme theme = _fuel.Panel.GetComponent<ThemedImage>().Theme;
            Assert.AreEqual(theme.ColorOf(UiColorRole.Panel), _fuel.Panel.GetComponent<Image>().color);
            Assert.AreEqual(ButtonRole.Primary, _fuel.BuyButton.GetComponent<ThemedButton>().Role);
            Assert.AreEqual(theme.ButtonColorOf(ButtonRole.Primary), _fuel.BuyButton.targetGraphic.color);
            Assert.GreaterOrEqual(((RectTransform)_fuel.BuyButton.transform).rect.height, theme.MinTouchSize - 0.5f, "Buy is easy to touch");
            Transform close = _fuel.Panel.transform.Find("Header/CloseButton");
            Assert.AreEqual(UiTheme.Glyph(UiIcon.Close), close.GetComponentInChildren<TMP_Text>().text, "close shows the close icon");
            Assert.AreSame(theme.HeadingFont, _fuel.Panel.transform.Find("Header/TitleText").GetComponent<TMP_Text>().font);

            _selection.SetSelection(null);
            _fuel.Refresh();
            Assert.IsFalse(_fuel.IsOpen, "counts as closed at once");
            Assert.IsTrue(_fuel.Panel.activeSelf, "still fading out");
            Assert.IsFalse(group.blocksRaycasts, "a closing window takes no taps");
            yield return new WaitForSecondsRealtime(0.3f);
            Assert.IsFalse(_fuel.Panel.activeSelf, "switched off after fading");
        }
    }
}
