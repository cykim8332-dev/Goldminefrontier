using System.Collections;
using GoldMineFrontier.Construction;
using GoldMineFrontier.Core;
using GoldMineFrontier.Economy;
using GoldMineFrontier.Logistics;
using GoldMineFrontier.Mining;
using GoldMineFrontier.Processing;
using GoldMineFrontier.Raid;
using GoldMineFrontier.Stats;
using GoldMineFrontier.UI;
using GoldMineFrontier.Vehicles;
using GoldMineFrontier.Workers;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace GoldMineFrontier.Tests.PlayMode
{
    /// <summary>
    /// STEP 126-A tutorial in the real scene: the guide box sits under the top bar, above the menu buttons and below the windows, and only
    /// its close button takes touches; a new game shows "1 / 8" with Hire glowing; hiring, assigning, gold in store, a sale, a building and
    /// a raid move it on with "Done!" between; closing hides it and the Stats window's Tutorial button brings it back; it hides while a big window is open; the progress is part
    /// of the save. (튜토리얼 장면 테스트: 위치·터치·단계 진행·닫기·저장)
    /// </summary>
    public class TutorialSceneTests
    {
        private TutorialGuide _guide;

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            yield return SceneManager.LoadSceneAsync("TestMine", LoadSceneMode.Single);
            yield return null;
            ResetGame();
            _guide = Object.FindAnyObjectByType<TutorialGuide>();
            Assert.IsNotNull(_guide, "the tutorial guide is in the scene");
            _guide.Progress.ResetToNewGame();
            GameTimeSystem.Current.SetSpeed(1f);
            GameTimeSystem.Current.Resume();
            yield return null;
            _guide.CheckNow();
            _guide.Refresh();
        }

        [TearDown]
        public void TearDown()
        {
            ResetGame();
            _guide?.Progress.ResetToNewGame();
            GameTimeSystem.Current?.SetSpeed(1f);
            GameTimeSystem.Current?.Resume();
        }

        private static void ResetGame()
        {
            InventorySystem.Current?.Inventory?.ResetToNewGame();
            ProcessingSystem.Current?.Crusher?.ResetToNewGame();
            ProcessingSystem.Current?.GoldPlant?.ResetToNewGame();
            LogisticsSystem.Current?.Requests?.ResetToNewGame();
            LogisticsSystem.Current?.Hauls?.ResetToNewGame();
            MiningSystem.Current?.Veins.ResetToNewGame();
            WorkerSystem.Current?.Jobs?.ResetToVeins();
            WorkerSystem.Current?.Roster.ResetToNewGame();
            WorkerSystem.Current?.Market.ResetToNewGame();
            WorkerSystem.Current?.Activities?.ResetToRoster();
            VehicleSystem.Current?.Fleet?.ResetToNewGame();
            WorkerSystem.Current?.EquipmentJobs?.ResetToVeins();
            WorkerSystem.Current?.TruckDrives?.Reset();
            WorkerSystem.Current?.TruckHauling?.Reset();
            EconomySystem.Current?.Wallet?.ResetToNewGame();
            StatsSystem.Current?.Book?.ResetToNewGame();
        }

        private static void Press(Button button) =>
            ExecuteEvents.Execute(button.gameObject, new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left },
                ExecuteEvents.pointerClickHandler);

        private static StatsPanel Stats => Object.FindAnyObjectByType<StatsPanel>(FindObjectsInactive.Include);

        private static Transform Safe => Object.FindAnyObjectByType<TutorialGuide>().transform.parent;

        private static IEnumerator WaitFor(System.Func<bool> done, float seconds)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (!done() && Time.realtimeSinceStartup < end)
            {
                yield return null;
            }
        }

        // the step shown, after any "Done!" moment
        private IEnumerator Shows(TutorialStep step)
        {
            _guide.CheckNow();
            yield return WaitFor(() => !_guide.ShowsDone, TutorialRules.DoneSeconds + 1f);
            _guide.Refresh();
            Assert.IsTrue(_guide.IsShowing, step + " shows");
            Assert.AreEqual(TutorialRules.Counter(step), _guide.CounterText.text);
            Assert.AreEqual(TutorialRules.Text(step), _guide.StepText.text);
        }

        [UnityTest]
        public IEnumerator Guide_SitsUnderTheTopBar_AboveTheMenu_BelowTheWindows_AndOnlyItsCloseButtonTakesTouches()
        {
            Assert.AreSame(_guide, TutorialGuide.Current);
            Transform safe = Safe;
            int index = _guide.transform.GetSiblingIndex();
            Assert.Greater(index, safe.Find("BuildButton").GetSiblingIndex(), "drawn over the menu buttons");
            Assert.Less(index, safe.Find("HirePanel").GetSiblingIndex(), "under the windows");
            Assert.IsTrue(GameBootstrap.Instance.Saves.TryGet("tutorial.progress", out ISaveable part));
            Assert.AreSame(_guide.Progress, part, "part of the save file");

            yield return Shows(TutorialStep.HireMiner);
            Assert.AreEqual(TutorialTarget.Hire, _guide.Glowing, "Hire glows");
            var hire = (RectTransform)safe.Find("HireButton");
            Assert.IsTrue(_guide.Highlight.gameObject.activeInHierarchy);
            Vector3[] frame = new Vector3[4], button = new Vector3[4];
            _guide.Highlight.GetWorldCorners(frame);
            hire.GetWorldCorners(button);
            Assert.Less(frame[0].x, button[0].x, "the frame goes round the button");
            Assert.Less(frame[0].y, button[0].y);
            Assert.Greater(frame[2].x, button[2].x);
            Assert.Greater(frame[2].y, button[2].y);

            Vector3[] box = new Vector3[4];
            _guide.Box.GetWorldCorners(box);
            Vector3[] bar = new Vector3[4];
            ((RectTransform)safe.Find("TopBar")).GetWorldCorners(bar);
            Assert.LessOrEqual(box[1].y, bar[0].y + 0.5f, "under the top bar");

            foreach (Graphic g in _guide.GetComponentsInChildren<Graphic>(true))
            {
                bool inClose = g.transform.IsChildOf(_guide.CloseButton.transform);
                if (!inClose)
                {
                    Assert.IsFalse(g.raycastTarget, g.name + " lets touches through");
                }
            }
            Assert.IsFalse(_guide.Highlight.GetComponent<CanvasGroup>().blocksRaycasts);
        }

        [UnityTest]
        public IEnumerator Steps_FollowTheGame_WithDoneBetween_UntilTheFirstRaid()
        {
            WorkerSystem workers = WorkerSystem.Current;
            Assert.AreEqual(HireResult.Success, workers.Hiring.TryHire(workers.Market.Candidates[0].Id, out GameId miner));
            _guide.CheckNow();
            _guide.Refresh();
            Assert.IsTrue(_guide.ShowsDone, "Done! after hiring");
            Assert.AreEqual(TutorialRules.DoneText, _guide.StepText.text);
            Assert.AreEqual(TutorialTarget.None, _guide.Glowing, "nothing glows during Done!");
            yield return Shows(TutorialStep.AssignMiner);

            Assert.AreEqual(AssignResult.Success, workers.Jobs.TryAssign(miner, MiningSystem.Current.Veins.FindBySite("test_a")));
            yield return Shows(TutorialStep.FirstOre);

            InventorySystem inventory = InventorySystem.Current;
            Assert.AreEqual(InventoryResult.Success, inventory.Inventory.TryAdd(inventory.NewTransactionId(),
                inventory.FindStorageFor(ResourceType.Gold), ResourceType.Gold, 1000, "test gold"));
            yield return Shows(TutorialStep.FirstSale);
            Assert.AreEqual(TutorialTarget.None, _guide.Glowing);

            EventBus events = GameBootstrap.Instance.Events;
            events.Publish(new MoneyChangedEvent(100, 50, GameId.None, "wage"));
            yield return Shows(TutorialStep.FirstSale);
            events.Publish(new MoneyChangedEvent(100, 160, GameId.None, GoldSale.Reason));
            yield return Shows(TutorialStep.FirstBuilding);
            Assert.AreEqual(TutorialTarget.Build, _guide.Glowing, "Build glows");

            events.Publish(new BuildingBuiltEvent(GameId.None, "building.fuel_tank_basic", "Fuel Tank", Vector2Int.zero, default, 0, GameId.None));
            yield return Shows(TutorialStep.FirstRaid);
            events.Publish(new RaidEndedEvent(default));
            _guide.Refresh();
            Assert.IsTrue(_guide.ShowsDone, "Done! for the last step too");
            yield return WaitFor(() => !_guide.ShowsDone, TutorialRules.DoneSeconds + 1f);
            _guide.Refresh();
            Assert.IsFalse(_guide.IsShowing, "all done: the guide goes away");
            Assert.IsTrue(_guide.Progress.Finished);
            Assert.IsFalse(_guide.Highlight.gameObject.activeSelf);
        }

        [UnityTest]
        public IEnumerator Closing_HidesIt_TheStatsButton_BringsItBack()
        {
            yield return Shows(TutorialStep.HireMiner);
            Press(_guide.CloseButton);
            yield return null;
            Assert.IsFalse(_guide.IsShowing, "closed");
            Assert.IsFalse(_guide.Highlight.gameObject.activeSelf);
            Assert.IsTrue(_guide.Progress.Closed);

            StatsPanel stats = Stats;
            stats.Open();
            Assert.AreEqual("Tutorial: Off", stats.TutorialText.text);
            Press(stats.TutorialButton);
            Assert.AreEqual("Tutorial: On", stats.TutorialText.text);
            _guide.Refresh();
            Assert.IsFalse(_guide.IsShowing, "hidden while a big window is open (they are see-through)");
            stats.Close();
            yield return null;
            Assert.IsTrue(_guide.IsShowing, "on again");
            Assert.IsFalse(_guide.Progress.Closed);
        }

        [UnityTest]
        public IEnumerator Progress_GoesIntoTheSave_AndBack()
        {
            yield return null;
            _guide.Progress.Mark(TutorialStep.FirstOre);
            _guide.Progress.SetClosed(true);
            string json = _guide.Progress.CaptureJson();
            _guide.Progress.ResetToNewGame();
            Assert.AreEqual(0, _guide.Progress.Done);
            Assert.IsTrue(_guide.Progress.TryValidateJson(json, 1, out string error), error);
            _guide.Progress.RestoreJson(json, 1);
            Assert.IsTrue(_guide.Progress.Closed);
            Assert.IsTrue(TutorialRules.TryCurrent(_guide.Progress.Done, out TutorialStep step));
            Assert.AreEqual(TutorialStep.FirstHaul, step, "carries on at the truck step");
            _guide.Refresh();
            Assert.IsFalse(_guide.IsShowing, "still closed after loading");
        }
    }
}
