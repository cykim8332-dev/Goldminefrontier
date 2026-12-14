using System;
using System.Collections.Generic;
using GoldMineFrontier.Core;
using GoldMineFrontier.Economy;
using UnityEngine;

namespace GoldMineFrontier.Construction
{
    /// <summary>
    /// Moving and demolishing buildings (STEP 096, developer decisions: only buildings built in the game, moving is free, demolishing pays
    /// back half the build cost). The only place a building is moved or demolished.
    /// Move: the placement check at the new spot with the building's own cells counted as free and no money rule
    /// (<see cref="CheckMove"/>) → free its old cells → new cell and facing on the list → take the new cells → move its object →
    /// one <see cref="BuildingMovedEvent"/>; if the object cannot be moved everything goes back where it was.
    /// Demolish: nothing stored in it → off the list → free its cells → pay back <see cref="RefundPercent"/>% once with a new
    /// transaction id (reason "build.demolish.refund") → take its object away → one <see cref="BuildingDemolishedEvent"/>; if the refund
    /// is refused the building is put back as it was. A second demolish of the same building finds nothing (no second refund), and a
    /// change started from inside another is refused (<see cref="BuildingChangeResult.Busy"/>).
    /// (건물 이동·철거: 시작 건물 제외, 이동 무료·철거 50% 환급, 실패하면 원래대로, 중복 환급 방지)
    /// </summary>
    public sealed class BuildingChanges
    {
        public const int RefundPercent = 50;
        public const string RefundReason = "build.demolish.refund";

        private const string LogCategory = "Construction";

        private readonly BuildingRegistry _buildings;
        private readonly BuildGrid _grid;
        private readonly Wallet _wallet;
        private readonly Func<GameId> _newTransactionId;
        private readonly Func<IReadOnlyList<Vector2Int>, bool> _isOccupied;
        private readonly Func<BuildingState, bool> _hasStock;
        private readonly Func<BuildingState, bool> _moveObject;
        private readonly Func<GameId, bool> _removeObject;
        private readonly EventBus _events;
        private bool _busy;

