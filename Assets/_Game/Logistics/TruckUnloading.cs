using System;
using GoldMineFrontier.Core;
using GoldMineFrontier.Economy;
using GoldMineFrontier.Vehicles;

namespace GoldMineFrontier.Logistics
{
    /// <summary>
    /// Unloads raw ore from trucks into the crusher hopper (STEP 079, developer decisions: 2 t a game minute, as much as fits when the
    /// hopper is nearly full, then the truck waits at the spot until there is room). The only place trucks are unloaded: each minute it
    /// moves the smallest of the rate, the truck's load and the hopper's free space as ONE central inventory transfer with a new
    /// transaction id — the ore keeps its gold share, so totals and grade never change and nothing goes below zero or over capacity.
    /// (트럭 하역: 게임 1분마다 트럭 짐칸 → 쇄석기 투입구, 가득 차면 기다림, 중앙 재고 이동만 사용)
    /// </summary>
    public sealed class TruckUnloading
    {
        /// <summary>Inventory reason for ore moved from a truck into the crusher hopper (STEP 088: statistics count hauled ore by it).</summary>
        public const string Reason = "Truck unloading";

        private readonly Inventory _inventory;
        private readonly Func<GameId> _destination;
        private readonly Func<GameId, GameId> _truckStorage;
        private readonly Func<GameId> _newTransactionId;

        /// <param name="destination">The storage trucks unload into (the crusher hopper; None when there is none).</param>
        /// <param name="truckStorage">The storage holding a truck's load, from its equipment id (None when unknown).</param>
        public TruckUnloading(Inventory inventory, Func<GameId> destination, Func<GameId, GameId> truckStorage,
            Func<GameId> newTransactionId, long kilogramsPerMinute)
        {
            _inventory = inventory ?? throw new ArgumentNullException(nameof(inventory));
            _destination = destination ?? throw new ArgumentNullException(nameof(destination));
            _truckStorage = truckStorage ?? throw new ArgumentNullException(nameof(truckStorage));
            _newTransactionId = newTransactionId ?? throw new ArgumentNullException(nameof(newTransactionId));
            if (kilogramsPerMinute <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(kilogramsPerMinute), "Unloading needs a positive rate.");
            }
            KilogramsPerMinute = kilogramsPerMinute;
        }

        /// <summary>Raw ore unloaded per game minute, kg.</summary>
        public long KilogramsPerMinute { get; }

        /// <summary>
        /// One game minute of unloading for <paramref name="truckId"/>. Finished when the truck is empty (or unloading is impossible: no
        /// hopper, unknown truck); Blocked when ore is left but the hopper is full; Working otherwise.
        /// <paramref name="movedKilograms"/> is what went out.
        /// </summary>
        public SpotWork UnloadMinute(GameId truckId, out long movedKilograms)
        {
            movedKilograms = 0;
            GameId from = _truckStorage(truckId);
            GameId to = _destination();
            if (!from.IsValid || !to.IsValid || !_inventory.Holds(from, ResourceType.RawOre) || !_inventory.Holds(to, ResourceType.RawOre))
            {
                return SpotWork.Finished;
            }
            long amount = _inventory.GetMovableAmount(from, to, ResourceType.RawOre, KilogramsPerMinute);
            if (amount > 0)
            {
                if (_inventory.TryTransfer(_newTransactionId(), from, to, ResourceType.RawOre, amount, Reason)
                    != InventoryResult.Success)
                {
                    return SpotWork.Blocked; // nothing moved; try again next minute
                }
                movedKilograms = amount;
            }
            if (_inventory.GetAmount(from, ResourceType.RawOre) <= 0)
            {
                return SpotWork.Finished;
            }
            return _inventory.GetFreeSpace(to, ResourceType.RawOre) <= 0 ? SpotWork.Blocked : SpotWork.Working;
        }
    }
}
