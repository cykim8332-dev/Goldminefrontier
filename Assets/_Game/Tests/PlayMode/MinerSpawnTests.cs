using System.Collections;
using System.Collections.Generic;
using GoldMineFrontier.AI;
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

namespace GoldMineFrontier.Tests.PlayMode
{
    /// <summary>
    /// STEP 062: hired miners in the real scene — a new game has none; hiring makes exactly one miner per worker, standing on the
    /// walkable map next to the ore storage with the worker's id, name and type color; eight miners stand apart; a tap selects
    /// the miner and its name tag shows; firing removes the miner at once and clears the selection and tag; a roster replaced
    /// without events (new game, load) is matched again; after a scene reload the hired miners are back.
    /// (고용된 광부 등장: 광부마다 하나, 광석 저장소 옆, ID·이름·유형 색, 탭 선택·이름표, 해고 즉시 사라짐, 불러오기·장면 재로드 후 복원)
    /// </summary>
    public class MinerSpawnTests
    {
        private MinerSpawner _spawner;
        private WorkerSystem _workers;

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            yield return SceneManager.LoadSceneAsync("TestMine", LoadSceneMode.Single);
            yield return null;
            Camera.main.GetComponent<QuarterViewCamera>().FitWholeArea(); // the game opens closer (STEP 111); these tests use the whole-mine view
            ResetGame();
            _workers = WorkerSystem.Current;
            _spawner = Object.FindAnyObjectByType<MinerSpawner>();
            Assert.IsNotNull(_spawner, "miner spawner in the scene");
            yield return null;
        }