        /// <param name="isOccupied">Whether a miner or machine stands on the cells (null = nobody).</param>
        /// <param name="hasStock">Whether something is stored in the building (null = never).</param>
        /// <param name="moveObject">Puts the building's object where the list says; false when it could not.</param>
        /// <param name="removeObject">Takes the building's object away; false when there was none.</param>
        public BuildingChanges(BuildingRegistry buildings, BuildGrid grid, Wallet wallet, Func<GameId> newTransactionId,
            Func<IReadOnlyList<Vector2Int>, bool> isOccupied, Func<BuildingState, bool> hasStock,
            Func<BuildingState, bool> moveObject, Func<GameId, bool> removeObject, EventBus events)
        {
            _buildings = buildings ?? throw new ArgumentNullException(nameof(buildings));
            _grid = grid ?? throw new ArgumentNullException(nameof(grid));
            _wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));
            _newTransactionId = newTransactionId ?? throw new ArgumentNullException(nameof(newTransactionId));
            _isOccupied = isOccupied;
            _hasStock = hasStock;
            _moveObject = moveObject ?? throw new ArgumentNullException(nameof(moveObject));
            _removeObject = removeObject ?? throw new ArgumentNullException(nameof(removeObject));
            _events = events;
        }

        /// <summary>The money a demolish pays back: half the build cost (rounded down).</summary>
        public static long RefundOf(BuildingState building) => building != null ? building.Card.BuildCost * RefundPercent / 100 : 0;

        /// <summary>May this building be moved? Success, NotFound or StartingBuilding. Changes nothing.</summary>
        public BuildingChangeResult CanMove(GameId id)
        {
            if (!_buildings.TryGet(id, out _))
            {
                return BuildingChangeResult.NotFound;
            }
            return _buildings.IsStarting(id) ? BuildingChangeResult.StartingBuilding : BuildingChangeResult.Success;
        }

        /// <summary>May this building be demolished? As <see cref="CanMove"/>, and HasStock while something is stored in it. Changes nothing.</summary>
        public BuildingChangeResult CanDemolish(GameId id)
        {
            BuildingChangeResult can = CanMove(id);
            if (can != BuildingChangeResult.Success)
            {
                return can;
            }
            _buildings.TryGet(id, out BuildingState building);
            return _hasStock != null && _hasStock(building) ? BuildingChangeResult.HasStock : BuildingChangeResult.Success;
        }

        /// <summary>
        /// The placement check for moving a building to <paramref name="origin"/> facing <paramref name="rotation"/>: every rule of
        /// <see cref="PlacementRules.Check"/> with its own cells free, the other buildings' ways, and no money rule (moving is free).
        /// The grid is the same afterwards.
        /// </summary>
        public PlacementCheck CheckMove(GameId id, Vector2Int origin, BuildingRotation rotation)
        {
            if (!_buildings.TryGet(id, out BuildingState building))
            {
                return new PlacementCheck(PlacementResult.NotReady);
            }
            List<Vector2Int> own = OwnCells(building);
            _grid.Unmark(id, CellUse.Building);
            try
            {
                var others = new List<BuildingState>(_buildings.Count);
                foreach (BuildingState b in _buildings.Buildings)
                {
                    if (b != building)
                    {
                        others.Add(b);
                    }
                }
                return PlacementRules.Check(_grid, others, building.Card, origin, rotation, long.MaxValue, _isOccupied);
            }
            finally
            {
                _grid.Mark(own, CellUse.Building, id);
            }
        }

        /// <summary>Moves a building. Anything but Success leaves the list, the cells and the object as they were.</summary>
        public BuildingChangeResult TryMove(GameId id, Vector2Int origin, BuildingRotation rotation, out PlacementCheck check)
        {
            check = default;
            if (_busy)
            {
                GameLog.Warning(LogCategory, "Refused to move " + id + ": another change is still being processed.");
                return BuildingChangeResult.Busy;
            }
            _busy = true;
            try
            {
                return Move(id, origin, rotation, out check);
            }
            finally
            {
                _busy = false;
            }
        }

        /// <summary>Demolishes a building and pays back half its build cost. Anything but Success leaves everything as it was.</summary>
        public BuildingChangeResult TryDemolish(GameId id, out long refund)
        {
            refund = 0;
            if (_busy)
            {
                GameLog.Warning(LogCategory, "Refused to demolish " + id + ": another change is still being processed.");
                return BuildingChangeResult.Busy;
            }
            _busy = true;
            try
            {
                return Demolish(id, out refund);
            }
            finally
            {
                _busy = false;
            }
        }

        private BuildingChangeResult Move(GameId id, Vector2Int origin, BuildingRotation rotation, out PlacementCheck check)
        {
            check = default;
            BuildingChangeResult can = CanMove(id);
            if (can != BuildingChangeResult.Success)
            {
                return can;
            }
            check = CheckMove(id, origin, rotation);
            if (!check.IsOk)
            {
                return BuildingChangeResult.NotAllowed;
            }
            _buildings.TryGet(id, out BuildingState building);
            Vector2Int fromCell = building.Cell;
            BuildingRotation fromRotation = building.Rotation;
            _grid.Unmark(id, CellUse.Building);
            _buildings.TryMove(id, origin, rotation);
            _grid.Mark(OwnCells(building), CellUse.Building, id);
            if (!MoveObject(building))
            {
                _grid.Unmark(id, CellUse.Building);
                _buildings.TryMove(id, fromCell, fromRotation);
                _grid.Mark(OwnCells(building), CellUse.Building, id);
                MoveObject(building);
                GameLog.Error(LogCategory, "Could not move the object of " + building.Card.DisplayName + " " + id + "; it stays at " + fromCell + ".");
                return BuildingChangeResult.ObjectFailed;
            }
            GameLog.Info(LogCategory, "Moved " + building.Card.DisplayName + " (" + id + ") from " + fromCell + " to " + origin + ", "
                + BuildingFootprint.ToDegrees(rotation) + "°.");
            _events?.Publish(new BuildingMovedEvent(id, building.Card.DisplayName, fromCell, origin, rotation));
            return BuildingChangeResult.Success;
        }

        private BuildingChangeResult Demolish(GameId id, out long refund)
        {
            refund = 0;
            BuildingChangeResult can = CanDemolish(id);
            if (can != BuildingChangeResult.Success)
            {
                return can;
            }
            _buildings.TryGet(id, out BuildingState building);
            List<Vector2Int> cells = OwnCells(building);
            long amount = RefundOf(building);
            _buildings.TryRemove(id);
            _grid.Unmark(id, CellUse.Building);
            GameId transactionId = _newTransactionId();
            if (amount > 0)
            {
                MoneyResult paid = _wallet.TryAdd(transactionId, amount, RefundReason);
                if (paid != MoneyResult.Success)
                {
                    _buildings.TryAdd(id, building.Card, building.Cell, building.Rotation, building.StorageId, out _, building.UpgradeLevel);
                    _grid.Mark(cells, CellUse.Building, id);
                    GameLog.Warning(LogCategory, "Could not pay back $" + amount + " for " + building.Card.DisplayName + " " + id + ": " + paid
                        + "; it stays.");
                    return BuildingChangeResult.RefundFailed;
                }
            }
            bool removed;
            try
            {
                removed = _removeObject(id);
            }
            catch (Exception e)
            {
                GameLog.Error(LogCategory, "Taking away the object of " + building.Card.DisplayName + " threw: " + e.Message);
                removed = false;
            }
            if (!removed)
            {
                GameLog.Warning(LogCategory, "No object of " + building.Card.DisplayName + " " + id + " to take away.");
            }
            refund = amount;
            GameLog.Info(LogCategory, "Demolished " + building.Card.DisplayName + " (" + id + ") at " + building.Cell + ", paid back $" + amount
                + " (" + transactionId + "); " + _buildings.Count + " buildings.");
            _events?.Publish(new BuildingDemolishedEvent(id, building.Card.DefinitionId, building.Card.DisplayName, building.Cell, amount, transactionId));
            return BuildingChangeResult.Success;
        }

        private bool MoveObject(BuildingState building)
        {
            try
            {
                return _moveObject(building);
            }
            catch (Exception e)
            {
                GameLog.Error(LogCategory, "Moving the object of " + building.Card.DisplayName + " threw: " + e.Message);
                return false;
            }
        }

        private static List<Vector2Int> OwnCells(BuildingState b) => BuildGrid.FootprintCells(b.Cell, b.Card.FootprintCells, b.Rotation);
    }
}
