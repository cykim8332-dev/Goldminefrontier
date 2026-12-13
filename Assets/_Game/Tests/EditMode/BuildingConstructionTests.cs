using System.Collections.Generic;
using GoldMineFrontier.Construction;
using GoldMineFrontier.Core;
using GoldMineFrontier.Data;
using GoldMineFrontier.Economy;
using GoldMineFrontier.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace GoldMineFrontier.Tests.EditMode
{
    /// <summary>
    /// STEP 094: building is one transaction — the check again, pay once, list, make the object, take the cells, one event — and a
    /// failure anywhere leaves money, list and cells as they were (refund after paying). The same spot cannot be built twice, and a
    /// second build from inside the first is refused. (건설 거래: 성공은 돈·목록·칸이 함께, 실패는 모두 그대로, 중복 방지)
    /// </summary>
    public class BuildingConstructionTests
    {
        private readonly List<Object> _made = new List<Object>();
        private EventBus _bus;
        private Wallet _wallet;
        private BuildingRegistry _buildings;
        private BuildGrid _grid;
        private BuildingConstruction _construction;
        private BuildingDefinition _card;
        private int _nextTransaction;
        private int _nextBuilding;
        private int _spawned;
        private bool _spawnWorks;
        private System.Action _duringSpawn;
        private readonly List<BuildingBuiltEvent> _built = new List<BuildingBuiltEvent>();

        [SetUp]
        public void SetUp()
        {
            _card = Card(1000);
            _bus = new EventBus();
            _bus.Subscribe<BuildingBuiltEvent>(e => _built.Add(e));
            _wallet = new Wallet(_bus, 2500, Money.MaxAmount);
            _buildings = new BuildingRegistry(id => id == _card.DefinitionId ? _card : null);
            _grid = BuildGrid.Centered(60f);
            var road = new List<Vector2Int>();
            for (int x = -15; x <= 14; x++)
            {
                road.Add(new Vector2Int(x, 0));
            }
            _grid.Mark(road, CellUse.Road, GameId.None);
            _nextTransaction = 0;
            _nextBuilding = 0;
            _spawned = 0;
            _spawnWorks = true;
            _duringSpawn = null;
            _built.Clear();
            _construction = new BuildingConstruction(
                (card, origin, rotation) => PlacementRules.Check(_grid, _buildings.Buildings, card, origin, rotation, _wallet.Balance),
                _wallet, _buildings, _grid,
                () => new GameId(EntityKind.Transaction, ++_nextTransaction),
                () => new GameId(EntityKind.Building, ++_nextBuilding),
                building =>
                {
                    _spawned++;
                    _duringSpawn?.Invoke();
                    return _spawnWorks;
                },
                _bus);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (Object o in _made)
            {
                Object.DestroyImmediate(o);
            }
            _made.Clear();
        }

        private BuildingDefinition Card(long cost)
        {
            var card = ScriptableObject.CreateInstance<BuildingDefinition>();
            _made.Add(card);
            var so = new SerializedObject(card);
            so.FindProperty("_definitionId").stringValue = "building.test";
            so.FindProperty("_displayName").stringValue = "Test Post";
            so.FindProperty("_category").intValue = (int)BuildingCategory.GuardPost;
            so.FindProperty("_footprintCells").vector2IntValue = new Vector2Int(2, 2);
            so.FindProperty("_entranceCell").vector2IntValue = new Vector2Int(1, -1);
            so.FindProperty("_buildCost").longValue = cost;
            so.ApplyModifiedPropertiesWithoutUndo();
            return card;
        }

        private static readonly Vector2Int Spot = new Vector2Int(0, 2);

        [Test]
        public void Build_PaysOnce_Lists_Makes_TakesTheCells_AndTellsOnce()
        {
            int free = _grid.CountOf(CellUse.Free);
            BuildResult result = _construction.TryBuild(_card, Spot, BuildingRotation.Deg0, out GameId id, out PlacementCheck check);
            Assert.AreEqual(BuildResult.Success, result, check.ToString());
            Assert.AreEqual(1500, _wallet.Balance, "the build cost is taken once");
            Assert.AreEqual(1, _buildings.Count);
            Assert.IsTrue(_buildings.TryGet(id, out BuildingState b));
            Assert.AreEqual(Spot, b.Cell);
            Assert.AreEqual(1, _spawned, "the object is made once");
            Assert.AreEqual(free - 4, _grid.CountOf(CellUse.Free));
            Assert.AreEqual(4, _grid.CountOwnedBy(id), "its 4 cells are marked with its id");
            Assert.AreEqual(CellUse.Building, _grid.Get(Spot).Use);
            Assert.AreEqual(1, _built.Count);
            Assert.AreEqual(id, _built[0].BuildingId);
            Assert.AreEqual(1000, _built[0].Cost);
            Assert.IsTrue(_built[0].TransactionId.IsValid);
        }

        [Test]
        public void RefusedByTheCheck_ChangesNothing()
        {
            var poor = new Wallet(_bus, 999, Money.MaxAmount);
            var construction = new BuildingConstruction(
                (card, origin, rotation) => PlacementRules.Check(_grid, _buildings.Buildings, card, origin, rotation, poor.Balance),
                poor, _buildings, _grid, () => new GameId(EntityKind.Transaction, ++_nextTransaction),
                () => new GameId(EntityKind.Building, ++_nextBuilding), _ => { _spawned++; return true; }, _bus);
            int free = _grid.CountOf(CellUse.Free);
            Assert.AreEqual(BuildResult.NotAllowed, construction.TryBuild(_card, Spot, BuildingRotation.Deg0, out GameId id, out PlacementCheck check));
            Assert.AreEqual(PlacementResult.NotEnoughMoney, check.Result);
            Assert.AreEqual(1, check.Shortfall);
            Assert.AreEqual(BuildResult.NotAllowed, construction.TryBuild(_card, new Vector2Int(0, -1), BuildingRotation.Deg0, out _, out check),
                "on the road");
            Assert.AreEqual(PlacementResult.Blocked, check.Result);
            Assert.IsFalse(id.IsValid);
            Assert.AreEqual(999, poor.Balance);
            Assert.AreEqual(0, _buildings.Count);
            Assert.AreEqual(0, _spawned);
            Assert.AreEqual(free, _grid.CountOf(CellUse.Free));
            Assert.AreEqual(0, _built.Count);
        }

        [Test]
        public void ObjectCannotBeMade_EverythingIsUndone_AndTheMoneyComesBack()
        {
            _spawnWorks = false;
            int free = _grid.CountOf(CellUse.Free);
            LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("could not make its object"));
            Assert.AreEqual(BuildResult.SpawnFailed, _construction.TryBuild(_card, Spot, BuildingRotation.Deg0, out GameId id, out _));
            Assert.IsFalse(id.IsValid);
            Assert.AreEqual(2500, _wallet.Balance, "paid back the same amount");
            Assert.AreEqual(0, _buildings.Count, "taken off the list");
            Assert.AreEqual(free, _grid.CountOf(CellUse.Free), "no cell taken");
            Assert.AreEqual(0, _built.Count);

            _spawnWorks = true;
            Assert.AreEqual(BuildResult.Success, _construction.TryBuild(_card, Spot, BuildingRotation.Deg0, out _, out _), "the spot is still free");
        }

        [Test]
        public void ListRefusesIt_TheMoneyComesBack()
        {
            Assert.AreEqual(BuildingResult.Success,
                _buildings.TryAdd(new GameId(EntityKind.Building, 1), _card, new Vector2Int(-12, 8), BuildingRotation.Deg0, GameId.None, out _));
            _grid.Mark(BuildGrid.FootprintCells(new Vector2Int(-12, 8), _card.FootprintCells, BuildingRotation.Deg0), CellUse.Building,
                new GameId(EntityKind.Building, 1));
            // The next id is already used (a broken id source): the list refuses after paying.
            LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("could not list it"));
            Assert.AreEqual(BuildResult.RegisterFailed, _construction.TryBuild(_card, Spot, BuildingRotation.Deg0, out _, out _));
            Assert.AreEqual(2500, _wallet.Balance);
            Assert.AreEqual(1, _buildings.Count);
            Assert.AreEqual(0, _spawned);
            Assert.AreEqual(0, _built.Count);
        }

        [Test]
        public void SameSpotTwice_AndABuildFromInsideABuild_OnlyOneIsBuilt()
        {
            BuildResult inner = BuildResult.Success;
            _duringSpawn = () => inner = _construction.TryBuild(_card, new Vector2Int(6, 2), BuildingRotation.Deg0, out _, out _);
            Assert.AreEqual(BuildResult.Success, _construction.TryBuild(_card, Spot, BuildingRotation.Deg0, out _, out _));
            Assert.AreEqual(BuildResult.Busy, inner, "a second press while the first is being processed");
            _duringSpawn = null;

            Assert.AreEqual(BuildResult.NotAllowed, _construction.TryBuild(_card, Spot, BuildingRotation.Deg0, out _, out PlacementCheck again));
            Assert.AreEqual(PlacementResult.Blocked, again.Result, "the built cells are taken");
            Assert.AreEqual(1, _buildings.Count);
            Assert.AreEqual(1500, _wallet.Balance);
            Assert.AreEqual(1, _built.Count);
        }

        [Test]
        public void Texts_BuildButton_AndNotice()
        {
            Assert.AreEqual("Build $1,000", BuildFormat.BuildButtonText(_card));
            Assert.AreEqual("Build", BuildFormat.BuildButtonText(null));
            var e = new BuildingBuiltEvent(new GameId(EntityKind.Building, 7), "building.test", "Basic Gold Plant", Spot, BuildingRotation.Deg0,
                4000, new GameId(EntityKind.Transaction, 3));
            Assert.AreEqual("Built Basic Gold Plant (-$4,000)", BuildFormat.BuiltText(e));
        }
    }
}
