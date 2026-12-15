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
    /// there was. A thief steals once: a second try is refused. Nothing is taken from an empty vault.
    /// STEP 105 settles each theft exactly once: <see cref="TryRecover"/> (caught — the gold goes back into the vault, as much as fits;
    /// the rest waits and <see cref="RetryReturns"/> puts it in when there is room) or <see cref="TryLose"/> (got away — lost for good).
    /// Every return is its own inventory transaction. <see cref="History"/> keeps one <see cref="TheftRecord"/> a theft and
    /// <see cref="IsBalanced"/> checks Stolen = Recovered + Returning + Lost + Carried.
    /// (금 탈취·회수·손실의 유일한 창구: 한 도둑 한 번 탈취, 회수 또는 손실 중 하나로만 확정, 창고 부족분은 대기 후 재입고, 총량 검사)
    /// </summary>
    public sealed class StolenGoldLedger
    {
        /// <summary>The inventory reason of a theft.</summary>
        public const string Reason = "raid.steal";

        /// <summary>The inventory reason of gold put back into the vault.</summary>
        public const string RecoverReason = "raid.recover";

        private readonly Inventory _inventory;
        private readonly Func<GameId> _newTransactionId;
        private readonly EventBus _events;
        private readonly Dictionary<GameId, StolenGold> _carried = new Dictionary<GameId, StolenGold>();
        private readonly Dictionary<GameId, TheftRecord> _history = new Dictionary<GameId, TheftRecord>();
        private readonly List<GameId> _order = new List<GameId>();
        private readonly List<GameId> _returning = new List<GameId>();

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

        /// <summary>True once this thief took gold (still true after the theft is settled).</summary>
        public bool HasStolen(GameId thiefId) => _history.ContainsKey(thiefId);

        /// <summary>Every theft so far, oldest first.</summary>
        public IEnumerable<TheftRecord> History
        {
            get
            {
                foreach (GameId id in _order)
                {
                    yield return _history[id];
                }
            }
        }

        public int HistoryCount => _order.Count;

        public bool TryGetRecord(GameId thiefId, out TheftRecord record) => _history.TryGetValue(thiefId, out record);

        /// <summary>All gold ever stolen, milligrams.</summary>
        public long TotalStolen => Sum(r => r.Stolen);

        /// <summary>All stolen gold put back into the vault, milligrams.</summary>
        public long TotalRecovered => Sum(r => r.Recovered);

        /// <summary>Recovered gold still waiting for room in the vault, milligrams.</summary>
        public long TotalReturning => Sum(r => r.Returning);

        /// <summary>All gold lost to thieves that got away, milligrams.</summary>
        public long TotalLost => Sum(r => r.Lost);

        /// <summary>
        /// The gold check: every theft adds up (Stolen = Recovered + Returning + Lost + Carried, none below 0) and the carried list
        /// matches the records.
        /// </summary>
        public bool IsBalanced
        {
            get
            {
                int carried = 0;
                foreach (TheftRecord r in _history.Values)
                {
                    if (r.Stolen <= 0 || r.Recovered < 0 || r.Returning < 0 || r.Lost < 0
                        || r.Recovered + r.Returning + r.Lost + r.Carried != r.Stolen)
                    {
                        return false;
                    }
                    if (r.Outcome == StolenGoldOutcome.Carried)
                    {
                        carried++;
                        if (CarriedBy(r.ThiefId) != r.Stolen)
                        {
                            return false;
                        }
                    }
                }
                return carried == _carried.Count && TotalStolen == TotalRecovered + TotalReturning + TotalLost + TotalCarried;
            }
        }

        /// <summary>Gold this thief carries (0 when none), milligrams.</summary>
        public long CarriedBy(GameId thiefId) => _carried.TryGetValue(thiefId, out StolenGold record) ? record.Milligrams : 0;

        public bool TryGet(GameId thiefId, out StolenGold record) => _carried.TryGetValue(thiefId, out record);

        /// <summary>How much this thief would take from the storage right now (0 when it already stole or there is nothing).</summary>
        public long StealableFrom(GameId thiefId, GameId storageId)
        {
            if (!thiefId.IsValid || _history.ContainsKey(thiefId) || !_inventory.Holds(storageId, ResourceType.Gold))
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
            _history.Add(thiefId, new TheftRecord(thiefId, milligrams, 0, 0, 0, StolenGoldOutcome.Carried, transaction, storageId));
            _order.Add(thiefId);
            _events?.Publish(new GoldStolenEvent(thiefId, milligrams));
            return true;
        }

        /// <summary>
        /// The thief was caught: its gold goes back into the vault — as much as fits now (one transaction); the rest waits for room
        /// (<see cref="RetryReturns"/>). False when the thief carries nothing (never stole, or already settled).
        /// </summary>
        public bool TryRecover(GameId thiefId, out long returnedNow)
        {
            returnedNow = 0;
            if (!_carried.TryGetValue(thiefId, out StolenGold carried))
            {
                return false;
            }
            _carried.Remove(thiefId);
            TheftRecord r = _history[thiefId];
            _history[thiefId] = new TheftRecord(thiefId, r.Stolen, 0, r.Stolen, 0, StolenGoldOutcome.Returning, r.StealTransactionId, r.StorageId);
            _returning.Add(thiefId);
            returnedNow = PutBack(thiefId);
            return true;
        }

        /// <summary>The thief got away: its gold is lost for good. False when it carries nothing (never stole, or already settled).</summary>
        public bool TryLose(GameId thiefId, out long lost)
        {
            lost = 0;
            if (!_carried.TryGetValue(thiefId, out StolenGold carried))
            {
                return false;
            }
            _carried.Remove(thiefId);
            TheftRecord r = _history[thiefId];
            lost = carried.Milligrams;
            _history[thiefId] = new TheftRecord(thiefId, r.Stolen, 0, 0, lost, StolenGoldOutcome.Lost, r.StealTransactionId, r.StorageId);
            _events?.Publish(new GoldLostEvent(thiefId, lost));
            return true;
        }

        /// <summary>Puts recovered gold that is still waiting into the vault where there is room now. Returns how much went in.</summary>
        public long RetryReturns()
        {
            if (_returning.Count == 0)
            {
                return 0;
            }
            long total = 0;
            for (int i = _returning.Count - 1; i >= 0; i--)
            {
                total += PutBack(_returning[i]);
            }
            return total;
        }

        // Moves as much of this thief's waiting gold into a gold storage as fits (the one it came from first). One transaction a storage.
        private long PutBack(GameId thiefId)
        {
            long moved = 0;
            TheftRecord r = _history[thiefId];
            long left = r.Returning;
            left -= PutInto(r.StorageId, left, ref moved);
            IReadOnlyList<GameId> storages = _inventory.StorageIds;
            for (int i = 0; i < storages.Count && left > 0; i++)
            {
                if (storages[i] != r.StorageId)
                {
                    left -= PutInto(storages[i], left, ref moved);
                }
            }
            if (moved > 0)
            {
                bool done = left == 0;
                _history[thiefId] = new TheftRecord(thiefId, r.Stolen, r.Recovered + moved, left, 0,
                    done ? StolenGoldOutcome.Recovered : StolenGoldOutcome.Returning, r.StealTransactionId, r.StorageId);
                if (done)
                {
                    _returning.Remove(thiefId);
                }
                _events?.Publish(new GoldRecoveredEvent(thiefId, moved));
            }
            return moved;
        }

        private long PutInto(GameId storageId, long wanted, ref long moved)
        {
            if (wanted <= 0 || !_inventory.Holds(storageId, ResourceType.Gold))
            {
                return 0;
            }
            long fits = Math.Min(wanted, _inventory.GetFreeSpace(storageId, ResourceType.Gold));
            if (fits <= 0 || _inventory.TryAdd(_newTransactionId(), storageId, ResourceType.Gold, fits, RecoverReason) != InventoryResult.Success)
            {
                return 0;
            }
            moved += fits;
            return fits;
        }

        private long Sum(Func<TheftRecord, long> part)
        {
            long total = 0;
            foreach (TheftRecord r in _history.Values)
            {
                total += part(r);
            }
            return total;
        }

        /// <summary>
        /// Puts saved theft records back (STEP 107 loading): no thief carries gold any more; gold that was waiting for room keeps
        /// waiting. Records that still say Carried are refused.
        /// </summary>
        public void Restore(IEnumerable<TheftRecord> records)
        {
            ResetToNewGame();
            if (records == null)
            {
                return;
            }
            foreach (TheftRecord r in records)
            {
                if (r.Outcome == StolenGoldOutcome.Carried || _history.ContainsKey(r.ThiefId))
                {
                    throw new ArgumentException("A saved theft record is carried or used twice: " + r, nameof(records));
                }
                _history.Add(r.ThiefId, r);
                _order.Add(r.ThiefId);
                if (r.Returning > 0)
                {
                    _returning.Add(r.ThiefId);
                }
            }
        }

        /// <summary>A new game: no thief carries gold and the records are empty.</summary>
        public void ResetToNewGame()
        {
            _carried.Clear();
            _history.Clear();
            _order.Clear();
            _returning.Clear();
        }
    }
}
