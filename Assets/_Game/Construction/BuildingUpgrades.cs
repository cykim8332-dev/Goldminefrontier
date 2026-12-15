using System;
using GoldMineFrontier.Core;
using GoldMineFrontier.Data;
using GoldMineFrontier.Economy;

namespace GoldMineFrontier.Construction
{
    /// <summary>
    /// Upgrading buildings (STEP 097, developer decisions: 3 levels, the next level costs the build cost × the level, finished at once;
    /// storages hold 50% more and the crusher and gold plant work 25% faster per level, and the daily cost grows 25% per level — the
    /// values live on the cards). The only place a building is upgraded. Order: may it be upgraded (on the list, a working building,
    /// a next level with values, enough money) → pay once with a new transaction id (reason "build.upgrade") → one level up on the
    /// list → apply the level's effect (given by the construction system: storage capacity, work speed) → one
    /// <see cref="BuildingUpgradedEvent"/>. If the effect cannot be applied the level goes back, the old effect is applied again and
    /// the money is paid back ("build.upgrade.refund"). Buildings built in the game do not work yet (KI-030) and are refused.
    /// (건물 업그레이드: 확인 → 한 번 지불 → 단계 올림 → 효과 적용 → 알림, 실패하면 되돌리고 환불)
    /// </summary>
    public sealed class BuildingUpgrades
    {
        public const string PaymentReason = "build.upgrade";
        public const string RefundReason = "build.upgrade.refund";

        private const string LogCategory = "Construction";

        private readonly BuildingRegistry _buildings;
        private readonly Wallet _wallet;
        private readonly Func<GameId> _newTransactionId;
        private readonly Func<BuildingState, bool> _apply;
        private readonly EventBus _events;
        private bool _busy;

        /// <param name="apply">Applies a building's current level (capacity, speed); false when it could not.</param>
        public BuildingUpgrades(BuildingRegistry buildings, Wallet wallet, Func<GameId> newTransactionId, Func<BuildingState, bool> apply,
            EventBus events)
        {
            _buildings = buildings ?? throw new ArgumentNullException(nameof(buildings));
            _wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));
            _newTransactionId = newTransactionId ?? throw new ArgumentNullException(nameof(newTransactionId));
            _apply = apply ?? throw new ArgumentNullException(nameof(apply));
            _events = events;
        }

        /// <summary>The price of the next level, or 0 when there is none.</summary>
        public static long NextCost(BuildingState building)
        {
            BuildingUpgradeLevel next = building != null ? building.Card.UpgradeAt(building.UpgradeLevel + 1) : null;
            return next != null ? next.Cost : 0;
        }

        /// <summary>May this building be upgraded now? Changes nothing.</summary>
        public BuildingUpgradeResult CanUpgrade(GameId id)
        {
            if (!_buildings.TryGet(id, out BuildingState building))
            {
                return BuildingUpgradeResult.NotFound;
            }
            if (!_buildings.IsStarting(id))
            {
                return BuildingUpgradeResult.NotWorking;
            }
            BuildingUpgradeLevel next = building.Card.UpgradeAt(building.UpgradeLevel + 1);
            if (next == null || building.UpgradeLevel >= building.Card.MaxUpgradeLevel)
            {
                return BuildingUpgradeResult.MaxLevel;
            }
            return _wallet.Balance < next.Cost ? BuildingUpgradeResult.NotEnoughMoney : BuildingUpgradeResult.Success;
        }

        /// <summary>Upgrades a building one level. Anything but Success leaves money, level and effect as they were.</summary>
        public BuildingUpgradeResult TryUpgrade(GameId id, out long cost)
        {
            cost = 0;
            if (_busy)
            {
                GameLog.Warning(LogCategory, "Refused to upgrade " + id + ": another upgrade is still being processed.");
                return BuildingUpgradeResult.Busy;
            }
            _busy = true;
            try
            {
                return Upgrade(id, out cost);
            }
            finally
            {
                _busy = false;
            }
        }

        private BuildingUpgradeResult Upgrade(GameId id, out long cost)
        {
            cost = 0;
            BuildingUpgradeResult can = CanUpgrade(id);
            if (can != BuildingUpgradeResult.Success)
            {
                return can;
            }
            _buildings.TryGet(id, out BuildingState building);
            int from = building.UpgradeLevel;
            int to = from + 1;
            long price = building.Card.UpgradeAt(to).Cost;
            GameId transactionId = _newTransactionId();
            if (price > 0)
            {
                MoneyResult paid = _wallet.TrySpend(transactionId, price, PaymentReason);
                if (paid != MoneyResult.Success)
                {
                    GameLog.Warning(LogCategory, "Could not pay $" + price + " to upgrade " + building.Card.DisplayName + ": " + paid + ".");
                    return BuildingUpgradeResult.PaymentFailed;
                }
            }
            _buildings.TrySetLevel(id, to);
            if (!Apply(building))
            {
                _buildings.TrySetLevel(id, from);
                Apply(building);
                if (price > 0)
                {
                    MoneyResult refund = _wallet.TryAdd(_newTransactionId(), price, RefundReason);
                    GameLog.Error(LogCategory, "Paid to upgrade " + building.Card.DisplayName + " " + id + " but its level " + to
                        + " could not be applied; back to level " + from + ", refund " + refund + ".");
                }
                return BuildingUpgradeResult.ApplyFailed;
            }
            cost = price;
            GameLog.Info(LogCategory, "Upgraded " + building.Card.DisplayName + " (" + id + ") to level " + to + " for $" + price + " ("
                + transactionId + ").");
            _events?.Publish(new BuildingUpgradedEvent(id, building.Card.DisplayName, to, price, transactionId));
            return BuildingUpgradeResult.Success;
        }

        private bool Apply(BuildingState building)
        {
            try
            {
                return _apply(building);
            }
            catch (Exception e)
            {
                GameLog.Error(LogCategory, "Applying the level of " + building.Card.DisplayName + " threw: " + e.Message);
                return false;
            }
        }
    }
}
