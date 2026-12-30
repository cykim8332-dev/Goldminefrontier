using System.Collections;
using GoldMineFrontier.Core;
using GoldMineFrontier.Economy;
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
    /// STEP 123-A build screens in the real scene: the build menu, the placing buttons and the building window wear the theme
    /// (yellow Place / Build / Upgrade, grey Rotate / Cancel / Move / Keep, red Demolish); every button is easy to touch; the
    /// placing status line uses the theme's green when the building fits and red when it does not; the build menu and placing bring
    /// back only the buttons they hid; the production alert is drawn under every window.
    /// (건설 화면: 테마·버튼 색, 터치 크기, 설치 안내 색, 숨긴 버튼 복원, 알림은 창 아래)
    /// </summary>
    public class ConstructionUiSceneTests
    {
        private Transform _safe;
        private UiTheme _theme;
        private BuildMenuPanel _menu;
        private BuildPreviewController _preview;

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            yield return SceneManager.LoadSceneAsync("TestMine", LoadSceneMode.Single);
            yield return null;
            EconomySystem.Current.Wallet.ResetToNewGame();
            _safe = Object.FindAnyObjectByType<HudController>().transform.Find("SafeArea");
            _theme = _safe.Find("BuildPanel").GetComponent<ThemedImage>().Theme;
            Assert.IsNotNull(_theme, "the build menu uses the theme");
            _menu = Object.FindAnyObjectByType<BuildMenuPanel>();
            _preview = Object.FindAnyObjectByType<BuildPreviewController>();
        }

        [TearDown]
        public void TearDown()
        {
            if (_preview != null && _preview.IsActive)
            {
                _preview.Cancel();
            }
            _menu?.Close();
            Object.FindAnyObjectByType<SelectionController>()?.SetSelection(null);
            EconomySystem.Current?.Wallet?.ResetToNewGame();
        }

        private ButtonRole RoleOf(string path)
        {
            var button = _safe.Find(path).GetComponent<ThemedButton>();
            Assert.IsNotNull(button, path + " is themed");
            Assert.AreSame(_theme, button.Theme, path);
            return button.Role;
        }

        [Test]
        public void BuildWindows_WearTheTheme()
        {
            foreach (string name in new[] { "BuildPanel", "BuildingPanel" })
            {
                Assert.AreSame(_theme, _safe.Find(name).GetComponent<ThemedImage>().Theme, name);
            }
            foreach (BuildingCardView card in _menu.Cards)
            {
                Assert.AreEqual(ButtonRole.Primary, card.ChooseButton.GetComponent<ThemedButton>().Role, "Place is yellow");
                Assert.AreEqual(UiColorRole.PanelHeader, card.GetComponent<ThemedImage>().ColorRole);
            }
            Assert.AreEqual(ButtonRole.Primary, RoleOf("BuildControls/BuildButton"), "Build yellow");
            Assert.AreEqual(ButtonRole.Secondary, RoleOf("BuildControls/RotateButton"));
            Assert.AreEqual(ButtonRole.Secondary, RoleOf("BuildControls/CancelButton"));
            Assert.AreEqual(ButtonRole.Primary, RoleOf("BuildingPanel/UpgradeRow/UpgradeButton"));
            Assert.AreEqual(ButtonRole.Secondary, RoleOf("BuildingPanel/ButtonRow/MoveButton"), "Move grey");
            Assert.AreEqual(ButtonRole.Danger, RoleOf("BuildingPanel/ButtonRow/DemolishButton"), "Demolish red");
            Assert.AreEqual(ButtonRole.Danger, RoleOf("BuildingPanel/ConfirmRow/ConfirmButton"), "the second Demolish red too");
            Assert.AreEqual(ButtonRole.Secondary, RoleOf("BuildingPanel/ConfirmRow/KeepButton"));
            Assert.AreEqual(ButtonRole.Close, RoleOf("BuildPanel/CloseButton"));

            var band = _safe.Find("BuildControls").GetComponent<Image>();
            Assert.IsNotNull(band, "a band behind the placing buttons");
            Assert.IsFalse(band.raycastTarget, "the band takes no taps, so the map under it still drags");
            Assert.AreEqual("Build", _preview.BuildButton.GetComponentInChildren<TMP_Text>(true).text, "no development label left");
        }

        [UnityTest]
        public IEnumerator BuildButtons_AreEasyToTouch()
        {
            _menu.Open();
            yield return null;
            foreach (BuildingCardView card in _menu.Cards)
            {
                Assert.GreaterOrEqual(((RectTransform)card.ChooseButton.transform).rect.height, 96f, "Place");
            }
            Assert.GreaterOrEqual(((RectTransform)_menu.CloseButton.transform).rect.height, 96f, "close");
            _menu.Cards[0].ChooseButton.onClick.Invoke();
            yield return null;
            foreach (Button b in new[] { _preview.RotateButton, _preview.CancelButton, _preview.BuildButton })
            {
                Assert.GreaterOrEqual(((RectTransform)b.transform).rect.height, 96f, b.name);
            }
        }

        [UnityTest]
        public IEnumerator StatusLine_IsGreenWhenItFits_RedWhenNot()
        {
            _menu.Open();
            yield return null;
            _menu.Cards[0].ChooseButton.onClick.Invoke();
            yield return null;
            Assert.IsTrue(_preview.IsActive);
            _preview.MoveCenterTo(new Vector3(-22f, 0f, -22f));
            _preview.RefreshCheck();
            yield return null;
            Assert.IsTrue(_preview.Preview.CanPlace, _preview.Preview.ToString());
            Assert.AreEqual(_theme.ColorOf(UiColorRole.Money), _preview.StatusText.color, "fits: the theme's green");

            Vector3 vault = GameObject.Find("GoldVault").transform.position;
            _preview.MoveCenterTo(new Vector3(vault.x, 0f, vault.z));
            _preview.RefreshCheck();
            yield return null;
            Assert.IsFalse(_preview.Preview.CanPlace);
            Assert.AreEqual(_theme.ColorOf(UiColorRole.Danger), _preview.StatusText.color, "blocked: the theme's red");
        }

        [UnityTest]
        public IEnumerator MenuAndPlacing_BringBackOnlyWhatTheyHid()
        {
            GameObject newGame = _safe.Find("DevNewGameButton").gameObject;
            GameObject grid = _safe.Find("DevGridButton").gameObject;
            bool newGameWasShown = newGame.activeSelf;
            _menu.Open();
            yield return null;
            Assert.IsFalse(newGame.activeSelf, "developer buttons hide under the build menu");
            _menu.Close();
            Assert.AreEqual(newGameWasShown, newGame.activeSelf, "back as it was");

            newGame.SetActive(false); // as in a release build
            grid.SetActive(false);
            _menu.Open();
            yield return null;
            _menu.Cards[0].ChooseButton.onClick.Invoke(); // the menu closes and placing starts
            yield return null;
            Assert.IsFalse(newGame.activeSelf);
            _preview.Cancel();
            yield return null;
            Assert.IsFalse(newGame.activeSelf, "a button that was off stays off");
            Assert.IsFalse(grid.activeSelf);
            Assert.IsTrue(_safe.Find("BuildButton").gameObject.activeSelf, "the menu buttons come back");
            newGame.SetActive(newGameWasShown);
            grid.SetActive(newGameWasShown);
        }

        [Test]
        public void Alert_IsDrawnUnderEveryWindow()
        {
            int alert = _safe.Find("AlertNotice").GetSiblingIndex();
            foreach (string name in new[] { "TopBar", "VeinPanel", "EquipmentPanel", "BuildingPanel", "GuardPostPanel", "HirePanel",
                         "CrewPanel", "ShopPanel", "BuildPanel", "StatsPanel", "RaidResultPanel" })
            {
                Assert.Less(alert, _safe.Find(name).GetSiblingIndex(), name + " is drawn over the alert");
            }
            var notice = Object.FindAnyObjectByType<AlertNotice>();
            notice.ShowOutOfFuel(GameId.None);
            Assert.AreEqual(alert, _safe.Find("AlertNotice").GetSiblingIndex(), "showing it does not lift it over the windows");
            notice.Hide();
        }
    }
}
