using System.Collections;
using GoldMineFrontier.Stats;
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
    /// STEP 121 main HUD and menu: the top bar shows the gold made today (back to zero the next day); the five menu buttons along the
    /// bottom have their icons and the theme, are easy to touch and open their screens; the notices keep the colour their screen
    /// gives them; the raid banner is red with a warning icon.
    /// (메인 HUD: 오늘 생산량, 아래 메뉴 버튼 5개 아이콘·테마·크기·열기, 알림 색 유지, 습격 띠 빨강·경고 아이콘)
    /// </summary>
    public class MainHudSceneTests
    {
        private static readonly (string Name, UiIcon Icon)[] Menu =
        {
            ("HireButton", UiIcon.Hire), ("CrewButton", UiIcon.Crew), ("ShopButton", UiIcon.Shop),
            ("StatsButton", UiIcon.Stats), ("BuildButton", UiIcon.Build)
        };

        private HudController _hud;
        private Transform _safe;

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            yield return SceneManager.LoadSceneAsync("TestMine", LoadSceneMode.Single);
            yield return null;
            _hud = Object.FindAnyObjectByType<HudController>();
            Assert.IsNotNull(_hud);
            _safe = _hud.transform.Find("SafeArea");
        }

        [TearDown]
        public void TearDown()
        {
            StatsSystem.Current?.Book?.ResetToNewGame();
        }

        [Test]
        public void TopBar_ShowsGoldMadeToday_AndStartsAgainTheNextDay()
        {
            Assert.IsNotNull(_hud.TodayText, "today's gold is in the top bar");
            StatsBook book = StatsSystem.Current.Book;
            book.Today.goldMg = 12_300;
            _hud.Refresh();
            Assert.AreEqual("+12.30 g today", _hud.TodayText.text);
            Assert.IsTrue(book.StartDay(book.Today.day + 1));
            _hud.Refresh();
            Assert.AreEqual("+0.00 g today", _hud.TodayText.text, "a new day starts at zero");
            Assert.AreEqual(UiIcon.Factory, _hud.TodayText.transform.parent.Find("TodayIcon").GetComponent<ThemedIcon>().Icon);
        }

        [Test]
        public void MenuButtons_HaveIcons_TheTheme_AndAreEasyToTouch()
        {
            foreach ((string name, UiIcon icon) in Menu)
            {
                Transform button = _safe.Find(name);
                Assert.IsNotNull(button, name);
                var themed = button.GetComponent<ThemedButton>();
                Assert.IsNotNull(themed, name + " uses the theme");
                Assert.AreEqual(ButtonRole.Secondary, themed.Role);
                Assert.AreEqual(themed.Theme.ButtonColorOf(ButtonRole.Secondary), button.GetComponent<Button>().targetGraphic.color);
                Transform iconPart = button.Find("Icon");
                Assert.IsNotNull(iconPart, name + " icon");
                Assert.AreEqual(icon, iconPart.GetComponent<ThemedIcon>().Icon, name);
                Assert.AreEqual(UiTheme.Glyph(icon), iconPart.GetComponent<TMP_Text>().text);
                Assert.GreaterOrEqual(((RectTransform)button).rect.height, themed.Theme.MinTouchSize, name + " is easy to touch");
                var label = (RectTransform)button.Find("Label");
                Assert.Greater(label.offsetMin.x, 60f, name + " word sits right of the icon");
                Assert.AreSame(themed.Theme.HeadingFont, label.GetComponent<TMP_Text>().font);
            }
        }

        [UnityTest]
        public IEnumerator MenuButtons_OpenTheirScreens()
        {
            var hire = Object.FindAnyObjectByType<HirePanel>();
            hire.OpenButton.onClick.Invoke();
            Assert.IsTrue(hire.IsOpen, "Hire");
            hire.Close();
            yield return null;
            var crew = Object.FindAnyObjectByType<CrewPanel>();
            crew.OpenButton.onClick.Invoke();
            Assert.IsTrue(crew.IsOpen, "Crew");
            crew.Close();
            yield return null;
            var shop = Object.FindAnyObjectByType<ShopPanel>();
            shop.OpenButton.onClick.Invoke();
            Assert.IsTrue(shop.IsOpen, "Shop");
            shop.Close();
            yield return null;
            var stats = Object.FindAnyObjectByType<StatsPanel>();
            stats.OpenButton.onClick.Invoke();
            Assert.IsTrue(stats.IsOpen, "Stats");
            stats.Close();
            yield return null;
            var build = Object.FindAnyObjectByType<BuildMenuPanel>();
            build.OpenButton.onClick.Invoke();
            Assert.IsTrue(build.IsOpen, "Build");
            build.Close();
            yield return null;
        }

        [Test]
        public void Notices_KeepTheColourTheirScreenGives()
        {
            foreach (string name in new[] { "PayrollNotice", "CostsNotice", "BuildNotice" })
            {
                Transform notice = _safe.Find(name);
                var text = notice.Find("Text").GetComponent<TMP_Text>();
                var themed = text.GetComponent<ThemedText>();
                Assert.IsNotNull(themed, name);
                Assert.IsFalse(themed.SetsColor, name + " colour stays the screen's (green paid, red owed)");
                text.color = Color.red;
                themed.Apply();
                Assert.AreEqual(Color.red, text.color, name);
                Assert.AreSame(themed.Theme.HeadingFont, text.font, name + " font");
                Assert.AreEqual(themed.Theme.ColorOf(UiColorRole.Panel), notice.GetComponent<Image>().color);
            }
        }

        [Test]
        public void RaidBanner_IsRed_WithAWarningIcon()
        {
            Transform banner = _safe.Find("RaidBanner");
            UiTheme theme = banner.GetComponent<ThemedImage>().Theme;
            Assert.AreEqual(theme.ColorOf(UiColorRole.Danger), banner.GetComponent<Image>().color);
            Assert.AreEqual(UiIcon.Warning, banner.Find("WarningIcon").GetComponent<ThemedIcon>().Icon);
            Transform cancel = _safe.Find("GuardMoveBanner/CancelButton");
            Assert.AreEqual(ButtonRole.Secondary, cancel.GetComponent<ThemedButton>().Role);
        }
    }
}
