using System.Collections;
using System.Linq;
using GoldMineFrontier.Core;
using GoldMineFrontier.Economy;
using GoldMineFrontier.UI;
using GoldMineFrontier.Workers;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GoldMineFrontier.Tests.PlayMode
{
    /// <summary>
    /// STEP 058: the hiring screen in the real scene — "Hire" button at the bottom left, closed at start; the cards show the
    /// market's real candidates (name, initials, type, stat bars, mining efficiency, salary, strengths, hire cost); pressing hire
    /// hires once, empties that card in place and updates the worker count; buttons are greyed with the reason (not enough money,
    /// roster full); a new list replaces the cards; the close button closes; touches on the screen never reach the map.
    /// (채용 화면: 왼쪽 아래 Hire 버튼, 실제 후보 값 표시, 채용하면 그 카드만 빈칸, 돈 부족·인원 초과 버튼 회색, 새 목록 반영, 닫기)
    /// </summary>
    public class HirePanelTests
    {
        private HirePanel _hire;
        private WorkerSystem _workers;
        private Wallet _wallet;

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            yield return SceneManager.LoadSceneAsync("TestMine", LoadSceneMode.Single);
            yield return null;
            _hire = Object.FindAnyObjectByType<HirePanel>();
            Assert.IsNotNull(_hire, "hiring screen in the scene");
            _workers = WorkerSystem.Current;
            _wallet = EconomySystem.Current.Wallet;
            _workers.Roster.ResetToNewGame();
            _workers.Market.ResetToNewGame();
            _wallet.ResetToNewGame();
            _hire.Close();
        }

        [TearDown]
        public void TearDown()
        {
            if (_hire != null)
            {
                _hire.Close();
            }
            WorkerSystem.Current?.Roster.ResetToNewGame();
            WorkerSystem.Current?.Market.ResetToNewGame();
            EconomySystem.Current?.Wallet?.ResetToNewGame();
        }

        private static Rect ScreenRect(RectTransform rt)
        {
            var corners = new Vector3[4];
            rt.GetWorldCorners(corners); // overlay canvas: world = screen pixels
            return new Rect(corners[0].x, corners[0].y, corners[2].x - corners[0].x, corners[2].y - corners[0].y);
        }

        [UnityTest]
        public IEnumerator OpenButton_IsAtTheBottomLeft_AndThePanelStartsClosed()
        {
            yield return null;
            Assert.IsFalse(_hire.IsOpen, "closed at start");
            Rect button = ScreenRect((RectTransform)_hire.OpenButton.transform);
            Assert.Less(button.center.x, Screen.width * 0.25f, "left side");
            Assert.Less(button.center.y, Screen.height * 0.25f, "bottom");
            Assert.AreEqual("Hire", _hire.OpenButton.GetComponentInChildren<TMPro.TMP_Text>().text);
            float scale = _hire.OpenButton.GetComponentInParent<Canvas>().scaleFactor;
            Assert.GreaterOrEqual(button.height / scale, 96f, "big enough for a thumb (about 9 mm)");

            _hire.OpenButton.onClick.Invoke();
            yield return null;
            Assert.IsTrue(_hire.IsOpen);
            Assert.IsFalse(_hire.OpenButton.gameObject.activeSelf, "the Hire button hides while open so it never shows through");
            Assert.AreEqual(4, _hire.Cards.Count, "one card per market place");
            float y = _hire.Cards.Select(c => ScreenRect((RectTransform)c.transform).y).Distinct().Count();
            Assert.AreEqual(1, y, "the four cards are in one row");
            float cardScale = _hire.Cards[0].HireButton.GetComponentInParent<Canvas>().scaleFactor;
            Assert.GreaterOrEqual(ScreenRect((RectTransform)_hire.Cards[0].HireButton.transform).height / cardScale, 90f, "hire buttons are big");
            var filter = Object.FindAnyObjectByType<UiPointerFilter>();
            Assert.IsTrue(filter.IsOverUi(new Vector2(Screen.width * 0.5f, Screen.height * 0.4f)), "the open screen covers the map: touches never drag or select it");

            _hire.CloseButton.onClick.Invoke();
            Assert.IsFalse(_hire.IsOpen, "X closes");
            Assert.IsTrue(_hire.OpenButton.gameObject.activeSelf, "the Hire button comes back");
        }

        [Test]
        public void Cards_ShowTheRealCandidates()
        {
            _hire.Open();
            Assert.AreEqual("Workers 0 / 8", _hire.WorkerCountText.text);
            StringAssert.StartsWith("New list in ", _hire.NextListText.text);
            for (int i = 0; i < 4; i++)
            {
                WorkerCandidate c = _workers.Market.Candidates[i];
                CandidateCardView card = _hire.Cards[i];
                Assert.AreSame(c, card.Candidate);
                Assert.AreEqual(c.Name, card.NameText.text);
                Assert.AreEqual(HireFormat.Initials(c.Name), card.InitialsText.text);
                Assert.AreEqual(c.Type.DisplayName, card.TypeText.text);
                Assert.AreEqual(c.Stats.Strength.ToString(), card.StatValue(0).text);
                Assert.AreEqual(c.Stats.Endurance.ToString(), card.StatValue(1).text);
                Assert.AreEqual(c.Stats.Skill.ToString(), card.StatValue(2).text);
                Assert.AreEqual(c.Stats.Technique.ToString(), card.StatValue(3).text);
                Assert.AreEqual(c.Stats.Strength / 100f, card.StatFill(0).anchorMax.x, 0.0001f, "bar length = stat");
                Assert.AreEqual(HireFormat.MiningText(WorkerAbility.MiningEfficiency(_workers.Rules, c.Stats)), card.MiningText.text);
                Assert.AreEqual(HireFormat.SalaryText(c.DailySalary), card.SalaryText.text);
                Assert.AreEqual(c.Type.Summary, card.SummaryText.text);
                Assert.AreEqual("Hire " + Money.Format(c.HireCost), card.HireButtonText.text);
                Assert.IsTrue(card.HireButton.interactable);
                Assert.AreEqual(HireFormat.TypeColor(c.Type.DefinitionId), card.Portrait.color);
            }
        }

        [Test]
        public void PressingHire_HiresOnce_AndEmptiesThatCardInPlace()
        {
            _hire.Open();
            WorkerCandidate second = _workers.Market.Candidates[1];
            WorkerCandidate third = _workers.Market.Candidates[2];
            long before = _wallet.Balance;

            _hire.Cards[1].HireButton.onClick.Invoke();
            _hire.Cards[1].HireButton.onClick.Invoke(); // a fast second tap

            Assert.AreEqual(before - second.HireCost, _wallet.Balance, "paid once");
            Assert.AreEqual(1, _workers.Roster.Count);
            Assert.IsTrue(_hire.Cards[1].IsEmpty, "that place is empty until the next list");
            Assert.IsFalse(_hire.Cards[1].HireButton.interactable);
            Assert.AreSame(third, _hire.Cards[2].Candidate, "the other cards stay where they are");
            Assert.AreEqual("Workers 1 / 8", _hire.WorkerCountText.text);
            Assert.AreEqual("Hired " + second.Name + "!", _hire.MessageText.text);
        }

        [Test]
        public void NotEnoughMoney_GreysTheButton_WithTheCost()
        {
            _hire.Open();
            long keep = 50;
            Assert.AreEqual(MoneyResult.Success, EconomySystem.Current.TrySpend(_wallet.Balance - keep, "test.spend", out _));
            _hire.Refresh();
            foreach (CandidateCardView card in _hire.Cards)
            {
                Assert.AreEqual("Need " + Money.Format(card.Candidate.HireCost), card.HireButtonText.text);
                Assert.IsFalse(card.HireButton.interactable);
            }
            Assert.AreEqual(MoneyResult.Success, EconomySystem.Current.TryEarn(10000, "test.earn", out _));
            _hire.Refresh();
            Assert.IsTrue(_hire.Cards[0].HireButton.interactable, "money came back: the button works again");
        }

        [Test]
        public void FullRoster_GreysTheButtons()
        {
            for (int i = 0; i < 8; i++)
            {
                Assert.AreEqual(WorkerResult.Success, _workers.Roster.TryAddWorker(_workers.FindType("worker.rookie"), "Test Worker" + i,
                    new WorkerStats(30, 30, 10, 10), 70, out _));
            }
            _hire.Open();
            Assert.AreEqual("Workers 8 / 8", _hire.WorkerCountText.text);
            foreach (CandidateCardView card in _hire.Cards)
            {
                Assert.AreEqual("Roster full", card.HireButtonText.text);
                Assert.IsFalse(card.HireButton.interactable);
            }
        }

        [Test]
        public void NewList_ReplacesTheCards_WhileOpen()
        {
            _hire.Open();
            _hire.Cards[0].HireButton.onClick.Invoke();
            Assert.IsTrue(_hire.Cards[0].IsEmpty);
            GameBootstrap.Instance.Events.Publish(new GameDayStartedEvent(_workers.Market.NextRefreshDay, 0));
            _hire.Refresh();
            for (int i = 0; i < 4; i++)
            {
                Assert.AreSame(_workers.Market.Candidates[i], _hire.Cards[i].Candidate, "card " + i + " shows the new list");
            }
        }
    }
}
