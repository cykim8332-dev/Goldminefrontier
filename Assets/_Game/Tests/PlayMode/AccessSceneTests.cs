using System.Collections;
using GoldMineFrontier.AI;
using GoldMineFrontier.Construction;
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
    /// STEP 095 in the real scene: a built building updates the walkable map (its ground can no longer be walked on) and its access
    /// point in front of the entrance can be reached; a miner walking across the spot takes a new way round and arrives, never
    /// walking through it; nobody can be built over ("someone is in the way"). (건설 후 지도 갱신·접근 지점 도달, 걷던 광부가 돌아서 도착, 사람 위 건설 금지)
    /// </summary>
    public class AccessSceneTests
    {
        private static readonly Vector2Int SouthWest = new Vector2Int(-13, -13);
        private NavMap _map;
        private CharacterMover _walker;
        private int _arrived;
        private int _failed;

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            yield return SceneManager.LoadSceneAsync("TestMine", LoadSceneMode.Single);
            yield return null;
            _map = NavMap.Current;
            Object.FindAnyObjectByType<MinerWorkController>().enabled = false; // only these tests steer the walker
            ResetGame();
            Assert.AreEqual(HireResult.Success, WorkerSystem.Current.Hiring.TryHire(WorkerSystem.Current.Market.Candidates[0].Id, out GameId worker));
            Assert.IsTrue(Object.FindAnyObjectByType<MinerSpawner>().TryGetMiner(worker, out MinerView miner));
            _walker = miner.Mover;
            yield return null;
            _arrived = 0;
            _failed = 0;
            _walker.Arrived += m => _arrived++;
            _walker.Failed += (m, f) => _failed++;
            GameTimeSystem.Current.SetSpeed(1f);
            GameTimeSystem.Current.Resume();
        }

        [TearDown]
        public void TearDown()
        {
            ResetGame();
            ConstructionSystem.Current?.Buildings?.ResetToNewGame();
            ConstructionSystem.Current?.RebuildGrid();
            GameTimeSystem.Current?.SetSpeed(1f);
            GameTimeSystem.Current?.Resume();
        }

        private static void ResetGame()
        {
            MiningSystem.Current?.Veins.ResetToNewGame();
            WorkerSystem.Current?.Roster.ResetToNewGame();
            WorkerSystem.Current?.Market.ResetToNewGame();
            WorkerSystem.Current?.Payroll.ResetToNewGame();
            EconomySystem.Current?.Wallet?.ResetToNewGame();
        }

        private static BuildingDefinition Plant => ConstructionSystem.Current.Cards["building.gold_plant_basic"];

        // The plant's ground at SouthWest in metres: x/z low and high.
        private static Rect PlantGround()
        {
            Vector2Int size = BuildingFootprint.Size(Plant.FootprintCells, BuildingRotation.Deg0);
            return new Rect(WorldScale.CellsToMeters(SouthWest.x), WorldScale.CellsToMeters(SouthWest.y),
                WorldScale.CellsToMeters(size.x), WorldScale.CellsToMeters(size.y));
        }

        private IEnumerator WaitForMapUpdate(int before)
        {
            for (int i = 0; i < 300 && _map.UpdateCount <= before; i++)
            {
                yield return null;
            }
            Assert.Greater(_map.UpdateCount, before, "the walkable map was updated after building");
            Assert.IsFalse(_map.IsUpdating);
        }

        // In front of the ore storage, on the road: walkable and far from the south-west spot.
        private static Vector3 AwayPoint()
        {
            foreach (BuildingState b in ConstructionSystem.Current.Buildings.Buildings)
            {
                if (b.Card.DefinitionId == "building.ore_storage_basic")
                {
                    return ConstructionSystem.AccessPointOf(b);
                }
            }
            Assert.Fail("no ore storage");
            return default;
        }

        private void Place(Vector3 position)
        {
            Assert.IsTrue(_walker.Agent.Warp(position));
            _walker.Stop();
            Physics.SyncTransforms();
        }

        [UnityTest]
        public IEnumerator Building_UpdatesTheMap_AndItsAccessPointCanBeReached()
        {
            Place(AwayPoint()); // well away from the spot
            Rect ground = PlantGround();
            var middle = new Vector3(ground.center.x, 0f, ground.center.y);
            Assert.IsTrue(_map.TrySnap(middle, out _), "free ground before building");

            int before = _map.UpdateCount;
            Assert.AreEqual(BuildResult.Success, ConstructionSystem.Current.TryBuild(Plant, SouthWest, BuildingRotation.Deg0, out GameId id, out PlacementCheck check), check.ToString());
            yield return WaitForMapUpdate(before);

            Assert.IsFalse(_map.TrySnap(middle, out _), "the building's ground can no longer be walked on");
            Assert.IsTrue(ConstructionSystem.Current.Buildings.TryGet(id, out BuildingState plant));
            Vector3 access = ConstructionSystem.AccessPointOf(plant);
            Assert.IsTrue(_map.TrySnap(access, out _), "the access point in front of the entrance is walkable");
            BuildingState storage = null;
            foreach (BuildingState b in ConstructionSystem.Current.Buildings.Buildings)
            {
                if (b.Card.DefinitionId == "building.ore_storage_basic")
                {
                    storage = b;
                }
            }
            Assert.IsNotNull(storage);
            Assert.IsTrue(_map.HasFullPath(ConstructionSystem.AccessPointOf(storage), access), "a way from the ore storage to the new plant");
            Assert.IsEmpty(ConstructionSystem.Current.FindCutOff(), "every building reaches the road");
            Assert.AreEqual(MoveFailure.None, _walker.MoveTo(access));
            GameTimeSystem.Current.SetSpeed(3f);
            for (int i = 0; i < 1200 && _arrived == 0 && _failed == 0; i++)
            {
                yield return null;
            }
            Assert.AreEqual(1, _arrived, "the miner reaches the new plant");
        }

        [UnityTest]
        public IEnumerator WalkerAcrossTheSpot_TakesANewWay_AndArrives()
        {
            Rect ground = PlantGround();
            var from = new Vector3(ground.xMax + 2f, 0f, ground.center.y);
            var to = new Vector3(ground.xMin - 1.5f, 0f, ground.center.y);
            Place(from);
            Assert.AreEqual(MoveFailure.None, _walker.MoveTo(to), "straight across the free ground");
            yield return null;

            int before = _map.UpdateCount;
            Assert.AreEqual(BuildResult.Success, ConstructionSystem.Current.TryBuild(Plant, SouthWest, BuildingRotation.Deg0, out _, out PlacementCheck check), check.ToString());
            yield return WaitForMapUpdate(before);
            Assert.GreaterOrEqual(_walker.Repaths, 1, "the walker looked for a new way");

            GameTimeSystem.Current.SetSpeed(3f);
            Rect inside = new Rect(ground.xMin + 0.3f, ground.yMin + 0.3f, ground.width - 0.6f, ground.height - 0.6f);
            for (int i = 0; i < 1500 && _arrived == 0 && _failed == 0; i++)
            {
                Vector3 p = _walker.transform.position;
                Assert.IsFalse(inside.Contains(new Vector2(p.x, p.z)), "never walks through the new building, at " + p);
                yield return null;
            }
            Assert.AreEqual(0, _failed, "not given up");
            Assert.AreEqual(1, _arrived, "arrives round the building");
        }

        [UnityTest]
        public IEnumerator NobodyCanBeBuiltOver()
        {
            Rect ground = PlantGround();
            Place(new Vector3(ground.center.x, 0f, ground.center.y));
            yield return null;
            ConstructionSystem construction = ConstructionSystem.Current;
            long money = EconomySystem.Current.Wallet.Balance;
            int count = construction.Buildings.Count;

            PlacementCheck check = construction.CheckPlacement(Plant, SouthWest, BuildingRotation.Deg0);
            Assert.AreEqual(PlacementResult.Occupied, check.Result, check.ToString());
            Assert.AreEqual(BuildResult.NotAllowed, construction.TryBuild(Plant, SouthWest, BuildingRotation.Deg0, out _, out _));
            Assert.AreEqual(money, EconomySystem.Current.Wallet.Balance);
            Assert.AreEqual(count, construction.Buildings.Count);

            BuildPreviewController preview = Object.FindAnyObjectByType<BuildPreviewController>();
            Assert.IsTrue(preview.Begin(Plant));
            preview.MoveCenterTo(new Vector3(ground.center.x, 0f, ground.center.y));
            Assert.IsFalse(preview.Preview.CanPlace);
            StringAssert.EndsWith("someone is in the way", preview.StatusText.text);
            Assert.IsFalse(preview.BuildButton.interactable);

            Place(AwayPoint()); // walks off
            yield return new WaitForSecondsRealtime(BuildPreviewController.RecheckSeconds + 0.1f);
            yield return null;
            Assert.IsTrue(preview.Preview.CanPlace, "checked again by itself: free now — " + preview.Preview);
            preview.Cancel();
        }
    }
}
