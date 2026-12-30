using System.Collections;
using System.Linq;
using GoldMineFrontier.Core;
using GoldMineFrontier.Data;
using GoldMineFrontier.Economy;
using GoldMineFrontier.Mining;
using GoldMineFrontier.UI;
using GoldMineFrontier.Workers;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace GoldMineFrontier.Tests.PlayMode
{
    /// <summary>
    /// STEP 122-A worker windows in the real scene: the hiring, crew and picker windows wear the theme; every crew line has four
    /// stat bars and a fatigue bar in the rule colour; the sort buttons order the list (tap again for the hiring order) and are easy
    /// to touch; the details show the experience and fatigue bars and a red Fire button whose confirm window still fires only on
    /// its own Fire; the picker shows value and fatigue bars; developer buttons hidden by a window come back only if they were shown.
    /// (광부 화면: 테마, 목록 막대, 정렬 버튼, 상세 막대·빨간 해고, 광부 선택 창 막대, 개발용 버튼 복원)
    /// </summary>
    public class WorkerUiSceneTests
    {
        private CrewPanel _crew;
        private HirePanel _hire;
        private MinerPickerPanel _picker;
        private WorkerSystem _workers;
        private Transform _safe;
        private UiTheme _theme;

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            yield return SceneManager.LoadSceneAsync("TestMine", LoadSceneMode.Single);
            yield return null;
            _crew = Object.FindAnyObjectByType<CrewPanel>();
            _hire = Object.FindAnyObjectByType<HirePanel>();
            _picker = Object.FindAnyObjectByType<MinerPickerPanel>(FindObjectsInactive.Include);
            Assert.IsNotNull(_crew);
            Assert.IsNotNull(_hire);
            Assert.IsNotNull(_picker);
            _workers = WorkerSystem.Current;
            _workers.Roster.ResetToNewGame();
            _workers.Market.ResetToNewGame();
            EconomySystem.Current.Wallet.ResetToNewGame();
            _safe = Object.FindAnyObjectByType<HudController>().transform.Find("SafeArea");
            _theme = _safe.Find("CrewPanel").GetComponent<ThemedImage>().Theme;
            Assert.IsNotNull(_theme, "the crew window uses the theme");
        }

        [TearDown]
        public void TearDown()
        {
            _crew?.Close();
            _hire?.Close();
            _picker?.Close();
            WorkerSystem.Current?.Roster.ResetToNewGame();
            WorkerSystem.Current?.Market.ResetToNewGame();
            EconomySystem.Current?.Wallet?.ResetToNewGame();
        }

        private GameId Add(string name, WorkerStats stats, long salary, int fatigue)
        {
            WorkerTypeDefinition type = _workers.WorkerTypes[0];
            Assert.AreEqual(WorkerResult.Success, _workers.Roster.TryAddWorker(type, name, stats, salary, out GameId id));
            Assert.AreEqual(WorkerResult.Success, _workers.Roster.TryChangeFatigue(id, fatigue));
            return id;
        }

        private static float Height(Component c)
        {
            return ((RectTransform)c.transform).rect.height;
        }

        [Test]
        public void Windows_WearTheTheme()
        {
            foreach (string name in new[] { "HirePanel", "CrewPanel", "MinerPicker" })
            {
                Transform window = _safe.Find(name);
                Assert.AreEqual(UiColorRole.Panel, window.GetComponent<ThemedImage>().ColorRole, name);
                Assert.IsNotNull(window.Find(UiThemeLine), name + " accent line");
                Assert.AreEqual(TextRole.Title, window.Find("TitleText").GetComponent<ThemedText>().Role, name);
                var close = window.Find("CloseButton").GetComponent<ThemedButton>();
                Assert.AreEqual(ButtonRole.Close, close.Role, name);
                Assert.GreaterOrEqual(Height(close), _theme.MinTouchSize, name + " close is easy to touch");
            }
            foreach (CandidateCardView card in _hire.Cards)
            {
                Assert.AreEqual(ButtonRole.Primary, card.HireButton.GetComponent<ThemedButton>().Role, "Hire is the yellow main button");
            }
            Assert.AreEqual(ButtonRole.Danger, _crew.Detail.FireButton.GetComponent<ThemedButton>().Role, "Fire is red");
            Assert.AreEqual(ButtonRole.Danger, _crew.ConfirmYes.GetComponent<ThemedButton>().Role);
            Assert.AreEqual(ButtonRole.Secondary, _crew.ConfirmNo.GetComponent<ThemedButton>().Role);
        }

        private const string UiThemeLine = "ThemeAccentLine";

        [UnityTest]
        public IEnumerator CrewLines_ShowStatBars_AndFatigueInItsColour()
        {
            GameId fresh = Add("Ann Able", new WorkerStats(62, 40, 30, 20), 80, 20);
            GameId slow = Add("Ben Best", new WorkerStats(90, 80, 70, 20), 120, 55);
            GameId tired = Add("Cal Cool", new WorkerStats(30, 30, 30, 30), 100, 85);
            _crew.Open();
            yield return null;

            CrewRowView first = _crew.Rows[0];
            Assert.AreEqual(fresh, first.WorkerId);
            for (int i = 0; i < 4; i++)
            {
                Assert.IsNotNull(first.StatBar(i), "stat bar " + i);
            }
            Assert.AreEqual(0.62f, first.StatBar(0).Fraction, 1e-4f);
            Assert.AreEqual("STR 62", first.StatBar(0).Text.text);
            Assert.AreEqual(UiColorRole.Money, first.FatigueBar.FillColor, "20%: green");
            StringAssert.StartsWith("Fatigue ", first.FatigueBar.Text.text); // the game clock runs: the number may move a little
            Assert.AreEqual(UiColorRole.Gold, _crew.Rows[1].FatigueBar.FillColor, "55%: yellow (slower)");
            Assert.AreEqual(UiColorRole.Danger, _crew.Rows[2].FatigueBar.FillColor, "85%: red (rests)");
            Assert.AreEqual(_theme.ColorOf(UiColorRole.Danger), _crew.Rows[2].FatigueBar.Fill.GetComponent<Image>().color);
            Assert.GreaterOrEqual(Height(first), _theme.MinTouchSize, "a line is easy to touch");

            Assert.AreEqual(WorkerResult.Success, _workers.Roster.TryChangeFatigue(fresh, 40));
            yield return null;
            Assert.AreEqual(UiColorRole.Gold, first.FatigueBar.FillColor, "the bar follows the fatigue while open");
            Assert.AreEqual(slow, _crew.Rows[1].WorkerId);
            Assert.AreEqual(tired, _crew.Rows[2].WorkerId);
        }

        [UnityTest]
        public IEnumerator SortButtons_OrderTheList_AndTappingAgainGoesBack()
        {
            GameId a = Add("Ann Able", new WorkerStats(30, 30, 30, 30), 80, 10);
            GameId b = Add("Ben Best", new WorkerStats(90, 80, 70, 20), 120, 60);
            GameId c = Add("Cal Cool", new WorkerStats(20, 20, 20, 20), 150, 85);
            _crew.Open();
            yield return null;
            foreach (Button button in new[] { _crew.SortMiningButton, _crew.SortWageButton, _crew.SortFatigueButton })
            {
                Assert.IsNotNull(button);
                Assert.GreaterOrEqual(Height(button), _theme.MinTouchSize, button.name + " is easy to touch");
                Assert.AreEqual(ButtonRole.Secondary, button.GetComponent<ThemedButton>().Role, "nothing chosen at the start");
            }
            CollectionAssert.AreEqual(new[] { a, b, c }, _crew.ShownOrder, "hiring order at the start");

            _crew.SortMiningButton.onClick.Invoke();
            yield return null;
            Assert.AreEqual(CrewSortKey.Mining, _crew.Sort);
            CollectionAssert.AreEqual(new[] { b, a, c }, _crew.ShownOrder);
            Assert.AreEqual(b, _crew.Rows[0].WorkerId, "the lines follow");
            Assert.AreEqual(ButtonRole.Primary, _crew.SortMiningButton.GetComponent<ThemedButton>().Role, "the chosen sort is yellow");

            _crew.SortWageButton.onClick.Invoke();
            yield return null;
            CollectionAssert.AreEqual(new[] { c, b, a }, _crew.ShownOrder);
            Assert.AreEqual(ButtonRole.Secondary, _crew.SortMiningButton.GetComponent<ThemedButton>().Role);

            _crew.SortFatigueButton.onClick.Invoke();
            yield return null;
            CollectionAssert.AreEqual(new[] { c, b, a }, _crew.ShownOrder);

            _crew.SortFatigueButton.onClick.Invoke();
            yield return null;
            Assert.AreEqual(CrewSortKey.Hired, _crew.Sort, "tapping the chosen sort again goes back");
            CollectionAssert.AreEqual(new[] { a, b, c }, _crew.ShownOrder);
            CollectionAssert.AreEqual(new[] { a, b, c }, _workers.Roster.WorkerIds, "the roster itself never changes");
        }

        [UnityTest]
        public IEnumerator Sorted_TheOrderStaysWhileOpen_AndFiringKeepsTheSelectionInPlace()
        {
            GameId a = Add("Ann Able", new WorkerStats(30, 30, 30, 30), 80, 10);
            GameId b = Add("Ben Best", new WorkerStats(90, 80, 70, 20), 120, 60);
            GameId c = Add("Cal Cool", new WorkerStats(20, 20, 20, 20), 150, 85);
            _crew.Open();
            _crew.SetSort(CrewSortKey.Fatigue);
            yield return null;
            CollectionAssert.AreEqual(new[] { c, b, a }, _crew.ShownOrder);
            Assert.AreEqual(WorkerResult.Success, _workers.Roster.TryChangeFatigue(a, 80));
            yield return null;
            CollectionAssert.AreEqual(new[] { c, b, a }, _crew.ShownOrder, "lines do not jump while the window is open");

            _crew.Select(b);
            _crew.Detail.FireButton.onClick.Invoke();
            Assert.IsTrue(_crew.IsConfirmOpen, "Fire only asks");
            Assert.IsTrue(_workers.Roster.Contains(b));
            _crew.ConfirmYes.onClick.Invoke();
            yield return null;
            Assert.IsFalse(_workers.Roster.Contains(b), "the confirm window's Fire fires");
            Assert.AreEqual(2, _crew.ShownOrder.Count);
            Assert.AreEqual(a, _crew.SelectedWorker, "the next line down is selected, even though the list was sorted again");
            CollectionAssert.AreEqual(new[] { a, c }, _crew.ShownOrder, "the crew changed: sorted again by fatigue (A is now about 90%)");
        }

        [UnityTest]
        public IEnumerator Details_ShowExperienceAndFatigueBars()
        {
            GameId a = Add("Ann Able", new WorkerStats(30, 30, 30, 30), 80, 85);
            Assert.AreEqual(WorkerResult.Success, _workers.Roster.TryAddExperience(a, 1_250));
            _crew.Open();
            _crew.Select(a);
            yield return null;
            WorkerDetailView detail = _crew.Detail;
            Assert.IsNotNull(detail.ExperienceBar);
            Assert.IsNotNull(detail.FatigueBar);
            int perPoint = _workers.Growth.Rules.ExperiencePerSkillPoint;
            Assert.AreEqual((1_250 % perPoint) / (float)perPoint, detail.ExperienceBar.Fraction, 1e-4f);
            StringAssert.StartsWith("XP 1,250 · ", detail.ExperienceText.text);
            StringAssert.EndsWith(" to +1 SKL", detail.ExperienceText.text);
            Assert.AreEqual(UiColorRole.Danger, detail.FatigueBar.FillColor);
            Assert.AreEqual(0.85f, detail.FatigueBar.Fraction, 0.03f);
        }

        [UnityTest]
        public IEnumerator Picker_ShowsValueAndFatigueBars()
        {
            GameId a = Add("Ann Able", new WorkerStats(60, 60, 60, 60), 80, 55);
            GameId vein = MiningSystem.Current.Veins.VeinIds[0];
            _picker.Open(vein);
            yield return null;
            MinerPickRowView row = _picker.GetComponentsInChildren<MinerPickRowView>(true).First(r => r.WorkerId == a);
            int mining = WorkerAbility.MiningEfficiency(_workers.Rules, new WorkerStats(60, 60, 60, 60));
            Assert.AreEqual(mining / (float)_workers.Rules.HighestPermille, row.ValueBar.Fraction, 1e-4f);
            Assert.AreEqual(UiColorRole.Gold, row.FatigueBar.FillColor, "55%: yellow");
            StringAssert.StartsWith("Fatigue 5", row.FatigueBar.Text.text);
        }

        [UnityTest]
        public IEnumerator HiddenButtons_ComeBackOnlyIfTheyWereShown()
        {
            GameObject grid = _safe.Find("DevGridButton").gameObject;
            GameObject shop = _safe.Find("ShopButton").gameObject;
            bool gridWasShown = grid.activeSelf;
            Assert.IsTrue(shop.activeSelf);
            _crew.Open();
            yield return null;
            Assert.IsFalse(grid.activeSelf, "developer buttons hide under the open window");
            Assert.IsFalse(shop.activeSelf);
            _crew.Close();
            Assert.AreEqual(gridWasShown, grid.activeSelf, "back as it was");
            Assert.IsTrue(shop.activeSelf);

            grid.SetActive(false); // as in a release build
            _hire.Open();
            yield return null;
            _hire.Close();
            Assert.IsFalse(grid.activeSelf, "a button that was off stays off");
            Assert.IsTrue(shop.activeSelf);
            grid.SetActive(gridWasShown);
        }
    }
}
