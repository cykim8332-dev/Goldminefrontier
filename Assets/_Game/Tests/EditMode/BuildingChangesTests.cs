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
    /// STEP 096: moving and demolishing. Only buildings built in the game; demolishing pays back half once, frees the cells and tells
    /// once; moving frees the old cells and takes the new ones (its own cells count as free); anything refused or failing leaves the
    /// list, the cells and the money as they were. (건물 이동·철거: 시작 건물 제외, 50% 한 번 환급, 실패하면 원래대로)
    /// </summary>
    public class BuildingChangesTests
    {
        private static readonly Vector2Int Built = new Vector2Int(0, 2);
        private static readonly Vector2Int Starting = new Vector2Int(4, 2);

        private readonly List<Object> _made = new List<Object>();
        private readonly List<BuildingMovedEvent> _moved = new List<BuildingMovedEvent>();
        private readonly List<BuildingDemolishedEvent> _demolished = new List<BuildingDemolishedEvent>();
        private EventBus _bus;
        private Wallet _wallet;
        private BuildingRegistry _buildings;
        private BuildGrid _grid;
        private BuildingDefinition _card;
        private GameId _startingId;
        private GameId _builtId;
        private int _nextTransaction;
        private int _objectMoves;
        private int _objectRemoves;
        private bool _objectWorks;
        private bool _hasStock;
        private System.Action _duringRemove;

        [SetUp]
        public void SetUp()
        {
            _card = Card(1000);
            _bus = new EventBus();
            _moved.Clear();
            _demolished.Clear();
            _bus.Subscribe<BuildingMovedEvent>(e => _moved.Add(e));
            _bus.Subscribe<BuildingDemolishedEvent>(e => _demolished.Add(e));
            _wallet = new Wallet(_bus, 2500, Money.MaxAmount);
            _buildings = new BuildingRegistry(id => id == _card.DefinitionId ? _card : null);
            _grid = BuildGrid.Centered(60f);
            var road = new List<Vector2Int>();
            for (int x = -15; x <= 14; x++)
            {
                road.Add(new Vector2Int(x, 0));
            }
            _grid.Mark(road, CellUse.Road, GameId.None);
            _startingId = new GameId(EntityKind.Building, 1);
            _builtId = new GameId(EntityKind.Building, 2);
            Add(_startingId, Starting);
            _buildings.RememberAsNewGame(); // the mine starts with this one
            Add(_builtId, Built);
            _nextTransaction = 0;
            _objectMoves = 0;
            _objectRemoves = 0;
            _objectWorks = true;
            _hasStock = false;
            _duringRemove = null;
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

        private BuildingChanges Changes(Wallet wallet = null) => new BuildingChanges(_buildings, _grid, wallet ?? _wallet,
            () => new GameId(EntityKind.Transaction, ++_nextTransaction), null, b => _hasStock,
            b =>
            {
                _objectMoves++;
                return _objectWorks;
            },
            id =>
            {
                _objectRemoves++;
                _duringRemove?.Invoke();
                return true;
            },
            _bus);

        private void Add(GameId id, Vector2Int cell)
        {
            Assert.AreEqual(BuildingResult.Success, _buildings.TryAdd(id, _card, cell, BuildingRotation.Deg0, GameId.None, out _));
            _grid.Mark(BuildGrid.FootprintCells(cell, _card.FootprintCells, BuildingRotation.Deg0), CellUse.Building, id);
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

        [Test]
        public void Demolish_PaysBackHalfOnce_FreesTheCells_AndTellsOnce()
        {
            BuildingChanges changes = Changes();
            int free = _grid.CountOf(CellUse.Free);
            Assert.AreEqual(500, BuildingChanges.RefundOf(_buildings.Buildings[1]));
            Assert.AreEqual(BuildingChangeResult.Success, changes.TryDemolish(_builtId, out long refund));
            Assert.AreEqual(500, refund);
            Assert.AreEqual(3000, _wallet.Balance, "half of $1,000 back");
            Assert.AreEqual(1, _buildings.Count);
            Assert.IsFalse(_buildings.TryGet(_builtId, out _));
            Assert.AreEqual(free + 4, _grid.CountOf(CellUse.Free));
            Assert.AreEqual(0, _grid.CountOwnedBy(_builtId));
            Assert.AreEqual(1, _objectRemoves);
            Assert.AreEqual(1, _demolished.Count);
            Assert.AreEqual(500, _demolished[0].Refund);
            Assert.IsTrue(_demolished[0].TransactionId.IsValid);

            Assert.AreEqual(BuildingChangeResult.NotFound, changes.TryDemolish(_builtId, out refund), "a second tap finds nothing");
            Assert.AreEqual(0, refund);
            Assert.AreEqual(3000, _wallet.Balance, "no second refund");
            Assert.AreEqual(1, _demolished.Count);
        }

        [Test]
        public void StartingBuildings_CannotBeMovedOrDemolished()
        {
            BuildingChanges changes = Changes();
            Assert.IsTrue(_buildings.IsStarting(_startingId));
            Assert.IsFalse(_buildings.IsStarting(_builtId));
            Assert.AreEqual(BuildingChangeResult.StartingBuilding, changes.CanMove(_startingId));
            Assert.AreEqual(BuildingChangeResult.StartingBuilding, changes.TryDemolish(_startingId, out _));
            Assert.AreEqual(BuildingChangeResult.StartingBuilding, changes.TryMove(_startingId, new Vector2Int(-6, 2), BuildingRotation.Deg0, out _));
            Assert.AreEqual(2, _buildings.Count);
            Assert.AreEqual(Starting, _buildings.Buildings[0].Cell);
            Assert.AreEqual(2500, _wallet.Balance);
            Assert.AreEqual(0, _objectMoves + _objectRemoves);
        }

        [Test]
        public void SomethingStored_RefusesDemolishing()
        {
            _hasStock = true;
            BuildingChanges changes = Changes();
            Assert.AreEqual(BuildingChangeResult.HasStock, changes.TryDemolish(_builtId, out _));
            Assert.AreEqual(2, _buildings.Count);
            Assert.AreEqual(4, _grid.CountOwnedBy(_builtId));
            Assert.AreEqual(2500, _wallet.Balance);
            Assert.AreEqual(BuildingChangeResult.Success, changes.CanMove(_builtId), "it may still be moved");
        }

        [Test]
        public void Move_FreesTheOldCells_TakesTheNewOnes_ForFree_AndTellsOnce()
        {
            BuildingChanges changes = Changes();
            var to = new Vector2Int(-6, 2);
            Assert.AreEqual(BuildingChangeResult.Success, changes.TryMove(_builtId, to, BuildingRotation.Deg0, out PlacementCheck check), check.ToString());
            Assert.IsTrue(_buildings.TryGet(_builtId, out BuildingState b));
            Assert.AreEqual(to, b.Cell);
            Assert.IsTrue(_grid.Get(Built).IsFree, "the old cells are free");
            Assert.AreEqual(_builtId, _grid.Get(to).Owner);
            Assert.AreEqual(4, _grid.CountOwnedBy(_builtId));
            Assert.AreEqual(2500, _wallet.Balance, "moving is free");
            Assert.AreEqual(1, _objectMoves);
            Assert.AreEqual(1, _moved.Count);
            Assert.AreEqual(Built, _moved[0].FromCell);
            Assert.AreEqual(to, _moved[0].ToCell);
        }

        [Test]
        public void Move_OneCellOverItsOwnCells_IsAllowed_AndNeedsNoMoney()
        {
            var poor = new Wallet(_bus, 0, Money.MaxAmount);
            BuildingChanges changes = Changes(poor);
            var to = Built + Vector2Int.left;
            Assert.IsTrue(changes.CheckMove(_builtId, to, BuildingRotation.Deg0).IsOk, "its own cells count as free, no money rule");
            Assert.AreEqual(4, _grid.CountOwnedBy(_builtId), "checking changes nothing");
            Assert.AreEqual(BuildingChangeResult.Success, changes.TryMove(_builtId, to, BuildingRotation.Deg0, out _));
            Assert.AreEqual(4, _grid.CountOwnedBy(_builtId));
            Assert.AreEqual(_builtId, _grid.Get(to).Owner);
        }

        [Test]
        public void Move_OntoTheRoadOrAnotherBuilding_ChangesNothing()
        {
            BuildingChanges changes = Changes();
            int free = _grid.CountOf(CellUse.Free);
            Assert.AreEqual(BuildingChangeResult.NotAllowed, changes.TryMove(_builtId, new Vector2Int(0, -1), BuildingRotation.Deg0, out PlacementCheck road));
            Assert.AreEqual(PlacementResult.Blocked, road.Result);
            Assert.AreEqual(BuildingChangeResult.NotAllowed, changes.TryMove(_builtId, Starting, BuildingRotation.Deg0, out PlacementCheck other));
            Assert.AreEqual(CellUse.Building, other.Blocker.Use);
            Assert.AreEqual(Built, _buildings.Buildings[1].Cell);
            Assert.AreEqual(free, _grid.CountOf(CellUse.Free));
            Assert.AreEqual(4, _grid.CountOwnedBy(_builtId));
            Assert.AreEqual(0, _objectMoves);
            Assert.AreEqual(0, _moved.Count);
        }

        [Test]
        public void Move_WhenTheObjectCannotMove_PutsEverythingBack()
        {
            _objectWorks = false;
            BuildingChanges changes = Changes();
            LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("Could not move the object"));
            Assert.AreEqual(BuildingChangeResult.ObjectFailed, changes.TryMove(_builtId, new Vector2Int(-6, 2), BuildingRotation.Deg0, out _));
            Assert.AreEqual(Built, _buildings.Buildings[1].Cell);
            Assert.AreEqual(_builtId, _grid.Get(Built).Owner);
            Assert.AreEqual(4, _grid.CountOwnedBy(_builtId));
            Assert.AreEqual(0, _moved.Count);
        }

        [Test]
        public void Demolish_WhenTheRefundIsRefused_PutsTheBuildingBack()
        {
            var full = new Wallet(_bus, Money.MaxAmount, Money.MaxAmount);
            BuildingChanges changes = Changes(full);
            LogAssert.ignoreFailingMessages = true; // the wallet may report the refused refund
            Assert.AreEqual(BuildingChangeResult.RefundFailed, changes.TryDemolish(_builtId, out long refund));
            LogAssert.ignoreFailingMessages = false;
            Assert.AreEqual(0, refund);
            Assert.AreEqual(2, _buildings.Count);
            Assert.IsTrue(_buildings.TryGet(_builtId, out BuildingState b));
            Assert.AreEqual(Built, b.Cell);
            Assert.AreEqual(4, _grid.CountOwnedBy(_builtId));
            Assert.AreEqual(0, _objectRemoves);
            Assert.AreEqual(0, _demolished.Count);
        }

        [Test]
        public void ASecondChangeFromInsideTheFirst_IsRefused()
        {
            BuildingChanges changes = Changes();
            BuildingChangeResult inner = BuildingChangeResult.NotReady;
            _duringRemove = () => inner = changes.TryDemolish(_builtId, out _);
            Assert.AreEqual(BuildingChangeResult.Success, changes.TryDemolish(_builtId, out _));
            Assert.AreEqual(BuildingChangeResult.Busy, inner);
            Assert.AreEqual(3000, _wallet.Balance, "paid back once");
        }

        [Test]
        public void Texts()
        {
            Assert.AreEqual("Demolish +$2,000", BuildFormat.DemolishButtonText(2000));
            Assert.AreEqual("Demolish Basic Gold Plant? +$2,000 back", BuildFormat.ConfirmDemolishText("Basic Gold Plant", 2000));
            Assert.AreEqual("starting buildings can't be moved", BuildFormat.ChangeText(BuildingChangeResult.StartingBuilding, BuildingChangeResult.StartingBuilding));
            Assert.AreEqual("can be moved or demolished", BuildFormat.ChangeText(BuildingChangeResult.Success, BuildingChangeResult.Success));
            Assert.AreEqual("empty it first", BuildFormat.ChangeText(BuildingChangeResult.Success, BuildingChangeResult.HasStock));
            Assert.AreEqual("Move here", BuildFormat.MoveButtonText);
        }
    }
}