        [TearDown]
        public void TearDown()
        {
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

        // Adds workers straight to the roster (no money involved) to fill the crew.
        private GameId AddWorker(int index)
        {
            WorkerTypeDefinition type = _workers.WorkerTypes[index % _workers.WorkerTypes.Count];
            Assert.AreEqual(WorkerResult.Success, _workers.Roster.TryAddWorker(type, "Test Miner " + (char)('A' + index), new WorkerStats(50, 50, 50, 50), 100, out GameId id));
            return id;
        }

        private static float Flat(Vector3 a, Vector3 b) => Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));

        [UnityTest]
        public IEnumerator NewGame_HasNoMiners_AndTheTestCapsuleIsGone()
        {
            yield return null;
            Assert.AreEqual(0, _workers.Roster.Count);
            Assert.AreEqual(0, _spawner.Count, "nobody hired, nobody in the mine");
            Assert.AreEqual(0, Object.FindObjectsByType<CharacterMover>(FindObjectsSortMode.None).Length, "STEP 061 TestWalker removed");
            Assert.IsNull(GameObject.Find("TestWalker"));
            Assert.IsNotNull(_spawner.Prefab);
            Vector3 spot = _spawner.SpawnPoint.position;
            Assert.IsTrue(spot.z < -2f && spot.z > -12f && spot.x > -6f && spot.x < 2f, "developer decision: just south of the ore storage, north of gold processing");
            Assert.GreaterOrEqual(_spawner.PlaceCount, 8, "a place for every worker the crew can hold");
        }

        [UnityTest]
        public IEnumerator Hiring_MakesOneMiner_NextToTheStorage_WithIdNameAndColor()
        {
            GameId id = HireOne();
            Assert.AreEqual(1, _spawner.Count, "appears as soon as hired");
            Assert.IsTrue(_spawner.TryGetMiner(id, out MinerView miner));
            yield return null;
            yield return null;
            Assert.IsTrue(_workers.Roster.TryGet(id, out WorkerState worker));
            Assert.AreEqual(id, miner.WorkerId);
            Assert.AreEqual(id, miner.Selectable.Id);
            Assert.AreEqual(EntityKind.Worker, miner.Selectable.Kind);
            Assert.AreEqual(worker.Name, miner.Selectable.DisplayName);
            Assert.AreEqual(WorkerTypeColors.For(worker.DefinitionId), miner.BodyColor, "developer decision: type color");
            Assert.IsNotNull(miner.Model, "a person, not the capsule (STEP 114)");
            Assert.IsFalse(miner.Body.enabled, "the capsule is only the shape for taps");
            var block = new MaterialPropertyBlock();
            foreach (Renderer part in miner.Model.GetComponentsInChildren<Renderer>())
            {
                Assert.IsTrue(part.enabled, part.name);
                part.GetPropertyBlock(block);
                Color shown = block.GetColor("_HelmetColor");
                for (int c = 0; c < 4; c++)
                {
                    Assert.AreEqual(miner.BodyColor[c], shown[c], 0.01f, part.name + " hard hat (channel " + c + ")");
                }
            }
            Assert.IsNotNull(_spawner.People.Find(worker.Person), "who it looks like is written down");
            Assert.AreEqual(_workers.Names.IsWomansName(worker.Name), _spawner.People.Find(worker.Person).IsWoman, "the face fits the name");
            Assert.IsTrue(miner.Mover.IsReady, "stands on the walkable map");
            Vector3 towardsView = -Camera.main.transform.forward;
            Assert.Less(Vector3.Angle(miner.transform.forward, new Vector3(towardsView.x, 0f, towardsView.z)), 10f, "its face is seen in the opening view");
            Assert.Less(Flat(miner.transform.position, _spawner.SpawnPoint.position), 4f, "next to the ore storage");
            Assert.AreEqual(0f, miner.transform.position.y, 0.15f, "on the ground");

            _spawner.Sync();
            Assert.AreEqual(1, _spawner.Count, "matching again never makes a second miner");
            Assert.AreEqual(1, Object.FindObjectsByType<MinerView>(FindObjectsSortMode.None).Length);
        }

        [UnityTest]
        public IEnumerator EightMiners_StandApart_OnTheMap()
        {
            var ids = new List<GameId>();
            for (int i = 0; i < 8; i++)
            {
                ids.Add(AddWorker(i));
            }
            yield return null;
            yield return null;
            Assert.AreEqual(8, _spawner.Count);
            List<MinerView> miners = _spawner.GetMiners();
            for (int i = 0; i < miners.Count; i++)
            {
                Assert.IsTrue(miners[i].Mover.IsReady, miners[i].name + " on the map");
                Assert.IsTrue(ids.Contains(miners[i].WorkerId));
                for (int j = i + 1; j < miners.Count; j++)
                {
                    Assert.Greater(Flat(miners[i].transform.position, miners[j].transform.position), 1.2f, "miners do not stand inside each other");
                }
            }
        }

        [UnityTest]
        public IEnumerator Tap_SelectsTheMiner_AndShowsItsName_FiringRemovesItAtOnce()
        {
            GameId id = HireOne();
            Assert.IsTrue(_spawner.TryGetMiner(id, out MinerView miner));
            yield return null;
            yield return null;
            var selection = Object.FindAnyObjectByType<SelectionController>();
            var tag = Object.FindAnyObjectByType<MinerNameTag>();
            Assert.IsNotNull(tag, "name tag in the scene");
            Assert.IsFalse(tag.IsShowing, "developer decision: only while selected");

            Camera cam = Camera.main;
            Vector3 screen = cam.WorldToScreenPoint(miner.transform.position + Vector3.up * 0.9f);
            Assert.IsTrue(selection.TryPick(screen, out SelectableObject picked), "a tap on the miner picks something");
            Assert.AreSame(miner.Selectable, picked, "the tap picks the miner");
            selection.SetSelection(picked);
            tag.Refresh();
            Assert.IsTrue(tag.IsShowing);
            Assert.IsTrue(_workers.Roster.TryGet(id, out WorkerState worker));
            Assert.AreEqual(worker.Name, tag.Text.text);
            Vector2 tagScreen = RectTransformUtility.WorldToScreenPoint(null, tag.Tag.position);
            Assert.Greater(tagScreen.y, screen.y, "above the miner");
            Assert.Less(Mathf.Abs(tagScreen.x - screen.x), 40f, "over the miner");

            Assert.AreEqual(DismissResult.Success, _workers.Dismissal.TryDismiss(id));
            Assert.AreEqual(0, _spawner.Count, "developer decision: gone at once");
            Assert.IsFalse(miner.gameObject.activeSelf, "cannot be tapped any more this frame");
            tag.Refresh();
            Assert.IsFalse(tag.IsShowing, "tag hidden");
            yield return null;
            Assert.IsTrue(miner == null, "destroyed");
            Assert.IsTrue(selection.Current == null, "the selection no longer points at a miner");
        }

        [UnityTest]
        public IEnumerator InAMachine_ThePersonIsHidden_AndBackAfterwards()
        {
            GameId id = HireOne();
            Assert.IsTrue(_spawner.TryGetMiner(id, out MinerView miner));
            yield return null;
            Vector3 place = miner.transform.position;
            Renderer[] parts = miner.GetComponentsInChildren<Renderer>(true);
            miner.SetRiding(true, place);
            foreach (Renderer part in parts) Assert.IsFalse(part.enabled, part.name + " while riding");
            miner.SetRiding(false, place);
            foreach (Renderer part in parts) Assert.AreEqual(part != miner.Body, part.enabled, part.name + " after getting out");
        }

        [UnityTest]
        public IEnumerator AMinerWithoutAPersonYet_GetsOne_AndKeepsItsFaceAfterLoading()
        {
            GameId id = AddWorker(0);
            Assert.AreEqual(WorkerResult.Success, _workers.Roster.TrySetPerson(id, MinerPeople.MaxNumber)); // a person that no longer exists
            string json = _workers.Roster.CaptureJson();
            _workers.Roster.ResetToNewGame();
            yield return null;
            _workers.Roster.RestoreJson(json, _workers.Roster.SaveDataVersion);
            _spawner.Sync();
            Assert.IsTrue(_workers.Roster.TryGet(id, out WorkerState worker));
            int person = worker.Person;
            Assert.IsNotNull(_spawner.People.Find(person));
            Assert.IsTrue(_spawner.TryGetMiner(id, out MinerView miner));
            Assert.IsNotNull(miner.Model);
            json = _workers.Roster.CaptureJson();
            _workers.Roster.RestoreJson(json, _workers.Roster.SaveDataVersion);
            GameBootstrap.Instance.Events.Publish(new GameStateRestoredEvent());
            yield return null;
            Assert.IsTrue(_workers.Roster.TryGet(id, out worker));
            Assert.AreEqual(person, worker.Person);
        }

        [UnityTest]
        public IEnumerator RosterReplacedWithoutEvents_IsMatchedAgain()
        {
            AddWorker(0);
            AddWorker(1);
            yield return null;
            Assert.AreEqual(2, _spawner.Count);
            string json = _workers.Roster.CaptureJson();
            var saved = new List<GameId>(_workers.Roster.WorkerIds);

            _workers.Roster.ResetToNewGame(); // a new game: no events
            yield return null;
            Assert.AreEqual(0, _spawner.Count);
            Assert.AreEqual(0, Object.FindObjectsByType<MinerView>(FindObjectsSortMode.None).Length);

            _workers.Roster.RestoreJson(json, _workers.Roster.SaveDataVersion); // a load: no events
            _spawner.Sync(); // what loading calls (STEP 109)
            Assert.AreEqual(2, _spawner.Count);
            foreach (GameId id in saved)
            {
                Assert.IsTrue(_spawner.TryGetMiner(id, out _), id + " back after loading");
            }
        }

        [UnityTest]
        public IEnumerator AfterASceneReload_TheHiredMinersAreBack()
        {
            GameId id = HireOne();
            yield return SceneManager.LoadSceneAsync("TestMine", LoadSceneMode.Single);
            yield return null;
            yield return null;
            var spawner = Object.FindAnyObjectByType<MinerSpawner>();
            Assert.AreNotSame(_spawner, spawner);
            Assert.AreEqual(1, spawner.Count, "the roster outlives the scene; its miner is made again");
            Assert.IsTrue(spawner.TryGetMiner(id, out MinerView miner));
            Assert.IsTrue(miner.Mover.IsReady);
        }
    }
}
