using System.Collections;
using System.Linq;
using GoldMineFrontier.Core;
using GoldMineFrontier.Economy;
using GoldMineFrontier.Mining;
using GoldMineFrontier.UI;
using GoldMineFrontier.Workers;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GoldMineFrontier.Tests.PlayMode
{
    /// <summary>
    /// STEP 059: the crew screen in the real scene — "Crew" button right of "Hire", closed at start; the list shows every hired
    /// worker; tapping a line shows its details (stats, mining, salary, XP, fatigue, job); Fire opens the confirm window, Cancel
    /// keeps the worker, the window's Fire dismisses once (free, released from its vein); the next worker is selected; both
    /// bottom-left buttons hide while either screen is open.
    /// (광부 목록 화면: Crew 버튼, 목록·상세, Fire → 확인 창 → 해고 한 번(무료, 광맥 해제), 다음 광부 선택, 버튼 숨김)
    /// </summary>
    public class CrewPanelTests
    {
        private CrewPanel _crew;
        private HirePanel _hire;
        private WorkerSystem _workers;
        private Wallet _wallet;

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            yield return SceneManager.LoadSceneAsync("TestMine", LoadSceneMode.Single);
            yield return null;
            _crew = Object.FindAnyObjectByType<CrewPanel>();
            _hire = Object.FindAnyObjectByType<HirePanel>();
            Assert.IsNotNull(_crew, "crew screen in the scene");
            _workers = WorkerSystem.Current;
            _wallet = EconomySystem.Current.Wallet;
            ResetGame();
            _crew.Close();
            _hire.Close();
        }

        [TearDown]
        public void TearDown()
        {
            if (_crew != null)
            {
                _crew.Close();
            }
            ResetGame();
        }

        private static void ResetGame()
        {
            MiningSystem.Current?.Veins.ResetToNewGame();
            WorkerSystem.Current?.Roster.ResetToNewGame();
            WorkerSystem.Current?.Market.ResetToNewGame();
            WorkerSystem.Current?.Payroll.ResetToNewGame();
            EconomySystem.Current?.Wallet?.ResetToNewGame();
        }

        private GameId HireOne()
        {
            Assert.AreEqual(HireResult.Success, _workers.Hiring.TryHire(_workers.Market.Candidates[0].Id, out GameId worker));
            return worker;
        }

        private static Rect ScreenRect(RectTransform rt)
        {
            var corners = new Vector3[4];
            rt.GetWorldCorners(corners);
            return new Rect(corners[0].x, corners[0].y, corners[2].x - corners[0].x, corners[2].y - corners[0].y);
        }

        [UnityTest]
        public IEnumerator CrewButton_IsRightOfHire_AndBothHideWhileAScreenIsOpen()
        {
            yield return null;
            Assert.IsFalse(_crew.IsOpen, "closed at start");
            Assert.IsFalse(_crew.IsConfirmOpen);
            Rect crew = ScreenRect((RectTransform)_crew.OpenButton.transform);
            Rect hire = ScreenRect((RectTransform)_hire.OpenButton.transform);
            Assert.Greater(crew.xMin, hire.xMax, "right of the Hire button, not overlapping");
            Assert.AreEqual(hire.center.y, crew.center.y, 1f, "same row");
            Assert.AreEqual("Crew", _crew.OpenButton.GetComponentInChildren<TMPro.TMP_Text>().text);
            float scale = _crew.OpenButton.GetComponentInParent<Canvas>().scaleFactor;
            Assert.GreaterOrEqual(crew.height / scale, 96f, "big enough for a thumb");

            _crew.OpenButton.onClick.Invoke();
            yield return null;
            Assert.IsTrue(_crew.IsOpen);
            Assert.IsFalse(_crew.OpenButton.gameObject.activeSelf, "Crew hides while open");
            Assert.IsFalse(_hire.OpenButton.gameObject.activeSelf, "Hire hides too, nothing shows through");
            var filter = Object.FindAnyObjectByType<UiPointerFilter>();
            Assert.IsTrue(filter.IsOverUi(new Vector2(Screen.width * 0.5f, Screen.height * 0.4f)), "the screen covers the map");
            _crew.CloseButton.onClick.Invoke();
            Assert.IsFalse(_crew.IsOpen);
            Assert.IsTrue(_crew.OpenButton.gameObject.activeSelf && _hire.OpenButton.gameObject.activeSelf, "both come back");

            _hire.OpenButton.onClick.Invoke();
            Assert.IsFalse(_crew.OpenButton.gameObject.activeSelf, "the hiring screen hides Crew too");
            _hire.CloseButton.onClick.Invoke();
            Assert.IsTrue(_crew.OpenButton.gameObject.activeSelf);
        }

        [Test]
        public void NoWorkers_ShowsTheEmptyHint()
        {
            _crew.Open();
            Assert.IsTrue(_crew.EmptyList.activeSelf);
            Assert.IsTrue(_crew.Rows.All(r => !r.gameObject.activeSelf));
            Assert.IsTrue(_crew.Detail.IsEmpty);
            Assert.IsFalse(_crew.Detail.FireButton.interactable);
            Assert.AreEqual("Workers 0 / 8", _crew.WorkerCountText.text);
            Assert.AreEqual("Payroll $0 / day", _crew.PayrollText.text);
        }

        [Test]
        public void List_ShowsEveryWorker_AndALineShowsItsDetails()
        {
            GameId a = HireOne();
            GameId b = HireOne();
            GameId c = HireOne();
            GameId vein = MiningSystem.Current.Veins.VeinIds[0];
            Assert.AreEqual(VeinResult.Success, MiningSystem.Current.Veins.TryAddWorker(vein, b));
            _crew.Open();

            Assert.IsFalse(_crew.EmptyList.activeSelf);
            Assert.AreEqual(3, _crew.Rows.Count(r => r.gameObject.activeSelf));
            Assert.AreEqual(a, _crew.SelectedWorker, "the first worker is selected");
            Assert.IsTrue(_crew.Rows[0].IsSelected);
            Assert.AreEqual("Workers 3 / 8", _crew.WorkerCountText.text);
            Assert.AreEqual(CrewFormat.PayrollText(_workers.Roster.TotalDailySalary), _crew.PayrollText.text);
            float y0 = ScreenRect((RectTransform)_crew.Rows[0].transform).y;
            Assert.AreEqual(y0, ScreenRect((RectTransform)_crew.Rows[1].transform).y, 1f, "two columns");
            Assert.Less(ScreenRect((RectTransform)_crew.Rows[1].transform).xMax, ScreenRect((RectTransform)_crew.Detail.transform).xMin, "the list never runs into the details");
            Assert.Greater(ScreenRect((RectTransform)_crew.Rows[0].transform).height / _crew.Rows[0].GetComponentInParent<Canvas>().scaleFactor, 96f, "lines are big enough to tap");

            _workers.Roster.TryGet(b, out WorkerState worker);
            Assert.AreEqual(worker.Name, _crew.Rows[1].NameText.text);
            Assert.AreEqual(worker.Type.DisplayName, _crew.Rows[1].TypeText.text);
            int mining = WorkerAbility.MiningEfficiency(_workers.Rules, worker.Stats);
            Assert.AreEqual(HireFormat.MiningText(mining), _crew.Rows[1].MiningText.text);
            Assert.AreEqual(HireFormat.TypeColor(worker.DefinitionId), _crew.Rows[1].Portrait.color);

            _crew.Rows[1].Button.onClick.Invoke();
            WorkerDetailView d = _crew.Detail;
            Assert.AreEqual(b, _crew.SelectedWorker);
            Assert.IsTrue(_crew.Rows[1].IsSelected && !_crew.Rows[0].IsSelected, "only the tapped line is highlighted");
            Assert.AreEqual(worker.Name, d.NameText.text);
            Assert.AreEqual(worker.Stats.Strength.ToString(), d.StatValue(0).text);
            Assert.AreEqual(worker.Stats.Technique.ToString(), d.StatValue(3).text);
            Assert.AreEqual(worker.Stats.Endurance / 100f, d.StatFill(1).anchorMax.x, 0.001f);
            Assert.AreEqual(HireFormat.MiningText(mining), d.MiningText.text);
            Assert.AreEqual(HireFormat.SalaryText(worker.DailySalary), d.SalaryText.text);
            StringAssert.StartsWith("XP 0 · ", d.ExperienceText.text, "STEP 122: XP and the way to the next skill point");
            Assert.AreEqual("Fatigue 0%", d.FatigueText.text);
            Assert.AreEqual("Mined 0.00 t", d.MinedText.text, "STEP 067: personal record");
            MiningSystem.Current.Veins.TryGet(vein, out OreVeinState veinState);
            Assert.AreEqual("Job: Mining " + veinState.DisplayName, d.JobText.text);
            Assert.IsTrue(d.FireButton.interactable);

            _workers.Roster.TryChangeFatigue(b, 35);
            _workers.Roster.TryAddExperience(b, 1250);
            _workers.Roster.TryAddMined(b, 12_345);
            _crew.Refresh();
            Assert.AreEqual("Fatigue 35%", d.FatigueText.text, "details follow the worker while open");
            StringAssert.StartsWith("XP 1,250 · ", d.ExperienceText.text);
            Assert.AreEqual("Mined 12.34 t", d.MinedText.text, "shown rounded down");
            RectTransform minedBox = (RectTransform)d.MinedText.transform;
            RectTransform fireBox = (RectTransform)d.FireButton.transform;
            Assert.IsFalse(WorldRect(minedBox).Overlaps(WorldRect(fireBox)), "the mined line stays clear of the Fire button");
            _crew.Rows[2].Button.onClick.Invoke();
            Assert.AreEqual(c, _crew.SelectedWorker);
            Assert.AreEqual("Job: None", d.JobText.text);
        }

        [Test]
        public void Status_ShowsWhatEachMinerIsDoing_AndFollowsChanges()
        {
            GameId a = HireOne();
            GameId b = HireOne();
            _crew.Open();
            _crew.Select(b);
            _crew.Refresh();
            WorkerDetailView d = _crew.Detail;
            Assert.AreEqual("Idle", _crew.Rows[0].ActivityText.text, "developer decision: status on the Crew screen");
            Assert.AreEqual("Idle", _crew.Rows[1].ActivityText.text);
            Assert.AreEqual("Status: Idle", d.StatusText.text);

            MinerActivities activities = _workers.Activities;
            Assert.AreEqual(MinerActivityResult.Success, activities.TryChange(b, MinerActivity.Moving));
            Assert.AreEqual(MinerActivityResult.Success, activities.TryChange(b, MinerActivity.Mining));
            _crew.Refresh();
            Assert.AreEqual("Idle", _crew.Rows[0].ActivityText.text);
            Assert.AreEqual("Mining", _crew.Rows[1].ActivityText.text, "follows the change while open");
            Assert.AreEqual(CrewFormat.ActivityColor(MinerActivity.Mining), _crew.Rows[1].ActivityText.color);
            Assert.AreEqual("Status: Mining", d.StatusText.text);
            Assert.AreEqual(CrewFormat.ActivityColor(MinerActivity.Mining), d.StatusText.color);

            Assert.IsTrue(activities.Stop(b));
            _crew.Refresh();
            Assert.AreEqual("Idle", _crew.Rows[1].ActivityText.text);
            Assert.AreEqual("Status: Idle", d.StatusText.text);

            // The status and name never overlap in a line, and status and job share the details line side by side.
            Rect name = ScreenRect(_crew.Rows[1].NameText.rectTransform);
            Rect status = ScreenRect(_crew.Rows[1].ActivityText.rectTransform);
            Assert.LessOrEqual(name.xMax, status.xMin + 0.5f, "name ends before the status starts");
            Assert.LessOrEqual(ScreenRect(d.StatusText.rectTransform).xMax, ScreenRect(d.JobText.rectTransform).xMin + 0.5f);
            Assert.AreEqual(0, activities.Count(MinerActivity.Mining));
            Assert.AreNotEqual(a, b);
        }

        [Test]
        public void Fire_AsksFirst_CancelKeeps_ConfirmDismissesOnce()
        {
            GameId a = HireOne();
            GameId b = HireOne();
            GameId c = HireOne();
            GameId vein = MiningSystem.Current.Veins.VeinIds[0];
            Assert.AreEqual(VeinResult.Success, MiningSystem.Current.Veins.TryAddWorker(vein, b));
            long money = _wallet.Balance;
            _workers.Roster.TryGet(b, out WorkerState worker);
            string name = worker.Name;
            _crew.Open();
            _crew.Select(b);

            _crew.Detail.FireButton.onClick.Invoke();
            Assert.IsTrue(_crew.IsConfirmOpen, "Fire only asks");
            Assert.IsTrue(_workers.Roster.Contains(b));
            StringAssert.StartsWith("Fire " + name + "?", _crew.ConfirmText.text);
            StringAssert.Contains("They will stop: Mining", _crew.ConfirmText.text, "says the job will stop");
            _crew.ConfirmNo.onClick.Invoke();
            Assert.IsFalse(_crew.IsConfirmOpen);
            Assert.IsTrue(_workers.Roster.Contains(b), "Cancel keeps the worker");

            _crew.Detail.FireButton.onClick.Invoke();
            _crew.ConfirmYes.onClick.Invoke();
            _crew.ConfirmYes.onClick.Invoke(); // a second fast tap
            Assert.IsFalse(_crew.IsConfirmOpen);
            Assert.IsFalse(_workers.Roster.Contains(b), "fired");
            Assert.AreEqual(2, _workers.Roster.Count, "only once");
            Assert.AreEqual(money, _wallet.Balance, "free");
            Assert.IsFalse(MiningSystem.Current.Veins.FindVeinOf(b).IsValid, "released from the vein");
            Assert.AreEqual(name + " has left the mine.", _crew.MessageText.text);
            Assert.AreEqual(c, _crew.SelectedWorker, "the next worker down is selected");
            Assert.AreEqual(2, _crew.Rows.Count(r => r.gameObject.activeSelf));
            Assert.AreEqual("Workers 2 / 8", _crew.WorkerCountText.text);

            _crew.Detail.FireButton.onClick.Invoke();
            _crew.ConfirmYes.onClick.Invoke();
            Assert.AreEqual(a, _crew.SelectedWorker, "after the last line, the one above is selected");
            _crew.Detail.FireButton.onClick.Invoke();
            _crew.ConfirmYes.onClick.Invoke();
            Assert.AreEqual(0, _workers.Roster.Count);
            Assert.IsTrue(_crew.Detail.IsEmpty);
            Assert.IsTrue(_crew.EmptyList.activeSelf);
        }

        [Test]
        public void Payroll_ShowsNextPay_OwedWages_AndUnpaidWorkers()
        {
            GameId a = HireOne();
            GameId b = HireOne();
            _workers.Roster.TryGet(a, out WorkerState wa);
            _workers.Roster.TryGet(b, out WorkerState wb);
            _crew.Open();
            StringAssert.StartsWith("Next pay in ", _crew.NextPayText.text);
            Assert.AreEqual(CrewFormat.PayrollText(wa.DailySalary + wb.DailySalary, 0), _crew.PayrollText.text);

            // Only enough money for the first worker at midnight.
            long target = wa.DailySalary;
            Assert.AreEqual(MoneyResult.Success, _wallet.TrySpend(EconomySystem.Current.NewTransactionId(), _wallet.Balance - target, "test.set"));
            Assert.IsTrue(_workers.Payroll.OnDayStarted(GameTimeSystem.Current.Clock.Day + 1));
            _crew.Refresh();

            Assert.AreEqual(0, _wallet.Balance);
            Assert.AreEqual(HireFormat.MiningText(WorkerAbility.MiningEfficiency(_workers.Rules, wa.Stats)), _crew.Rows[0].MiningText.text, "paid: mining as usual");
            Assert.AreEqual(CrewFormat.UnpaidMark, _crew.Rows[1].MiningText.text, "unpaid: red mark in the list");
            Assert.AreEqual(CrewFormat.PayrollText(wa.DailySalary + wb.DailySalary, wb.DailySalary), _crew.PayrollText.text, "owed total in the header");
            Assert.AreEqual("", _crew.Detail.OwedText.text);
            _crew.Rows[1].Button.onClick.Invoke();
            Assert.AreEqual(CrewFormat.OwedText(wb.DailySalary), _crew.Detail.OwedText.text);

            // Paid up the next midnight: the marks go away.
            Assert.AreEqual(MoneyResult.Success, _wallet.TryAdd(EconomySystem.Current.NewTransactionId(), 10000, "test.set"));
            Assert.IsTrue(_workers.Payroll.OnDayStarted(GameTimeSystem.Current.Clock.Day + 2));
            _crew.Refresh();
            Assert.IsFalse(_crew.Rows[1].IsUnpaid);
            Assert.AreEqual("", _crew.Detail.OwedText.text);
            Assert.AreEqual(CrewFormat.PayrollText(wa.DailySalary + wb.DailySalary, 0), _crew.PayrollText.text);
        }

        [Test]
        public void PaydayNotice_ShowsTheWages_RedWhenShort()
        {
            var notice = Object.FindAnyObjectByType<PayrollNotice>();
            Assert.IsNotNull(notice, "payday notice in the scene");
            Assert.IsFalse(notice.IsShowing);
            GameBootstrap.Instance.Events.Publish(new PayrollPaidEvent(1, 280, 3, 0, 0));
            Assert.IsTrue(notice.IsShowing);
            Assert.AreEqual("Paid wages $280", notice.Text.text);
            GameBootstrap.Instance.Events.Publish(new PayrollPaidEvent(2, 0, 0, 2, 190));
            StringAssert.StartsWith("Not enough money for wages", notice.Text.text);
            Assert.Greater(notice.Text.color.r, notice.Text.color.g, "red when short");
            notice.Hide();
            GameBootstrap.Instance.Events.Publish(new PayrollPaidEvent(3, 0, 0, 0, 0));
            Assert.IsFalse(notice.IsShowing, "nothing when nobody is hired");
            var rect = (RectTransform)notice.Text.transform.parent;
            Assert.AreEqual(rect.parent.childCount - 1, rect.GetSiblingIndex(), "drawn above the open screens");
        }

        [Test]
        public void ConfirmWindow_ClosesWhenTheScreenCloses_OrTheWorkerIsGone()
        {
            GameId a = HireOne();
            HireOne();
            _crew.Open();
            _crew.Detail.FireButton.onClick.Invoke();
            Assert.IsTrue(_crew.IsConfirmOpen);
            _crew.Close();
            _crew.Open();
            Assert.IsFalse(_crew.IsConfirmOpen, "closing the screen cancels");
            Assert.AreEqual(2, _workers.Roster.Count);

            _crew.Detail.FireButton.onClick.Invoke();
            Assert.AreEqual(DismissResult.Success, _workers.Dismissal.TryDismiss(a));
            _crew.Refresh();
            Assert.IsFalse(_crew.IsConfirmOpen, "the window never fires someone already gone");
            _crew.ConfirmYes.onClick.Invoke();
            Assert.AreEqual(1, _workers.Roster.Count, "a late tap fires nobody else");
        }

        // A UI box in world space (corners), to check two boxes do not overlap.
        private static Rect WorldRect(RectTransform box)
        {
            var corners = new Vector3[4];
            box.GetWorldCorners(corners);
            return Rect.MinMaxRect(corners[0].x, corners[0].y, corners[2].x, corners[2].y);
        }
    }
}
