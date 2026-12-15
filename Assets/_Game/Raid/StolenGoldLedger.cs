using System;
using System.Collections.Generic;
using GoldMineFrontier.Core;
using GoldMineFrontier.Economy;

namespace GoldMineFrontier.Raid
{
    /// <summary>
    /// The only place thieves take gold (STEP 104 — developer decision: up to 50 g a thief, all at once when its steal time is over).
    /// <see cref="TrySteal"/> takes up to <see cref="MaxPerThief"/> (less when the vault holds less) out of the gold storage with one
    /// inventory transaction and writes down who carries how much — so the vault plus what thieves carry always adds up to the gold
    /// there was. A thief steals once: a second try is refused. Nothing is taken from an empty vault. STEP 105 settles each record
    /// (gold back when caught, lost when it got away).
    /// (금 탈취의 유일한 창구: 창고에서 빼고 도둑별로 기록, 한 도둑 한 번만, 빈 창고는 0)
    /// </summary>
    public sealed class StolenGoldLedger
    {
        /// <summary>The inventory reason of a theft.</summary>
        public const string Reason = "raid.steal";

        private readonly Inventory _inventory;
        private readonly Func<GameId> _newTransactionId;
        private readonly EventBus _events;
        private readonly Dictionary<GameId, StolenGold> _carried = new Dictionary<GameId, StolenGold>();

        public StolenGoldLedger(Inventory inventory, Func<GameId> newTransactionId, long maxPerThief, EventBus events = null)
        {
            _inventory = inventory ?? throw new ArgumentNullException(nameof(inventory));
            _newTransactionId = newTransactionId ?? throw new ArgumentNullException(nameof(newTransactionId));
            if (maxPerThief <= 0 || !ResourceUnits.IsValidAmount(maxPerThief))
            {
                throw new ArgumentOutOfRangeException(nameof(maxPerThief));
            }
            MaxPerThief = maxPerThief;
            _events = events;
        }

        /// <summary>Most gold one thief takes, milligrams.</summary>
        public long MaxPerThief { get; }

        /// <summary>Every thief carrying gold now.</summary>
        public IReadOnlyCollection<StolenGold> Records => _carried.Values;

        public int Count => _carried.Count;

        /// <summary>All gold thieves carry now, milligrams.</summary>
        public long TotalCarried
        {
            get
            {
                long total = 0;
                foreach (StolenGold record in _carried.Values)
                {
                    total += record.Milligrams;
                }
                return total;
            }
        }

        public bool HasStolen(GameId thiefId) => _carried.ContainsKey(thiefId);

        /// <summary>Gold this thief carries (0 when none), milligrams.</summary>
        public long CarriedBy(GameId thiefId) => _carried.TryGetValue(thiefId, out StolenGold record) ? record.Milligrams : 0;

        public bool TryGet(GameId thiefId, out StolenGold record) => _carried.TryGetValue(thiefId, out record);

        /// <summary>How much this thief would take from the storage right now (0 when it already stole or there is nothing).</summary>
        public long StealableFrom(GameId thiefId, GameId storageId)
        {
            if (!thiefId.IsValid || _carried.ContainsKey(thiefId) || !_inventory.Holds(storageId, ResourceType.Gold))
            {
                return 0;
            }
            return Math.Min(MaxPerThief, _inventory.GetAmount(storageId, ResourceType.Gold));
        }

        /// <summary>
        /// Takes this thief's gold out of the storage (one transaction) and writes it down. False — nothing taken — when the thief
        /// already stole, the storage holds no gold, or the inventory refuses.
        /// </summary>
        public bool TrySteal(GameId thiefId, GameId storageId, out long milligrams)
        {
            milligrams = StealableFrom(thiefId, storageId);
            if (milligrams <= 0)
            {
                milligrams = 0;
                return false;
            }
            GameId transaction = _newTransactionId();
            if (_inventory.TryRemove(transaction, storageId, ResourceType.Gold, milligrams, Reason) != InventoryResult.Success)
            {
                milligrams = 0;
                return false;
            }
            _carried.Add(thiefId, new StolenGold(thiefId, milligrams, transaction, storageId));
            _events?.Publish(new GoldStolenEvent(thiefId, milligrams));
            return true;
        }

        /// <summary>A new game: no thief carries gold.</summary>
        public void ResetToNewGame()
        {
            _carried.Clear();
        }
    }
}
