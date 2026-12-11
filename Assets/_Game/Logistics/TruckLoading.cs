using System;
using GoldMineFrontier.Core;
using GoldMineFrontier.Economy;

namespace GoldMineFrontier.Logistics
{
    /// <summary>
    /// Loads raw ore into trucks (STEP 078, developer decisions: a little every game minute, as much as there is, what is loaded stays in
    /// the truck when loading stops). The only place trucks are loaded: each minute it moves the smallest of the rate, the ore storage's
    /// stock and the truck's free space as ONE central inventory transfer with a new transaction id — the ore keeps its gold share, so
    /// totals and grade never change and nothing goes below zero or over capacity.
    /// (트럭 적재: 게임 1분마다 광석 저장소 → 트럭 짐칸, 중앙 재고 이동만 사용)
    /// </summary>
    public sealed class TruckLoading
    {
        private readonly Inventory _inventory;
        private readonly Func<GameId> _sourceStorage;
        private readonly Func<GameId, GameId> _truckStorage;
        private readonly Func<GameId> _newTransactionId;

        /// <param name="sourceStorage">The ore storage trucks load from (None when there is none).</param>
        /// <param name="truckStorage">The storage holding a truck's load, from its equipment id (None when unknown).</param>
        public TruckLoading(Inventory inventory, Func<GameId> sourceStorage, Func<GameId, GameId> truckStorage,
            Func<GameId> newTransactionId, long kilogramsPerMinute)
        {
            _inventory = inventory ?? throw new ArgumentNullException(nameof(inventory));
            _sourceStorage = sourceStorage ?? throw new ArgumentNullException(nameof(sourceStorage));
            _truckStorage = truckStorage ?? throw new ArgumentNullException(nameof(truckStorage));
            _newTransactionId = newTransactionId ?? throw new ArgumentNullException(nameof(newTransactionId));
            if (kilogramsPerMinute <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(kilogramsPerMinute), "Loading needs a positive rate.");
            }
            KilogramsPerMinute = kilogramsPerMinute;
        }

        /// <summary>Raw ore loaded per game minute, kg.</summary>
        public long KilogramsPerMinute { get; }

        /// <summary>
        /// One game minute of loading for <paramref name="truckId"/>. Returns true when loading is finished: the truck is full, the ore
        /// storage is empty, or loading is impossible (no storage, unknown truck). <paramref name="movedKilograms"/> is what went in.
        /// </summary>
        public bool LoadMinute(GameId truckId, out long movedKilograms)
        {
            movedKilograms = 0;
            GameId from = _sourceStorage();
            GameId to = _truckStorage(truckId);
            if (!from.IsValid || !to.IsValid)
            {
                return true;
            }
            long amount = _inventory.GetMovableAmount(from, to, ResourceType.RawOre, KilogramsPerMinute);
            if (amount > 0)
            {
                if (_inventory.TryTransfer(_newTransactionId(), from, to, ResourceType.RawOre, amount, "Truck loading")
                    != InventoryResult.Success)
                {
                    return true;
                }
                movedKilograms = amount;
            }
            return _inventory.GetFreeSpace(to, ResourceType.RawOre) <= 0 || _inventory.GetAmount(from, ResourceType.RawOre) <= 0;
        }
    }
}
