using System.Collections;
using GoldMineFrontier.Combat;
using GoldMineFrontier.Core;
using GoldMineFrontier.Economy;
using GoldMineFrontier.Logistics;
using GoldMineFrontier.Processing;
using GoldMineFrontier.Raid;
using GoldMineFrontier.UI;
using GoldMineFrontier.Workers;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GoldMineFrontier.Tests.PlayMode
{
    /// <summary>
    /// STEP 123-B defence and facility windows in the real scene: the guard post, gold vault, crusher, gold plant and raid result
    /// windows wear the theme (yellow Hire / Sell / Upgrade / OK, red Fire, grey switches); the chosen guard order is yellow and the
    /// others grey; each guard row has a health bar in the right colour; with all four guards the guard window ends above the menu
    /// buttons and the crusher window with three requests stays on screen; buttons are easy to touch; the vault and crusher bars
    /// follow the stock with the 80 / 100% colours; the raid result colours its numbers.
    /// (방어·시설 화면: 테마·버튼 색, 선택한 명령 노란색, 체력 막대, 4명일 때 메뉴와 안 겹침, 터치 크기, 저장 막대, 습격 결과 색)
    /// </summary>
    public class FacilityUiSceneTests
    {
        private Transform _safe;
        private UiTheme _theme;
        private SelectionController _selection;

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            yield return SceneManager.LoadSceneAsync("TestMine", LoadSceneMode.Single);
            yield return null;
            ResetGame();
            _safe = Object.FindAnyObjectByType<HudController>().transform.Find("SafeArea");
            _theme = _safe.Find("GuardPostPanel").GetComponent<ThemedImage>().Theme;
            Assert.IsNotNull(_theme, "the guard post window uses the theme");
            _selection = Object.FindAnyObjectByType<SelectionController>();
            LogisticsSystem.Current.Requests.SetAutoEnabled(false);
        }

        [TearDown]
        public void TearDown()
        {
            GameTimeSystem.Current?.Resume();
            Object.FindAnyObjectByType<SelectionController>()?.SetSelection(null);
            RaidResultPanel result = Object.FindAnyObjectByType<RaidResultPanel>();
            if (result != null && result.IsOpen)
            {
                result.OkButton.onClick.Invoke();
            }
            LogisticsSystem.Current?.Requests?.SetAutoEnabled(true);
            ResetGame();
        }

        private static void ResetGame()
        {
            GuardSystem.Current?.ResetToNewGame();
            CombatSystem.Current?.ResetToNewGame();
            InventorySystem.Current?.Inventory?.ResetToNewGame();
            ProcessingSystem.Current?.Crusher?.ResetToNewGame();
            LogisticsSystem.Current?.Requests?.ResetToNewGame();
            EconomySystem.Current?.Wallet?.ResetToNewGame();
        }

        private static Inventory Stock => InventorySystem.Current.Inventory;

        private ButtonRole RoleOf(string path)
        {
            Transform t = _safe.Find(path);
            Assert.IsNotNull(t, path);
            var button = t.GetComponent<ThemedButton>();
            Assert.IsNotNull(button, path + " is themed");
            Assert.AreSame(_theme, button.Theme, path);
            return button.Role;
        }

        private static Rect ScreenRect(RectTransform rt)
        {
            var c = new Vector3[4];
            rt.GetWorldCorners(c);
            return Rect.MinMaxRect(c[0].x, c[0].y, c[2].x, c[2].y);
        }

        private GuardPostPanel OpenGuardPost()
        {
            var window = Object.FindAnyObjectByType<GuardPostPanel>();
            _selection.SetSelection(window.Post);
            window.Refresh();
            Assert.IsTrue(window.IsOpen);
            return window;
        }

        [Test]
        public void FacilityWindows_WearTheTheme()
        {
            foreach (string name in new[] { "GuardPostPanel", "GoldVaultPanel", "CrusherPanel", "GoldPlantPanel", "RaidResultPanel" })
            {
                Assert.AreSame(_theme, _safe.Find(name).GetComponent<ThemedImage>().Theme, name);
            }
            Assert.AreEqual(ButtonRole.Primary, RoleOf("GuardPostPanel/HireRow/HireButton"), "Hire yellow");
            Assert.AreEqual(ButtonRole.Danger, RoleOf("GuardPostPanel/ConfirmRow/ConfirmButton"), "the second Fire red");
            Assert.AreEqual(ButtonRole.Secondary, RoleOf("GuardPostPanel/ConfirmRow/KeepButton"));
            Assert.AreEqual(ButtonRole.Primary, RoleOf("GoldVaultPanel/SellRow/SellSomeButton"));
            Assert.AreEqual(ButtonRole.Primary, RoleOf("GoldVaultPanel/SellRow/SellAllButton"));
            Assert.AreEqual(ButtonRole.Primary, RoleOf("GoldVaultPanel/RepairRow/RepairButton"));
            Assert.AreEqual(ButtonRole.Primary, RoleOf("GoldVaultPanel/UpgradeRow/UpgradeButton"));
            Assert.AreEqual(ButtonRole.Secondary, RoleOf("CrusherPanel/CrusherRow/CrusherButton"), "on / off switch grey");
            Assert.AreEqual(ButtonRole.Secondary, RoleOf("CrusherPanel/AutoRow/AutoButton"));
            Assert.AreEqual(ButtonRole.Primary, RoleOf("CrusherPanel/UpgradeRow/UpgradeButton"));
            Assert.AreEqual(ButtonRole.Secondary, RoleOf("GoldPlantPanel/SwitchRow/SwitchButton"));
            Assert.AreEqual(ButtonRole.Primary, RoleOf("GoldPlantPanel/UpgradeRow/UpgradeButton"));
            Assert.AreEqual(ButtonRole.Primary, RoleOf("RaidResultPanel/OkRow/OkButton"), "OK yellow");
        }

        [UnityTest]
        public IEnumerator GuardOrders_TheChosenOneIsYellow_TheOthersGrey()
        {
            Assert.AreEqual(GuardResult.Success, GuardSystem.Current.Hiring.TryHire(out GuardRecord _));
            yield return null;
            GuardPostPanel window = OpenGuardPost();
            yield return null;
            Assert.AreEqual(ButtonRole.Primary, window.CommandButtons[(int)GuardCommandKind.Auto].GetComponent<ThemedButton>().Role,
                "Auto is the standing order");
            Assert.IsTrue(window.OnCommandClicked(GuardCommandKind.Retreat));
            yield return null;
            for (int i = 0; i < window.CommandButtons.Length; i++)
            {
                Assert.AreEqual(i == (int)GuardCommandKind.Retreat ? ButtonRole.Primary : ButtonRole.Secondary,
                    window.CommandButtons[i].GetComponent<ThemedButton>().Role, ((GuardCommandKind)i).ToString());
            }
        }

        [UnityTest]
        public IEnumerator FourGuards_FitAboveTheMenu_WithHealthBars_AndBigFireButtons()
        {
            for (int i = 0; i < GuardSystem.Current.Rules.MaxGuards; i++)
            {
                Assert.AreEqual(GuardResult.Success, GuardSystem.Current.Hiring.TryHire(out GuardRecord _));
            }
            yield return null;
            GuardPostPanel window = OpenGuardPost();
            yield return null;
            Canvas.ForceUpdateCanvases();
            Rect panel = ScreenRect((RectTransform)_safe.Find("GuardPostPanel"));
            Rect menu = ScreenRect((RectTransform)_safe.Find("HireButton"));
            Assert.Greater(panel.yMin, menu.yMax, "the window ends above the menu buttons");

            GuardRecord hurt = GuardSystem.Current.Hiring.Guards[0];
            Assert.IsTrue(CombatSystem.Current.Roster.TryGet(hurt.Id, out CombatUnit unit));
            unit.SetHealth(unit.MaxHealth / 4);
            yield return null;
            for (int i = 0; i < GuardSystem.Current.Rules.MaxGuards; i++)
            {
                GuardRowView row = window.Rows[i];
                Assert.IsTrue(row.gameObject.activeInHierarchy, "row " + i);
                Assert.IsNotNull(row.HealthBar, "row " + i + " has a health bar");
                Assert.AreEqual(ButtonRole.Danger, row.FireButton.GetComponent<ThemedButton>().Role, "Fire red");
                var fire = (RectTransform)row.FireButton.transform;
                Assert.GreaterOrEqual(fire.rect.height, 64f, "Fire tall enough");
                Assert.GreaterOrEqual(fire.rect.width, 110f, "Fire wide enough");
            }
            Assert.AreEqual(0.25f, window.Rows[0].HealthBar.Fraction, 0.01f);
            Assert.AreEqual(UiColorRole.Danger, window.Rows[0].HealthBar.FillColor, "a quarter left: red");
            Assert.AreEqual(1f, window.Rows[1].HealthBar.Fraction, 1e-4f);
            Assert.AreEqual(UiColorRole.Money, window.Rows[1].HealthBar.FillColor, "full health: green");
        }

        [UnityTest]
        public IEnumerator VaultBar_FollowsTheGold_YellowFrom80_RedWhenFull()
        {
            var window = Object.FindAnyObjectByType<GoldVaultPanel>();
            _selection.SetSelection(window.Vault);
            yield return null;
            Assert.IsTrue(window.IsOpen);
            GameId vault = InventorySystem.Current.FindStorageFor(ResourceType.Gold);
            long capacity = Stock.GetCapacity(vault, ResourceType.Gold);
            Assert.AreEqual(InventoryResult.Success,
                Stock.TryAdd(InventorySystem.Current.NewTransactionId(), vault, ResourceType.Gold, capacity / 2, "test gold"));
            yield return null;
            Assert.AreEqual(0.5f, window.Bar.Fraction, 0.01f);
            Assert.AreEqual(UiColorRole.Money, window.Bar.FillColor, "half: green");
            Assert.AreEqual(InventoryResult.Success, Stock.TryAdd(InventorySystem.Current.NewTransactionId(), vault,
                ResourceType.Gold, capacity * 85 / 100 - capacity / 2, "test gold"));
            yield return null;
            Assert.AreEqual(UiColorRole.Gold, window.Bar.FillColor, "85%: yellow");
            Assert.AreEqual(InventoryResult.Success, Stock.TryAdd(InventorySystem.Current.NewTransactionId(), vault,
                ResourceType.Gold, capacity - Stock.GetAmount(vault, ResourceType.Gold), "test gold"));
            yield return null;
            Assert.AreEqual(1f, window.Bar.Fraction, 1e-4f);
            Assert.AreEqual(UiColorRole.Danger, window.Bar.FillColor, "full: red");
        }

        [UnityTest]
        public IEnumerator Crusher_BarsFollowTheHopper_ButtonsAreBig_ThreeRequestsStayOnScreen()
        {
            var window = Object.FindAnyObjectByType<CrusherPanel>();
            _selection.SetSelection(window.Crusher);
            yield return null;
            Assert.IsTrue(window.IsOpen);
            Assert.IsNotNull(window.HopperBar, "hopper bar");
            Assert.IsNotNull(window.OutputBar, "output bar");
            GameId crusher = ProcessingSystem.Current.CrusherStorageId();
            long capacity = Stock.GetCapacity(crusher, ResourceType.RawOre);
            Assert.IsTrue(OreBatch.TryCreate(new GameId(EntityKind.OreBatch, 900_001), capacity * 9 / 10, 0, GameId.None, out OreBatch batch));
            Assert.AreEqual(InventoryResult.Success, Stock.TryAddOre(InventorySystem.Current.NewTransactionId(), crusher,
                ResourceType.RawOre, batch, "test ore"));
            GameTimeSystem.Current.Pause(); // the crusher is off, but keep the hopper still while we look
            yield return null;
            Assert.AreEqual(0.9f, window.HopperBar.Fraction, 0.01f);
            Assert.AreEqual(UiColorRole.Gold, window.HopperBar.FillColor, "90%: yellow");
            Assert.AreEqual(0f, window.OutputBar.Fraction, 1e-4f);

            Assert.GreaterOrEqual(((RectTransform)window.CrusherButton.transform).rect.height, 96f, "on / off big");
            Assert.GreaterOrEqual(((RectTransform)window.AutoButton.transform).rect.height, 96f, "auto big");
            for (int i = 0; i < 3; i++)
            {
                window.RequestRow(i).SetActive(true); // as with three requests waiting
            }
            for (int i = 0; i < 3; i++)
            {
                UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)window.RequestRow(i).transform);
            }
            UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)_safe.Find("CrusherPanel"));
            for (int i = 0; i < 3; i++)
            {
                var priority = (RectTransform)window.PriorityButton(i).transform;
                var cancel = (RectTransform)window.CancelButton(i).transform;
                Assert.GreaterOrEqual(priority.rect.width, 140f, "priority wide enough");
                Assert.GreaterOrEqual(cancel.rect.width, 140f, "cancel wide enough");
                Assert.GreaterOrEqual(priority.rect.height, 64f, "priority tall enough");
                Assert.AreEqual(ButtonRole.Secondary, window.CancelButton(i).GetComponent<ThemedButton>().Role);
            }
            Rect panel = ScreenRect((RectTransform)_safe.Find("CrusherPanel"));
            Assert.GreaterOrEqual(panel.yMin, 0f, "the whole window stays on screen");
        }

        [Test]
        public void RaidResult_ColoursItsNumbers()
        {
            var result = Object.FindAnyObjectByType<RaidResultPanel>(FindObjectsInactive.Include);
            result.Show(new RaidSummary(3, RaidSide.West, 3, 2, 1, 100_000, 50_000, 50_000));
            Assert.IsTrue(result.IsOpen);
            string good = "#" + ColorUtility.ToHtmlStringRGB(_theme.ColorOf(UiColorRole.Money));
            string bad = "#" + ColorUtility.ToHtmlStringRGB(_theme.ColorOf(UiColorRole.Danger));
            StringAssert.Contains("<color=" + good + ">2 caught</color>", result.BodyText.text, "caught in the theme's green");
            StringAssert.Contains("<color=" + bad + ">1 got away</color>", result.BodyText.text, "got away in the theme's red");
        }
    }
}
