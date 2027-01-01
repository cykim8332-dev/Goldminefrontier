using System.Collections;
using GoldMineFrontier.AI;
using GoldMineFrontier.Core;
using GoldMineFrontier.Economy;
using GoldMineFrontier.Mining;
using GoldMineFrontier.Workers;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GoldMineFrontier.Tests.PlayMode
{
    /// <summary>
    /// STEP 061: walking in the real scene — the walkable map is built when the game starts (ground walkable; buildings, ore rocks
    /// and walls are obstacles; outside the boundary cannot be reached); a hired miner (STEP 062) walks around a building to its
    /// destination and reports arrival once; it walks 2.5 m per second at 1x, three times as fast at 3x and not at all while
    /// paused; destinations off the map or walled off are refused with a reason and nothing moves; a path closed on the way is
    /// given up with a reason.
    /// (캐릭터 이동: 시작 때 지도 계산, 건물을 피해 도착, 속도 2.5 m/s·배속·일시정지, 갈 수 없는 곳은 이유와 함께 거절, 길이 막히면 포기)
    /// </summary>
    public class NavigationTests
    {
        private static readonly Vector3 StorageCenter = new Vector3(-2f, 0f, 1f); // OreStorage 8 x 6 m
        private NavMap _map;
        private CharacterMover _walker;
        private int _arrived;
        private int _failed;
        private MoveFailure _failure;

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            yield return SceneManager.LoadSceneAsync("TestMine", LoadSceneMode.Single);
            yield return null;
            _map = NavMap.Current;
            Assert.IsNotNull(_map, "walkable map in the scene");
            // STEP 064: the work controller walks idle miners home; switched off so these tests alone steer the walker.
            var work = Object.FindAnyObjectByType<MinerWorkController>();
            Assert.IsNotNull(work, "miner work controller in the scene");
            work.enabled = false;
            // STEP 062: the walker is a real hired miner (the scene's test capsule was replaced by the miner prefab).
            ResetGame();
            Assert.AreEqual(HireResult.Success, WorkerSystem.Current.Hiring.TryHire(WorkerSystem.Current.Market.Candidates[0].Id, out GameId worker));
            Assert.IsTrue(Object.FindAnyObjectByType<MinerSpawner>().TryGetMiner(worker, out MinerView miner), "the hired miner is in the mine");
            _walker = miner.Mover;
            yield return null;
            _arrived = 0;
            _failed = 0;
            _failure = MoveFailure.None;
            _walker.Arrived += m => _arrived++;
            _walker.Failed += (m, f) =>
            {
                _failed++;
                _failure = f;
            };
            GameTimeSystem.Current.SetSpeed(1f);
            GameTimeSystem.Current.Resume();
            yield return null;
        }

        [TearDown]
        public void TearDown()
        {
            ResetGame();
            if (GameTimeSystem.Current != null)
            {
                GameTimeSystem.Current.SetSpeed(1f);
                GameTimeSystem.Current.Resume();
            }
        }

        private static void ResetGame()
        {
            MiningSystem.Current?.Veins.ResetToNewGame();
            WorkerSystem.Current?.Roster.ResetToNewGame();
            WorkerSystem.Current?.Market.ResetToNewGame();
            WorkerSystem.Current?.Payroll.ResetToNewGame();
            EconomySystem.Current?.Wallet?.ResetToNewGame();
        }

        private void Place(Vector3 position)
        {
            Assert.IsTrue(_walker.IsReady, "the walker stands on the map");
            Assert.IsTrue(_walker.Agent.Warp(position));
            _walker.Stop();
        }

        private static float Flat(Vector3 a, Vector3 b) => Vector2.Distance(new Vector2(a.x, a.z), new Vector2(b.x, b.z));

        private static bool InsideStorage(Vector3 p) => p.x > -6f && p.x < 2f && p.z > -2f && p.z < 4f;

        [Test]
        public void Map_IsBuiltAtStart_WithObstaclesAndBoundary()
        {
            Assert.IsTrue(_map.IsReady, "developer decision: built when the game starts");
            Assert.Greater(_map.BuildMilliseconds, 0.0);
            Assert.IsTrue(_walker.IsReady);
            Assert.IsTrue(_map.TrySnap(new Vector3(11f, 0f, 6f), out _), "test space is walkable");
            Assert.IsTrue(_map.TrySnap(new Vector3(0f, 0f, 12f), out _), "open ground is walkable");
            Assert.IsFalse(_map.TrySnap(StorageCenter, out _), "inside a building is not");
            Assert.IsFalse(_map.TrySnap(new Vector3(-15f, 0f, 18f), out _), "inside an ore rock is not");
            Assert.IsFalse(_map.TrySnap(new Vector3(-15f, 0f, -11f), out _), "inside the crusher is not");
            Assert.IsFalse(_map.TrySnap(new Vector3(200f, 0f, 200f), out _), "beyond the ground is not");
            Assert.IsTrue(_map.HasFullPath(new Vector3(11f, 0f, 6f), new Vector3(-20f, 0f, -25f)), "the whole mine is connected");
            Assert.IsFalse(_map.HasFullPath(new Vector3(11f, 0f, 6f), new Vector3(40f, 0f, 40f)), "the boundary walls close the mine");
        }

        [UnityTest]
        public IEnumerator Walker_WalksAroundABuilding_AndArrivesOnce()
        {
            Place(new Vector3(-10f, 0f, 1f));
            var target = new Vector3(6f, 0f, 1f); // straight through the ore storage
            Assert.AreEqual(MoveFailure.None, _walker.MoveTo(target));
            Assert.AreEqual(MoveState.Moving, _walker.State);
            yield return null;
            Assert.Greater(_walker.Agent.path.corners.Length, 2, "the path bends around the building");
            GameTimeSystem.Current.SetSpeed(3f);

            Vector3 last = _walker.transform.position;
            float walked = 0f;
            float deadline = Time.realtimeSinceStartup + 20f;
            while (_walker.State == MoveState.Moving && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
                Vector3 p = _walker.transform.position;
                Assert.IsFalse(InsideStorage(p), "never walks through the building: " + p);
                walked += Flat(last, p);
                last = p;
            }
            Assert.AreEqual(MoveState.Arrived, _walker.State, "arrived (failure: " + _walker.Failure + ")");
            Assert.LessOrEqual(Flat(_walker.transform.position, target), CharacterMover.ArrivalRadius + 0.01f);
            Assert.Greater(walked, 16.5f, "a detour, longer than the straight 16 m");
            Assert.AreEqual(1, _arrived, "arrival is reported once");
            Assert.AreEqual(0, _failed);
            yield return new WaitForSeconds(0.3f);
            Assert.AreEqual(1, _arrived, "and not again while standing there");
        }

        [UnityTest]
        public IEnumerator Speed_Is2Point5PerSecond_FollowsGameSpeed_AndStopsWhenPaused()
        {
            Assert.AreEqual(WorldScale.MinerWalkSpeed, _walker.Speed);
            Assert.AreEqual(2.5f, _walker.Agent.speed, "developer decision: 2.5 m per second");
            Place(new Vector3(6f, 0f, -20f));
            Assert.AreEqual(MoveFailure.None, _walker.MoveTo(new Vector3(6f, 0f, 27f)));
            yield return new WaitForSecondsRealtime(1f); // reach full speed

            float t0 = Time.realtimeSinceStartup;
            Vector3 p0 = _walker.transform.position;
            yield return new WaitForSecondsRealtime(1f);
            float speed1 = Flat(p0, _walker.transform.position) / (Time.realtimeSinceStartup - t0);
            Assert.That(speed1, Is.InRange(2.0f, 2.7f), "about 2.5 m per real second at 1x");

            GameTimeSystem.Current.SetSpeed(3f);
            yield return new WaitForSecondsRealtime(0.3f);
            t0 = Time.realtimeSinceStartup;
            p0 = _walker.transform.position;
            yield return new WaitForSecondsRealtime(1f);
            float speed3 = Flat(p0, _walker.transform.position) / (Time.realtimeSinceStartup - t0);
            Assert.That(speed3, Is.InRange(6.0f, 8.0f), "three times as fast at 3x");

            GameTimeSystem.Current.Pause();
            yield return null;
            Vector3 paused = _walker.transform.position;
            yield return new WaitForSecondsRealtime(0.5f);
            Assert.Less(Flat(paused, _walker.transform.position), 0.01f, "nothing moves while paused");
            Assert.AreEqual(MoveState.Moving, _walker.State, "and the walk is not given up");
            GameTimeSystem.Current.Resume();
            float deadline = Time.realtimeSinceStartup + 15f;
            while (_walker.State == MoveState.Moving && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }
            Assert.AreEqual(MoveState.Arrived, _walker.State, "continues after pause");
        }

        [UnityTest]
        public IEnumerator UnwalkableDestinations_AreRefused_AndNothingMoves()
        {
            Place(new Vector3(11f, 0f, 6f));
            Vector3 start = _walker.transform.position;

            Assert.AreEqual(MoveFailure.TargetOffMap, _walker.MoveTo(StorageCenter), "inside a building");
            Assert.AreEqual(MoveState.Failed, _walker.State);
            Assert.AreEqual(MoveFailure.TargetOffMap, _walker.Failure);
            Assert.AreEqual(MoveFailure.TargetOffMap, _walker.MoveTo(new Vector3(200f, 0f, 200f)), "beyond the ground");
            Assert.AreEqual(MoveFailure.Unreachable, _walker.MoveTo(new Vector3(40f, 0f, 40f)), "outside the boundary walls");
            Assert.AreEqual(MoveState.Failed, _walker.State);
            Assert.AreEqual(1, _walker.QuietRefusals, "STEP 131: the second off-map refusal in a row is not logged again");
            Assert.AreEqual(MoveFailure.Unreachable, _walker.MoveTo(new Vector3(41f, 0f, 40f)));
            Assert.AreEqual(MoveFailure.Unreachable, _walker.MoveTo(new Vector3(42f, 0f, 40f)));
            Assert.AreEqual(3, _walker.QuietRefusals, "repeated unreachable refusals stay quiet");
            yield return new WaitForSeconds(0.5f);
            Assert.Less(Flat(start, _walker.transform.position), 0.01f, "a refused move never sets off");
            Assert.AreEqual(0, _failed, "refusals are answered directly, not as failures on the way");

            Assert.AreEqual(MoveFailure.None, _walker.MoveTo(start + new Vector3(0.1f, 0f, 0f)), "already there");
            Assert.AreEqual(MoveState.Arrived, _walker.State);
            Assert.AreEqual(1, _arrived);
            Assert.AreEqual(MoveFailure.Unreachable, _walker.MoveTo(new Vector3(40f, 0f, 40f)));
            Assert.AreEqual(3, _walker.QuietRefusals, "after an accepted move the next refusal is logged again");
        }

        [UnityTest]
        public IEnumerator Stop_StandsStill()
        {
            Place(new Vector3(6f, 0f, -20f));
            _walker.MoveTo(new Vector3(6f, 0f, 27f));
            yield return new WaitForSeconds(0.5f);
            _walker.Stop();
            Assert.AreEqual(MoveState.Idle, _walker.State);
            yield return new WaitForSeconds(0.3f); // slows down
            Vector3 p = _walker.transform.position;
            yield return new WaitForSeconds(0.5f);
            Assert.Less(Flat(p, _walker.transform.position), 0.05f);
            Assert.AreEqual(0, _arrived);
            Assert.AreEqual(0, _failed);
        }

        [UnityTest]
        public IEnumerator PathClosedOnTheWay_IsGivenUp_WithAReason()
        {
            Place(new Vector3(6f, 0f, -20f));
            Assert.AreEqual(MoveFailure.None, _walker.MoveTo(new Vector3(6f, 0f, 27f)));
            yield return new WaitForSeconds(0.5f);

            // Fence the walker in with carving obstacles.
            Vector3 c = _walker.transform.position;
            var walls = new GameObject[4];
            Vector3[] offsets = { new Vector3(0, 0, 3), new Vector3(0, 0, -3), new Vector3(3, 0, 0), new Vector3(-3, 0, 0) };
            Vector3[] sizes = { new Vector3(7, 2, 0.6f), new Vector3(7, 2, 0.6f), new Vector3(0.6f, 2, 7), new Vector3(0.6f, 2, 7) };
            for (int i = 0; i < 4; i++)
            {
                walls[i] = new GameObject("TestFence" + i);
                walls[i].transform.position = new Vector3(c.x, 1f, c.z) + offsets[i];
                NavMeshObstacle obstacle = walls[i].AddComponent<NavMeshObstacle>();
                obstacle.shape = NavMeshObstacleShape.Box;
                obstacle.size = sizes[i];
                obstacle.carving = true;
                obstacle.carveOnlyStationary = false;
                obstacle.carvingMoveThreshold = 0f;
            }
            try
            {
                float deadline = Time.realtimeSinceStartup + 10f;
                while (_walker.State == MoveState.Moving && Time.realtimeSinceStartup < deadline)
                {
                    yield return null;
                }
                Assert.AreEqual(MoveState.Failed, _walker.State, "given up");
                Assert.That(_walker.Failure, Is.EqualTo(MoveFailure.Blocked).Or.EqualTo(MoveFailure.Stuck), "with a reason");
                Assert.AreEqual(1, _failed, "reported once");
                Assert.AreEqual(_walker.Failure, _failure);
                Assert.Less(Flat(c, _walker.transform.position), 3f, "stayed inside the fence");
                Assert.AreEqual(0, _arrived);
            }
            finally
            {
                foreach (GameObject wall in walls)
                {
                    Object.Destroy(wall);
                }
            }
        }
    }
}
