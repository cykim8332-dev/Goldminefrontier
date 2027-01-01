using System;
using System.Collections.Generic;
using GoldMineFrontier.Core;
using GoldMineFrontier.Data;
using GoldMineFrontier.Economy;

namespace GoldMineFrontier.Vehicles
{
    /// <summary>
    /// Fuel, wear and repair (STEP 075, developer decisions). The only place that burns fuel, wears machines down, refuels and repairs.
    /// Every game minute each RUNNING machine (an excavator digging, a truck driving — <see cref="IsRunning"/>, the worker side adds
    /// "with its operator at the wheel") burns its card's litres per hour and wears down so that it is worn out after its card's hours;
    /// an empty tank → OutOfFuel, durability 0 → Broken, and below <see cref="ServiceRules.BreakdownBelowDurability"/> it may break down
    /// at random. A machine standing at its parking spot takes fuel from the fuel tank building a little every minute; elsewhere the
    /// player presses Refuel. Repair costs part of the price for the missing durability and is done at once. Fuel for the fuel tank
    /// building is bought in packs. Money moves only through the wallet and fuel only through the inventory, each with a new
    /// transaction id; a refused request changes nothing, a payment whose goods cannot be delivered is paid back.
    /// (연료·마모·수리의 유일한 곳: 가동 중 연료 소비·내구도 감소·연료 없음/고장, 주차장 자동 보충, Refuel, 수리, 연료 구매)
    /// </summary>
    public sealed class EquipmentService : IDisposable
    {
        public const string RefuelReason = "equipment.refuel";
        public const string BurnReason = "equipment.fuel";
        public const string RepairReason = "repair.equipment";
        public const string RepairRefundReason = "repair.equipment.refund";
        public const string FuelBuyReason = "buy.fuel";
        public const string FuelRefundReason = "buy.fuel.refund";

        private const string LogCategory = "Vehicles";
        private const int MinutesPerHour = 60;

        private readonly EquipmentFleet _fleet;
        private readonly Inventory _inventory;
        private readonly Wallet _wallet;
        private readonly Func<GameId> _newMoneyId;
        private readonly Func<GameId> _newStockId;
        private readonly IReadOnlyList<ParkingSpot> _spots;
        private readonly EventBus _events;
        private readonly GameRandom _random;
        private readonly Dictionary<GameId, long> _fuelRest = new Dictionary<GameId, long>();
        private readonly Dictionary<GameId, long> _wearRest = new Dictionary<GameId, long>();
        private readonly List<GameId> _scratch = new List<GameId>();
        private bool _busy;

