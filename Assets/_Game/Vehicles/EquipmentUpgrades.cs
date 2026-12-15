using System;
using GoldMineFrontier.Core;
using GoldMineFrontier.Economy;

namespace GoldMineFrontier.Vehicles
{
    /// <summary>
    /// Upgrading machines (STEP 097, developer decisions: 3 levels, finished at once; the next level costs <see cref="CostPercentPerLevel"/>%
    /// of the purchase price × the level; each level makes an excavator dig and a truck carry <see cref="BonusPercentPerLevel"/>% more).
    /// The only place a machine is upgraded. Order: may it be upgraded → pay once with a new transaction id (reason "upgrade.equipment")
    /// → one level up in the fleet → a truck's load space grows in the central inventory → one <see cref="EquipmentUpgradedEvent"/>.
    /// If the load space cannot grow the level goes back and the money is paid back ("upgrade.equipment.refund"). The digging speed
    /// is read from the level each time (<see cref="Boosted"/>).
    /// (장비 업그레이드: 확인 → 한 번 지불 → 단계 올림 → 트럭 적재 공간 늘림 → 알림, 실패하면 되돌리고 환불)
    /// </summary>
    public sealed class EquipmentUpgrades
    {
        public const string PaymentReason = "upgrade.equipment";
        public const string RefundReason = "upgrade.equipment.refund";

        /// <summary>Extra digging speed / load space per level, %.</summary>
        public const int BonusPercentPerLevel = 20;

        /// <summary>Price of each level, % of the purchase price × the level.</summary>
        public const int CostPercentPerLevel = 50;

        private const string LogCategory = "Vehicles";

        private readonly EquipmentFleet _fleet;
        private readonly Inventory _inventory;
        private readonly Wallet _wallet;
        private readonly Func<GameId> _newTransactionId;
        private readonly EventBus _events;
        private bool _busy;

        public EquipmentUpgrades(EquipmentFleet fleet, Inventory inventory, Wallet wallet, Func<GameId> newTransactionId, EventBus events)
        {
            _fleet = fleet ?? throw new ArgumentNullException(nameof(fleet));
            _inventory = inventory ?? throw new ArgumentNullException(nameof(inventory));
            _wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));
            _newTransactionId = newTransactionId ?? throw new ArgumentNullException(nameof(newTransactionId));
            _events = events;
        }

        /// <summary>A value with a level's bonus: × (100 + 20 × level) / 100.</summary>
        public static long Boosted(long value, int level) => level <= 0 ? value : value * (100 + BonusPercentPerLevel * level) / 100;

        /// <summary>The price of the next level of a machine, or 0 at the top level / unknown machine.</summary>
        public long NextCost(GameId equipmentId)
        {
            if (!_fleet.TryGet(equipmentId, out EquipmentState e) || e.UpgradeLevel >= EquipmentFleet.MaxUpgradeLevel || e.Model == null)
            {
                return 0;
            }
            return e.Model.PurchasePrice * CostPercentPerLevel / 100 * (e.UpgradeLevel + 1);
        }

        /// <summary>May this machine be upgraded now? Changes nothing.</summary>
        public EquipmentUpgradeResult CanUpgrade(GameId equipmentId)
        {
            if (!_fleet.TryGet(equipmentId, out EquipmentState e) || e.Model == null)
            {
                return EquipmentUpgradeResult.NotFound;
            }
            if (e.UpgradeLevel >= EquipmentFleet.MaxUpgradeLevel)
            {
                return EquipmentUpgradeResult.MaxLevel;
            }
            return _wallet.Balance < NextCost(equipmentId) ? EquipmentUpgradeResult.NotEnoughMoney : EquipmentUpgradeResult.Success;
        }

        /// <summary>Upgrades a machine one level. Anything but Success leaves money, level and load space as they were.</summary>
        public EquipmentUpgradeResult TryUpgrade(GameId equipmentId, out long cost)
        {
            cost = 0;
            if (_busy)
            {
                GameLog.Warning(LogCategory, "Refused to upgrade " + equipmentId + ": another upgrade is still being processed.");
                return EquipmentUpgradeResult.Busy;
            }
            _busy = true;
            try
            {
                return Upgrade(equipmentId, out cost);
            }
            finally
            {
                _busy = false;
            }
        }

        private EquipmentUpgradeResult Upgrade(GameId equipmentId, out long cost)
        {
            cost = 0;
            EquipmentUpgradeResult can = CanUpgrade(equipmentId);
            if (can != EquipmentUpgradeResult.Success)
            {
                return can;
            }
            _fleet.TryGet(equipmentId, out EquipmentState e);
            int from = e.UpgradeLevel;
            int to = from + 1;
            long price = NextCost(equipmentId);
            GameId transactionId = _newTransactionId();
            MoneyResult paid = _wallet.TrySpend(transactionId, price, PaymentReason);
            if (paid != MoneyResult.Success)
            {
                GameLog.Warning(LogCategory, "Could not pay $" + price + " to upgrade " + e.Model.DisplayName + ": " + paid + ".");
                return EquipmentUpgradeResult.PaymentFailed;
            }
            if (_fleet.TrySetUpgrade(equipmentId, to) != EquipmentResult.Success || !ApplyLoadSpace(e, to))
            {
                _fleet.TrySetUpgrade(equipmentId, from);
                ApplyLoadSpace(e, from);
                MoneyResult refund = _wallet.TryAdd(_newTransactionId(), price, RefundReason);
                GameLog.Error(LogCategory, "Paid to upgrade " + e.Model.DisplayName + " " + equipmentId + " but level " + to
                    + " could not be applied; back to level " + from + ", refund " + refund + ".");
                return EquipmentUpgradeResult.ApplyFailed;
            }
            cost = price;
            GameLog.Info(LogCategory, "Upgraded " + e.Model.DisplayName + " (" + equipmentId + ") to level " + to + " for $" + price + " ("
                + transactionId + ").");
            _events?.Publish(new EquipmentUpgradedEvent(equipmentId, e.Model.DisplayName, to, price, transactionId));
            return EquipmentUpgradeResult.Success;
        }

        // A truck's load space follows its level (a machine without a load space needs nothing).
        private bool ApplyLoadSpace(EquipmentState e, int level)
        {
            long baseKilograms = e.Model.CapacityKilograms;
            if (baseKilograms <= 0 || !_inventory.Holds(e.TankStorageId, ResourceType.RawOre))
            {
                return true;
            }
            return _inventory.TrySetCapacity(e.TankStorageId, ResourceType.RawOre, Boosted(baseKilograms, level));
        }
    }
}
