using System;
using System.Collections.Generic;
using GoldMineFrontier.Core;
using GoldMineFrontier.Data;
using GoldMineFrontier.Economy;
using UnityEngine;

namespace GoldMineFrontier.Construction
{
    /// <summary>
    /// Building a building (STEP 094, developer decisions: finished at once, exists and is listed — work, storage and roads follow in
    /// STEP 095–097). The only place a building is built. Order: the placement check once more (<see cref="ConstructionSystem.CheckPlacement"/>)
    /// → pay the build cost once with a new transaction id (reason "build.building") → put it on the building list with a new id
    /// → make its object in the mine → mark its cells as Building → one <see cref="BuildingBuiltEvent"/>. A refused build changes nothing;
    /// if listing or making the object fails after paying, what was done is undone and the same amount is paid back
    /// (reason "build.building.refund"). A build started from inside another build is refused (<see cref="BuildResult.Busy"/>), and the
    /// built cells are taken, so the same spot cannot be built twice.
    /// (건설 거래: 재검사 → 한 번 지불 → 목록 등록 → 건물 생성 → 칸 차지 → 알림. 실패하면 그대로, 중간 실패는 되돌리고 환불, 중복 방지)
    /// </summary>
    public sealed class BuildingConstruction
    {
        public const string PaymentReason = "build.building";
        public const string RefundReason = "build.building.refund";

        private const string LogCategory = "Construction";

        private readonly BuildPreview.Checker _check;
        private readonly Wallet _wallet;
        private readonly BuildingRegistry _buildings;
        private readonly BuildGrid _grid;
        private readonly Func<GameId> _newTransactionId;
        private readonly Func<GameId> _newBuildingId;
        private readonly Func<BuildingState, bool> _spawn;
        private readonly EventBus _events;
        private bool _busy;

        /// <param name="spawn">Makes the object of a listed building in the mine; false when it could not.</param>
        public BuildingConstruction(BuildPreview.Checker check, Wallet wallet, BuildingRegistry buildings, BuildGrid grid,
            Func<GameId> newTransactionId, Func<GameId> newBuildingId, Func<BuildingState, bool> spawn, EventBus events)
        {
            _check = check ?? throw new ArgumentNullException(nameof(check));
            _wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));
            _buildings = buildings ?? throw new ArgumentNullException(nameof(buildings));
            _grid = grid ?? throw new ArgumentNullException(nameof(grid));
            _newTransactionId = newTransactionId ?? throw new ArgumentNullException(nameof(newTransactionId));
            _newBuildingId = newBuildingId ?? throw new ArgumentNullException(nameof(newBuildingId));
            _spawn = spawn ?? throw new ArgumentNullException(nameof(spawn));
            _events = events;
        }

        /// <summary>Builds <paramref name="card"/> with its lower-left cell at <paramref name="origin"/>. Anything but Success leaves money, list and cells as they were.</summary>
        public BuildResult TryBuild(BuildingDefinition card, Vector2Int origin, BuildingRotation rotation, out GameId buildingId, out PlacementCheck check)
        {
            buildingId = GameId.None;
            check = default;
            if (_busy)
            {
                GameLog.Warning(LogCategory, "Refused to build " + (card != null ? card.DisplayName : "nothing") + ": another build is still being processed.");
                return BuildResult.Busy;
            }
            _busy = true;
            try
            {
                return Build(card, origin, rotation, out buildingId, out check);
            }
            finally
            {
                _busy = false;
            }
        }

        private BuildResult Build(BuildingDefinition card, Vector2Int origin, BuildingRotation rotation, out GameId buildingId, out PlacementCheck check)
        {
            buildingId = GameId.None;
            check = _check(card, origin, rotation);
            if (!check.IsOk)
            {
                return check.Result == PlacementResult.NotReady ? BuildResult.NotReady : BuildResult.NotAllowed;
            }
            GameId transactionId = _newTransactionId();
            MoneyResult paid = _wallet.TrySpend(transactionId, card.BuildCost, PaymentReason);
            if (paid != MoneyResult.Success)
            {
                GameLog.Warning(LogCategory, "Could not pay $" + card.BuildCost + " for " + card.DisplayName + ": " + paid + ".");
                return BuildResult.PaymentFailed;
            }
            GameId id = _newBuildingId();
            BuildingResult added = _buildings.TryAdd(id, card, origin, rotation, GameId.None, out BuildingState building);
            if (added != BuildingResult.Success)
            {
                MoneyResult refund = _wallet.TryAdd(_newTransactionId(), card.BuildCost, RefundReason);
                GameLog.Error(LogCategory, "Paid for " + card.DisplayName + " but could not list it (" + added + "); refund " + refund + ".");
                return BuildResult.RegisterFailed;
            }
            bool spawned;
            try
            {
                spawned = _spawn(building);
            }
            catch (Exception e)
            {
                GameLog.Error(LogCategory, "Making the object of " + card.DisplayName + " threw: " + e.Message);
                spawned = false;
            }
            if (!spawned)
            {
                _buildings.TryRemove(id);
                MoneyResult refund = _wallet.TryAdd(_newTransactionId(), card.BuildCost, RefundReason);
                GameLog.Error(LogCategory, "Paid for " + card.DisplayName + " but could not make its object; taken off the list, refund " + refund + ".");
                return BuildResult.SpawnFailed;
            }
            List<Vector2Int> cells = BuildGrid.FootprintCells(origin, card.FootprintCells, rotation);
            _grid.Mark(cells, CellUse.Building, id);
            buildingId = id;
            GameLog.Info(LogCategory, "Built " + card.DisplayName + " (" + id + ") at " + origin + ", " + BuildingFootprint.ToDegrees(rotation)
                + "°, for $" + card.BuildCost + " (" + transactionId + "); " + _buildings.Count + " buildings.");
            _events?.Publish(new BuildingBuiltEvent(id, card.DefinitionId, card.DisplayName, origin, rotation, card.BuildCost, transactionId));
            return BuildResult.Success;
        }
    }
}
