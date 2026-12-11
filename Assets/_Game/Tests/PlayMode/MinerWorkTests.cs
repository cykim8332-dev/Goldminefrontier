using System.Collections;
using System.Collections.Generic;
using GoldMineFrontier.AI;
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
    /// STEP 064: vein jobs in the real scene — an assigned miner walks to its reserved work spot and starts Mining there (done
    /// criterion: the miner moves to its assigned workplace); no ore before it arrives (developer decision); three miners get three
    /// different spots; cancelling wraps up and walks back to the waiting place next to the ore storage (developer decision);
    /// the vein window lists the spots and assigns through the "Assign" picker (developer decision), X cancels.
    /// (작업 배정: 배정한 광부가 작업 위치로 걸어가 채굴, 도착 전 생산 없음, 3명은 서로 다른 위치, 취소하면 마무리 후 대기 장소로, 광맥 창 Assign·X)
    /// </summary>
    public class MinerWorkTests
    {
        private WorkerSystem _workers;
        private MinerSpawner _spawner;
        private MinerWorkController _controller;
        private OreVeins _veins;
        private GameId _veinA;

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            yield return SceneManager.LoadSceneAsync("TestMine", LoadSceneMode.Single);
            yield return null;
            ResetGame();
            _workers = WorkerSystem.Current;
            _spawner = Object.FindAnyObjectByType<MinerSpawner>();
            _controller = Object.FindAnyObjectByType<MinerWorkController>();
            Assert.IsNotNull(_controller, "work controller in the scene");
            _veins = MiningSystem.Current.Veins;
            _veinA = _veins.FindBySite("test_a");
            GameTimeSystem.Current.SetSpeed(3f);
            GameTimeSystem.Current.Resume();
            yield return null;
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
            ResetGame();
        }

        private static void ResetGame()
        {
            MiningSystem.Current?.Veins.ResetToNewGame();
            WorkerSystem.Current?.Jobs?.ResetToVeins();
            WorkerSystem.Current?.Roster.ResetToNewGame();
            WorkerSystem.Current?.Activities?.ResetToRoster();
            WorkerSystem.Current?.Market.ResetToNewGame();
            WorkerSystem.Current?.Payroll.ResetToNewGame();
            EconomySystem.Current?.Wallet?.ResetToNewGame();
        }

        private GameId HireOne()
        {
            Assert.AreEqual(HireResult.Success, _workers.Hiring.TryHire(_workers.Market.Candidates[0].Id, out GameId worker));
            return worker;
        }

        private static float Flat(Vector3 a, Vector3 b) => Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));

        private IEnumerator WaitFor(System.Func<bool> condition, float seconds)
        {
            float deadline = Time.realtimeSinceStartup + seconds;
            while (!condition() && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator AssignedMiner_WalksToItsSpot_AndMinesOnlyAfterArriving()
        {
            GameId id = HireOne();
            yield return null;
            yield return null;
            Assert.IsTrue(_spawner.TryGetMiner(id, out MinerView miner));
            Vector3 start = miner.transform.position;
            long oreBefore = MiningSystem.Current.Production.MinedKilograms;

            Assert.AreEqual(AssignResult.Success, _workers.Jobs.TryAssign(id, _veinA));
            Assert.IsTrue(_workers.Jobs.TryGetJob(id, out GameId vein, out int spot));
            Assert.IsTrue(_controller.TryGetSpotPosition(vein, spot, out Vector3 target));
            yield return null;
            Assert.AreEqual(MinerActivity.Moving, _workers.Activities.Get(id), "walks to the vein");
            Assert.AreEqual(MoveState.Moving, miner.Mover.State);

            // Walking at 3x: no ore yet (developer decision: only miners that arrived produce).
            yield return WaitFor(() => Flat(miner.transform.position, start) > 3f, 10f);
            Assert.AreEqual(MinerActivity.Moving, _workers.Activities.Get(id));
            Assert.AreEqual(oreBefore, MiningSystem.Current.Production.MinedKilograms, "nothing mined while walking");

            yield return WaitFor(() => _workers.Activities.Get(id) == MinerActivity.Mining, 30f);
            Assert.AreEqual(MinerActivity.Mining, _workers.Activities.Get(id), "done criterion: reaches the workplace and mines");
            Assert.LessOrEqual(Flat(miner.transform.position, target), CharacterMover.ArrivalRadius + 0.05f, "stands on its reserved spot");

            yield return WaitFor(() => MiningSystem.Current.Production.MinedKilograms > oreBefore, 15f);
            Assert.Greater(MiningSystem.Current.Production.MinedKilograms, oreBefore, "ore comes once it mines");
        }

        [UnityTest]
        public IEnumerator ThreeMiners_GetThreeSpots_TheFourthIsRefused()
        {
            var ids = new List<GameId>();
            for (int i = 0; i < 4; i++)
            {
                ids.Add(HireOne());
            }
            yield return null;
            for (int i = 0; i < 3; i++)
            {
                Assert.AreEqual(AssignResult.Success, _workers.Jobs.TryAssign(ids[i], _veinA));
            }
            Assert.AreEqual(AssignResult.VeinFull, _workers.Jobs.TryAssign(ids[3], _veinA), "the card allows 3");
            yield return WaitFor(() => _workers.Activities.Count(MinerActivity.Mining) == 3, 40f);
            Assert.AreEqual(3, _workers.Activities.Count(MinerActivity.Mining));
            var positions = new List<Vector3>();
            for (int i = 0; i < 3; i++)
            {
                Assert.IsTrue(_spawner.TryGetMiner(ids[i], out MinerView m));
                positions.Add(m.transform.position);
            }
            for (int i = 0; i < 3; i++)
            {
                for (int j = i + 1; j < 3; j++)
                {
                    Assert.Greater(Flat(positions[i], positions[j]), 0.8f, "each on its own spot");
                }
            }
            Assert.AreEqual(MinerActivity.Idle, _workers.Activities.Get(ids[3]));
        }

        [UnityTest]
        public IEnumerator Cancel_WrapsUp_ThenWalksBackToItsPlace()
        {
            GameId id = HireOne();
            yield return null;
            Assert.IsTrue(_spawner.TryGetHome(id, out Vector3 home));
            _workers.Jobs.TryAssign(id, _veinA);
            yield return WaitFor(() => _workers.Activities.Get(id) == MinerActivity.Mining, 30f);
            Assert.AreEqual(MinerActivity.Mining, _workers.Activities.Get(id));

            Assert.IsTrue(_workers.Jobs.TryCancel(id));
            yield return null;
            Assert.AreEqual(MinerActivity.Finishing, _workers.Activities.Get(id), "developer decision: wraps up first");
            Assert.AreEqual(0, MiningSystem.Current.Production.CountWorking(_veins.TryGet(_veinA, out OreVeinState v) ? v : null));
            yield return WaitFor(() => _workers.Activities.Get(id) == MinerActivity.Moving, 10f);
            Assert.AreEqual(MinerActivity.Moving, _workers.Activities.Get(id), "then walks back");
            yield return WaitFor(() => _workers.Activities.Get(id) == MinerActivity.Idle, 30f);
            Assert.AreEqual(MinerActivity.Idle, _workers.Activities.Get(id));
            Assert.IsTrue(_spawner.TryGetMiner(id, out MinerView miner));
            Assert.LessOrEqual(Flat(miner.transform.position, home), MinerWorkController.HomeRadius, "back at its place next to the ore storage");
        }

        [UnityTest]
        public IEnumerator Walking_MinerCanBeSentBackOrToWorkAgain()
        {
            GameId id = HireOne();
            yield return null;
            _workers.Jobs.TryAssign(id, _veinA);
            yield return new WaitForSeconds(0.5f);
            Assert.AreEqual(MinerActivity.Moving, _workers.Activities.Get(id));
            Assert.IsTrue(_workers.Jobs.TryCancel(id), "cancel while walking");
            yield return null;
            Assert.AreEqual(MinerActivity.Moving, _workers.Activities.Get(id), "turns around (no wrap-up: it was not working)");
            Assert.IsTrue(_spawner.TryGetHome(id, out Vector3 home));
            Assert.IsTrue(_spawner.TryGetMiner(id, out MinerView miner));
            Assert.LessOrEqual(Flat(miner.Mover.Destination, home), 1f, "heading home");
            Assert.AreEqual(AssignResult.Success, _workers.Jobs.TryAssign(id, _veinA), "a walking miner can be sent to work again");
            yield return WaitFor(() => _workers.Activities.Get(id) == MinerActivity.Mining, 30f);
            Assert.AreEqual(MinerActivity.Mining, _workers.Activities.Get(id));
        }

        [UnityTest]
        public IEnumerator VeinWindow_AssignPicker_AndX()
        {
            GameId a = HireOne();
            GameId b = HireOne();
            yield return null;
            var selection = Object.FindAnyObjectByType<SelectionController>();
            var veinPanel = Object.FindAnyObjectByType<VeinInfoPanel>();
            var crew = Object.FindAnyObjectByType<VeinCrewView>();
            Assert.IsNotNull(crew, "miner lines in the vein window");
            OreVeinView view = null;
            foreach (OreVeinView v in Object.FindObjectsByType<OreVeinView>(FindObjectsSortMode.None))
            {
                if (_veins.FindBySite(v.SiteKey) == _veinA)
                {
                    view = v;
                }
            }
            Assert.IsNotNull(view, "the scene has the vein object for the test vein");
            view.Link(); // the reset gave the veins new ids
            selection.SetSelection(view.GetComponent<SelectableObject>());
            veinPanel.Refresh();
            crew.Refresh();
            Assert.IsTrue(veinPanel.IsOpen);
            Assert.AreEqual(3, CountVisible(crew.Rows), "one line per work spot (3)");
            Assert.AreEqual(JobFormat.EmptySpot, crew.Rows[0].NameText.text);
            Assert.IsFalse(crew.Rows[0].RemoveButton.gameObject.activeSelf, "no X on a free spot");
            Assert.IsTrue(crew.AssignButton.interactable);

            crew.AssignButton.onClick.Invoke();
            MinerPickerPanel picker = crew.Picker;
            Assert.IsTrue(picker.IsOpen, "developer decision: Assign opens the miner picker");
            Assert.AreEqual(_veinA, picker.VeinId);
            _veins.TryGet(_veinA, out OreVeinState vein);
            Assert.AreEqual(JobFormat.PickerTitle(vein.DisplayName), picker.TitleText.text);
            Assert.IsTrue(picker.Rows[0].gameObject.activeSelf && picker.Rows[1].gameObject.activeSelf);
            Assert.IsFalse(picker.Rows[2].gameObject.activeSelf, "only hired miners");
            Assert.IsTrue(picker.Rows[1].IsAvailable);

            picker.Rows[1].Button.onClick.Invoke();
            Assert.IsFalse(picker.IsOpen, "closes after a pick");
            Assert.AreEqual(_veinA, _workers.Jobs.VeinOf(b), "the tapped miner got the job");
            crew.Refresh();
            Assert.AreEqual(b, crew.Rows[0].WorkerId);
            _workers.Roster.TryGet(b, out WorkerState worker);
            Assert.AreEqual(worker.Name, crew.Rows[0].NameText.text);
            Assert.IsTrue(crew.Rows[0].RemoveButton.gameObject.activeSelf);

            crew.AssignButton.onClick.Invoke();
            picker.Refresh();
            Assert.IsFalse(picker.Rows[1].IsAvailable, "already on this vein");
            Assert.IsFalse(picker.Rows[1].Button.interactable);
            StringAssert.StartsWith("On ", picker.Rows[1].NoteText.text);
            Assert.IsTrue(picker.Rows[0].IsAvailable);
            picker.CloseButton.onClick.Invoke();
            Assert.IsFalse(picker.IsOpen);

            crew.Rows[0].RemoveButton.onClick.Invoke();
            Assert.AreEqual(GameId.None, _workers.Jobs.VeinOf(b), "X cancels the job");
            crew.Refresh();
            Assert.AreEqual(JobFormat.EmptySpot, crew.Rows[0].NameText.text);

            crew.AssignButton.onClick.Invoke();
            Assert.IsTrue(picker.IsOpen);
            selection.SetSelection(null);
            veinPanel.Refresh();
            crew.Refresh();
            Assert.IsFalse(picker.IsOpen, "closes with the vein window");
            Assert.AreNotEqual(a, b);
        }

        [UnityTest]
        public IEnumerator Stats_DecideTheAmount_AndTheVeinWindowShowsEachRate()
        {
            // STEP 065: production in the real scene adds each mining miner's own rate (stats, strength vs hardness).
            GameId a = HireOne();
            GameId b = HireOne();
            yield return null;
            Assert.AreEqual(AssignResult.Success, _workers.Jobs.TryAssign(a, _veinA));
            Assert.AreEqual(AssignResult.Success, _workers.Jobs.TryAssign(b, _veinA));
            yield return WaitFor(() => _workers.Activities.Get(a) == MinerActivity.Mining && _workers.Activities.Get(b) == MinerActivity.Mining, 40f);
            Assert.AreEqual(MinerActivity.Mining, _workers.Activities.Get(a));
            Assert.AreEqual(MinerActivity.Mining, _workers.Activities.Get(b));

            MiningProduction production = MiningSystem.Current.Production;
            Assert.IsTrue(_veins.TryGet(_veinA, out OreVeinState vein));
            long expectedTeam = 0;
            foreach (GameId id in new[] { a, b })
            {
                Assert.IsTrue(_workers.Roster.TryGet(id, out WorkerState worker));
                MinerPower power = production.PowerOf(id);
                Assert.AreEqual(WorkerAbility.MiningEfficiency(_workers.Rules, worker.Stats), power.EfficiencyPermille, "efficiency from the stats");
                Assert.AreEqual(worker.Stats.Strength, power.Strength);
                expectedTeam += MiningCalculator.MinerPermille(MiningSystem.Current.Rates, vein.RockHardness, power);
            }
            Assert.AreEqual(expectedTeam, production.TeamPermille(vein));

            long firstMinute = production.LastMinute;
            long workBefore = vein.ProducedKilograms * MiningCalculator.WorkUnitsPerKilogram + production.LeftoverWork(_veinA);
            yield return WaitFor(() => production.LastMinute >= firstMinute + 10, 30f);
            long minutes = production.LastMinute - firstMinute;
            Assert.GreaterOrEqual(minutes, 10);
            long workAfter = vein.ProducedKilograms * MiningCalculator.WorkUnitsPerKilogram + production.LeftoverWork(_veinA);
            Assert.AreEqual(MiningSystem.Current.Rates.BaseKilogramsPerWorkerHour * expectedTeam * minutes, workAfter - workBefore,
                "the scene mined exactly the two miners' own rates");

            var selection = Object.FindAnyObjectByType<SelectionController>();
            var crew = Object.FindAnyObjectByType<VeinCrewView>();
            OreVeinView view = null;
            foreach (OreVeinView v in Object.FindObjectsByType<OreVeinView>(FindObjectsSortMode.None))
            {
                if (_veins.FindBySite(v.SiteKey) == _veinA)
                {
                    view = v;
                }
            }
            Assert.IsNotNull(view);
            view.Link();
            selection.SetSelection(view.GetComponent<SelectableObject>());
            Object.FindAnyObjectByType<VeinInfoPanel>().Refresh();
            crew.Refresh();
            int shown = 0;
            foreach (VeinCrewRowView row in crew.Rows)
            {
                if (row.gameObject.activeSelf && row.WorkerId.IsValid)
                {
                    Assert.IsNotNull(row.RateText, "rate column in the scene");
                    Assert.AreEqual(JobFormat.RateText(production.MinerKilogramsPerHour(vein, row.WorkerId)), row.RateText.text);
                    StringAssert.EndsWith(" t/h", row.RateText.text);
                    shown++;
                }
                else if (row.gameObject.activeSelf)
                {
                    Assert.AreEqual("", row.RateText.text, "no rate on a free spot");
                }
            }
            Assert.AreEqual(2, shown, "developer decision: each miner's rate at this vein");

            Canvas.ForceUpdateCanvases();
            foreach (VeinCrewRowView row in crew.Rows)
            {
                var rowRect = (RectTransform)row.transform;
                var layout = row.GetComponent<UnityEngine.UI.HorizontalLayoutGroup>();
                float least = layout.spacing * (rowRect.childCount - 1);
                foreach (Transform child in rowRect)
                {
                    least += child.GetComponent<UnityEngine.UI.LayoutElement>().minWidth;
                }
                Assert.LessOrEqual(least, rowRect.rect.width + 0.5f, "name, rate, status and X fit in the window");
                if (row.gameObject.activeInHierarchy)
                {
                    Assert.GreaterOrEqual(((RectTransform)row.NameText.transform).rect.width, 120f, "room for the name");
                    var x = (RectTransform)row.RemoveButton.transform;
                    Assert.LessOrEqual(x.anchoredPosition.x + x.rect.width * (1f - x.pivot.x), rowRect.rect.width + 0.5f, "X stays inside");
                }
            }
        }

        [UnityTest]
        public IEnumerator DepletedVein_MinerWrapsUp_AndWalksBack()
        {
            // STEP 065 developer decision: a dry vein lets its miners go; they finish up and walk back to their place.
            GameId id = HireOne();
            yield return null;
            Assert.IsTrue(_spawner.TryGetHome(id, out Vector3 home));
            Assert.AreEqual(AssignResult.Success, _workers.Jobs.TryAssign(id, _veinA));
            yield return WaitFor(() => _workers.Activities.Get(id) == MinerActivity.Mining, 30f);
            Assert.AreEqual(MinerActivity.Mining, _workers.Activities.Get(id));

            Assert.IsTrue(_veins.TryGet(_veinA, out OreVeinState vein));
            Assert.AreEqual(VeinResult.Success, _veins.TryMineOre(_veinA, vein.RemainingKilograms, new GameId(EntityKind.OreBatch, 9_000_001), out _));
            Assert.IsTrue(vein.IsDepleted);
            Assert.AreEqual(GameId.None, _workers.Jobs.VeinOf(id), "the job ends with the vein");
            yield return null;
            Assert.AreEqual(MinerActivity.Finishing, _workers.Activities.Get(id), "wraps up first");
            yield return WaitFor(() => _workers.Activities.Get(id) == MinerActivity.Idle
                && _spawner.TryGetMiner(id, out MinerView m) && Flat(m.transform.position, home) <= MinerWorkController.HomeRadius, 40f);
            Assert.AreEqual(MinerActivity.Idle, _workers.Activities.Get(id));
            Assert.IsTrue(_spawner.TryGetMiner(id, out MinerView miner));
            Assert.LessOrEqual(Flat(miner.transform.position, home), MinerWorkController.HomeRadius, "back at its place");
            Assert.AreEqual(AssignResult.VeinDepleted, _workers.Jobs.TryAssign(id, _veinA));
        }

        [UnityTest]
        public IEnumerator TiredMiner_RestsAtItsSpot_SlowerWhenTired_ThenMinesAgain()
        {
            // STEP 066 developer decisions: rest at 80% right at the work spot (keeping the job), mine again at 20%, slower when tired.
            GameId id = HireOne();
            yield return null;
            Assert.IsNotNull(_workers.Fatigue, "fatigue runs in the worker system");
            Assert.AreEqual(WorkerResult.Success, _workers.Roster.TryChangeFatigue(id, 78));
            Assert.AreEqual(AssignResult.Success, _workers.Jobs.TryAssign(id, _veinA));
            yield return WaitFor(() => _workers.Activities.Get(id) == MinerActivity.Mining, 30f);
            Assert.AreEqual(MinerActivity.Mining, _workers.Activities.Get(id));

            Assert.IsTrue(_workers.Roster.TryGet(id, out WorkerState worker));
            MiningProduction production = MiningSystem.Current.Production;
            int fresh = WorkerAbility.MiningEfficiency(_workers.Rules, worker.Stats);
            Assert.AreEqual(fresh * _workers.Fatigue.Rules.SpeedPermille(worker.Fatigue) / 1000, production.PowerOf(id).EfficiencyPermille,
                "a tired miner mines slower");
            Assert.Less(production.PowerOf(id).EfficiencyPermille, fresh);

            yield return WaitFor(() => _workers.Activities.Get(id) == MinerActivity.Resting, 30f);
            Assert.AreEqual(MinerActivity.Resting, _workers.Activities.Get(id), "rests by itself when tired");
            Assert.GreaterOrEqual(worker.Fatigue, 80);
            Assert.AreEqual(_veinA, _workers.Jobs.VeinOf(id), "keeps its job");
            Assert.IsTrue(_spawner.TryGetMiner(id, out MinerView miner));
            Vector3 restPlace = miner.transform.position;
            Assert.IsTrue(_veins.TryGet(_veinA, out OreVeinState vein));
            Assert.AreEqual(0, production.CountWorking(vein), "resting mines nothing");
            for (int i = 0; i < 10; i++)
            {
                yield return null;
            }
            Assert.Less(Flat(miner.transform.position, restPlace), 0.05f, "rests right at the spot (does not walk away)");
            Assert.AreEqual(MinerActivity.Resting, _workers.Activities.Get(id));

            Assert.AreEqual(WorkerResult.Success, _workers.Roster.TryChangeFatigue(id, 21 - worker.Fatigue)); // skip most of the hour
            yield return WaitFor(() => _workers.Activities.Get(id) == MinerActivity.Mining, 30f);
            Assert.AreEqual(MinerActivity.Mining, _workers.Activities.Get(id), "rested: mines again by itself");
            Assert.LessOrEqual(worker.Fatigue, 20);
            Assert.Less(Flat(miner.transform.position, restPlace), 0.05f, "from the same spot");
            Assert.AreEqual(1, production.CountWorking(vein));
        }

        private static int CountVisible(VeinCrewRowView[] rows)
        {
            int count = 0;
            foreach (VeinCrewRowView row in rows)
            {
                if (row.gameObject.activeSelf)
                {
                    count++;
                }
            }
            return count;
        }
    }
}