        public EquipmentService(EquipmentFleet fleet, Inventory inventory, Wallet wallet, Func<GameId> newMoneyTransactionId,
            Func<GameId> newStockTransactionId, IReadOnlyList<ParkingSpot> spots, ServiceRules rules, GameRandom random, EventBus events)
        {
            _fleet = fleet ?? throw new ArgumentNullException(nameof(fleet));
            _inventory = inventory ?? throw new ArgumentNullException(nameof(inventory));
            _wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));
            _newMoneyId = newMoneyTransactionId ?? throw new ArgumentNullException(nameof(newMoneyTransactionId));
            _newStockId = newStockTransactionId ?? throw new ArgumentNullException(nameof(newStockTransactionId));
            _spots = spots ?? throw new ArgumentNullException(nameof(spots));
            var errors = new List<string>();
            if (!rules.IsValid(errors))
            {
                throw new ArgumentException("Equipment service rules are invalid: " + string.Join(" ", errors), nameof(rules));
            }
            Rules = rules;
            _random = random ?? throw new ArgumentNullException(nameof(random));
            _events = events;
            _events?.Subscribe<GameMinutePassedEvent>(OnMinutePassed);
        }

        public ServiceRules Rules { get; }

        /// <summary>
        /// True when the machine is running and burns fuel and wears (set by the worker side: its operator must be at the wheel).
        /// Empty = <see cref="IsRunningState"/>.
        /// </summary>
        public Func<GameId, bool> IsRunning { get; set; }

        /// <summary>Running by its state alone: an excavator Working, a truck Moving or Working (developer decision).</summary>
        public static bool IsRunningState(EquipmentState machine)
        {
            if (machine == null || machine.Model == null)
            {
                return false;
            }
            return machine.WorkState == EquipmentWorkState.Working
                || (machine.WorkState == EquipmentWorkState.Moving && machine.Model.Category == EquipmentCategory.DumpTruck);
        }

        public void Dispose()
        {
            _events?.Unsubscribe<GameMinutePassedEvent>(OnMinutePassed);
            Reset();
        }

        /// <summary>Forgets the part-minute remainders (new game, after loading).</summary>
        public void Reset()
        {
            _fuelRest.Clear();
            _wearRest.Clear();
        }

        // ---------- Reading ----------

        /// <summary>The fuel tank building's storage: the first storage holding fuel that is not a machine's own tank.</summary>
        public GameId FuelTankStorage()
        {
            for (int i = 0; i < _inventory.StorageCount; i++)
            {
                GameId id = _inventory.StorageIdAt(i);
                if (_inventory.Holds(id, ResourceType.Fuel) && !_fleet.IsMachineStorage(id))
                {
                    return id;
                }
            }
            return GameId.None;
        }

        /// <summary>Fuel in the fuel tank building, mL.</summary>
        public long FuelInStock()
        {
            GameId tank = FuelTankStorage();
            return tank.IsValid ? _inventory.GetAmount(tank, ResourceType.Fuel) : 0;
        }

        /// <summary>Size of the fuel tank building, mL.</summary>
        public long FuelStockCapacity()
        {
            GameId tank = FuelTankStorage();
            return tank.IsValid ? _inventory.GetCapacity(tank, ResourceType.Fuel) : 0;
        }

        /// <summary>True when durability is below the breakdown line (the window warns).</summary>
        public bool IsWorn(GameId equipmentId) =>
            _fleet.TryGet(equipmentId, out EquipmentState e) && e.Durability < Rules.BreakdownBelowDurability;

        /// <summary>
        /// Repair cost in dollars: <see cref="ServiceRules.RepairPercentOfPrice"/>% of the price for a full repair, in proportion to the
        /// missing durability, rounded up (any wear costs at least $1). 0 when nothing is missing or the machine is unknown.
        /// </summary>
        public long RepairCost(GameId equipmentId)
        {
            if (!_fleet.TryGet(equipmentId, out EquipmentState e) || e.Model == null)
            {
                return 0;
            }
            long full = EquipmentFleet.FullDurabilityFine(e.Model);
            long missing = full - e.DurabilityFine;
            if (missing <= 0 || full <= 0)
            {
                return 0;
            }
            // price × percent × missing / (100 × full), rounded up (decimal: no overflow for large prices).
            decimal cost = (decimal)e.Model.PurchasePrice * Rules.RepairPercentOfPrice * missing / (100m * full);
            return (long)Math.Ceiling(cost);
        }

        // ---------- Every game minute ----------

        private void OnMinutePassed(GameMinutePassedEvent e) => PassMinute();

        /// <summary>One game minute: running machines burn fuel and wear; machines at their parking spot refuel (tests call it directly).</summary>
        public void PassMinute()
        {
            _scratch.Clear();
            _scratch.AddRange(_fleet.EquipmentIds);
            foreach (GameId id in _scratch)
            {
                if (!_fleet.TryGet(id, out EquipmentState machine) || machine.Model == null)
                {
                    continue;
                }
                bool running = IsRunning != null ? IsRunning(id) && IsRunningState(machine) : IsRunningState(machine);
                if (running)
                {
                    Run(machine);
                }
                else if (IsAtParkingSpot(machine) && (machine.WorkState == EquipmentWorkState.Parked || machine.WorkState == EquipmentWorkState.OutOfFuel))
                {
                    AutoRefuel(machine);
                }
            }
        }

        private void Run(EquipmentState machine)
        {
            GameId id = machine.Id;
            // Fuel: litres per hour spread over the minutes (the remainder carries on).
            _fuelRest.TryGetValue(id, out long fuelRest);
            fuelRest += machine.Model.FuelPerHourMilliliters;
            long burn = fuelRest / MinutesPerHour;
            _fuelRest[id] = fuelRest % MinutesPerHour;
            long inTank = _inventory.GetAmount(machine.TankStorageId, ResourceType.Fuel);
            burn = Math.Min(burn, inTank);
            if (burn > 0)
            {
                _inventory.TryRemove(_newStockId(), machine.TankStorageId, ResourceType.Fuel, burn, BurnReason);
            }
            if (_inventory.GetAmount(machine.TankStorageId, ResourceType.Fuel) <= 0 && machine.Model.FuelPerHourMilliliters > 0)
            {
                if (_fleet.TryChangeState(id, EquipmentWorkState.OutOfFuel) == EquipmentResult.Success)
                {
                    GameLog.Info(LogCategory, machine.Model.DisplayName + " (" + id + ") ran out of fuel.");
                }
                return;
            }

            // Wear: full durability over the card's working hours.
            long minutes = (long)machine.Model.WearOutHours * MinutesPerHour;
            if (minutes > 0)
            {
                _wearRest.TryGetValue(id, out long wearRest);
                wearRest += EquipmentFleet.FullDurabilityFine(machine.Model);
                long wear = wearRest / minutes;
                _wearRest[id] = wearRest % minutes;
                if (wear > 0)
                {
                    _fleet.TryChangeDurability(id, -wear);
                }
            }
            if (machine.DurabilityFine <= 0)
            {
                BreakDown(machine, "is worn out");
                return;
            }
            int below = Rules.BreakdownBelowDurability - machine.Durability;
            if (below > 0 && Rules.BreakdownPermillePerPointHour > 0)
            {
                // chance per minute = below × permille / (1000 × 60)
                long chance = (long)below * Rules.BreakdownPermillePerPointHour;
                if (_random.Range(0, 1000 * MinutesPerHour - 1) < chance)
                {
                    BreakDown(machine, "broke down (durability " + machine.Durability + ")");
                }
            }
        }

        private void BreakDown(EquipmentState machine, string why)
        {
            if (_fleet.TryChangeState(machine.Id, EquipmentWorkState.Broken) == EquipmentResult.Success)
            {
                GameLog.Info(LogCategory, machine.Model.DisplayName + " (" + machine.Id + ") " + why + ".");
            }
        }

        private void AutoRefuel(EquipmentState machine)
        {
            if (Rules.AutoRefuelMillilitersPerMinute <= 0)
            {
                return;
            }
            GameId tank = FuelTankStorage();
            if (!tank.IsValid)
            {
                return;
            }
            long move = _inventory.GetMovableAmount(tank, machine.TankStorageId, ResourceType.Fuel, Rules.AutoRefuelMillilitersPerMinute);
            if (move > 0 && _inventory.TryTransfer(_newStockId(), tank, machine.TankStorageId, ResourceType.Fuel, move, RefuelReason) == InventoryResult.Success)
            {
                LeaveOutOfFuel(machine);
            }
        }

        private void LeaveOutOfFuel(EquipmentState machine)
        {
            if (machine.WorkState == EquipmentWorkState.OutOfFuel && _inventory.GetAmount(machine.TankStorageId, ResourceType.Fuel) > 0)
            {
                _fleet.TryChangeState(machine.Id, EquipmentWorkState.Parked);
            }
        }

        private bool IsAtParkingSpot(EquipmentState machine)
        {
            for (int k = 0; k < _spots.Count; k++)
            {
                ParkingSpot spot = _spots[k];
                if (spot != null && Math.Abs(spot.X - machine.X) <= EquipmentPurchase.SpotRadius && Math.Abs(spot.Z - machine.Z) <= EquipmentPurchase.SpotRadius)
                {
                    return true;
                }
            }
            return false;
        }

        // ---------- Refuel (the window's button) ----------

        /// <summary>What <see cref="TryRefuel"/> would answer now, without changing anything.</summary>
        public ServiceResult CheckRefuel(GameId equipmentId)
        {
            if (!_fleet.TryGet(equipmentId, out EquipmentState machine))
            {
                return ServiceResult.UnknownEquipment;
            }
            if (machine.WorkState == EquipmentWorkState.Moving || machine.WorkState == EquipmentWorkState.Working)
            {
                return ServiceResult.NotStopped;
            }
            if (_inventory.GetFreeSpace(machine.TankStorageId, ResourceType.Fuel) <= 0)
            {
                return ServiceResult.TankFull;
            }
            GameId tank = FuelTankStorage();
            if (!tank.IsValid || _inventory.GetAmount(tank, ResourceType.Fuel) <= 0)
            {
                return ServiceResult.NoFuelInStock;
            }
            return ServiceResult.Success;
        }

        /// <summary>Fills the machine's tank from the fuel tank building as far as the stock allows; an empty machine is Parked again.</summary>
        public ServiceResult TryRefuel(GameId equipmentId)
        {
            ServiceResult check = CheckRefuel(equipmentId);
            if (check != ServiceResult.Success)
            {
                return check;
            }
            _fleet.TryGet(equipmentId, out EquipmentState machine);
            GameId tank = FuelTankStorage();
            long move = _inventory.GetMovableAmount(tank, machine.TankStorageId, ResourceType.Fuel, long.MaxValue);
            if (move <= 0 || _inventory.TryTransfer(_newStockId(), tank, machine.TankStorageId, ResourceType.Fuel, move, RefuelReason) != InventoryResult.Success)
            {
                return ServiceResult.Failed;
            }
            GameLog.Info(LogCategory, machine.Model.DisplayName + " (" + equipmentId + ") refuelled with " + ResourceUnits.Format(ResourceType.Fuel, move) + ".");
            LeaveOutOfFuel(machine);
            return ServiceResult.Success;
        }

        // ---------- Repair ----------

        /// <summary>What <see cref="TryRepair"/> would answer now, without changing anything.</summary>
        public ServiceResult CheckRepair(GameId equipmentId)
        {
            if (!_fleet.TryGet(equipmentId, out EquipmentState machine) || machine.Model == null)
            {
                return ServiceResult.UnknownEquipment;
            }
            long cost = RepairCost(equipmentId);
            if (cost <= 0 && machine.WorkState != EquipmentWorkState.Broken)
            {
                return ServiceResult.NotDamaged;
            }
            return cost > 0 && !_wallet.CanAfford(cost) ? ServiceResult.InsufficientFunds : ServiceResult.Success;
        }

        /// <summary>Pays the repair cost once and restores full durability at once; a broken machine is Parked again.</summary>
        public ServiceResult TryRepair(GameId equipmentId)
        {
            if (_busy)
            {
                return ServiceResult.Busy;
            }
            _busy = true;
            try
            {
                return Repair(equipmentId);
            }
            finally
            {
                _busy = false;
            }
        }

        private ServiceResult Repair(GameId equipmentId)
        {
            ServiceResult check = CheckRepair(equipmentId);
            if (check != ServiceResult.Success)
            {
                return check;
            }
            _fleet.TryGet(equipmentId, out EquipmentState machine);
            long cost = RepairCost(equipmentId);
            long missing = EquipmentFleet.FullDurabilityFine(machine.Model) - machine.DurabilityFine;
            if (cost > 0)
            {
                MoneyResult paid = _wallet.TrySpend(_newMoneyId(), cost, RepairReason);
                if (paid != MoneyResult.Success)
                {
                    return paid == MoneyResult.InsufficientFunds ? ServiceResult.InsufficientFunds : ServiceResult.PaymentFailed;
                }
            }
            if (missing > 0 && _fleet.TryChangeDurability(equipmentId, missing) != EquipmentResult.Success)
            {
                if (cost > 0)
                {
                    _wallet.TryAdd(_newMoneyId(), cost, RepairRefundReason);
                }
                GameLog.Error(LogCategory, "Could not repair " + equipmentId + " after paying; refunded $" + cost + ".");
                return ServiceResult.Failed;
            }
            _wearRest.Remove(equipmentId);
            if (machine.WorkState == EquipmentWorkState.Broken)
            {
                _fleet.TryChangeState(equipmentId, EquipmentWorkState.Parked);
            }
            GameLog.Info(LogCategory, "Repaired " + machine.Model.DisplayName + " (" + equipmentId + ") for $" + cost + ".");
            return ServiceResult.Success;
        }

        // ---------- Buying fuel for the fuel tank building ----------

        /// <summary>What <see cref="TryBuyFuel"/> would answer now, without changing anything.</summary>
        public ServiceResult CheckBuyFuel()
        {
            GameId tank = FuelTankStorage();
            if (!tank.IsValid)
            {
                return ServiceResult.NoFuelInStock;
            }
            if (_inventory.GetFreeSpace(tank, ResourceType.Fuel) < Rules.FuelPackMilliliters)
            {
                return ServiceResult.TankFull;
            }
            return _wallet.CanAfford(Rules.FuelPackPrice) || Rules.FuelPackPrice == 0 ? ServiceResult.Success : ServiceResult.InsufficientFunds;
        }

        /// <summary>Buys one pack of fuel into the fuel tank building (paid once; paid back if it cannot be stored).</summary>
        public ServiceResult TryBuyFuel()
        {
            if (_busy)
            {
                return ServiceResult.Busy;
            }
            _busy = true;
            try
            {
                ServiceResult check = CheckBuyFuel();
                if (check != ServiceResult.Success)
                {
                    return check;
                }
                long price = Rules.FuelPackPrice;
                if (price > 0)
                {
                    MoneyResult paid = _wallet.TrySpend(_newMoneyId(), price, FuelBuyReason);
                    if (paid != MoneyResult.Success)
                    {
                        return paid == MoneyResult.InsufficientFunds ? ServiceResult.InsufficientFunds : ServiceResult.PaymentFailed;
                    }
                }
                GameId tank = FuelTankStorage();
                if (_inventory.TryAdd(_newStockId(), tank, ResourceType.Fuel, Rules.FuelPackMilliliters, FuelBuyReason) != InventoryResult.Success)
                {
                    if (price > 0)
                    {
                        _wallet.TryAdd(_newMoneyId(), price, FuelRefundReason);
                    }
                    GameLog.Error(LogCategory, "Paid for fuel but could not store it; refunded $" + price + ".");
                    return ServiceResult.Failed;
                }
                GameLog.Info(LogCategory, "Bought " + ResourceUnits.Format(ResourceType.Fuel, Rules.FuelPackMilliliters) + " of fuel for $" + price + ".");
                return ServiceResult.Success;
            }
            finally
            {
                _busy = false;
            }
        }
    }
}
