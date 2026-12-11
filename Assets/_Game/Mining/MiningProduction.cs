using System;
using System.Collections.Generic;
using GoldMineFrontier.Core;
using GoldMineFrontier.Economy;

namespace GoldMineFrontier.Mining
{
    /// <summary>
    /// Mining production (STEP 051): every game minute, each vein with workers is mined by <see cref="MiningCalculator"/> and the ore
    /// goes into the ore storage's raw ore pile as an <see cref="OreBatch"/> (vein → storage, one transaction per vein per minute).
    /// - Exact: work below one kilogram is kept per vein and added in later minutes, so minute-by-minute mining equals the
    ///   calculator's total for the whole time (any speed — speed only changes how fast game minutes come).
    /// - Each game minute is produced once: a minute not newer than the last one done is ignored. A time jump (save loaded)
    ///   continues from the new time without producing the skipped minutes.
    /// - Never more than the ore left (veins stop at 0) or the free space in the storage: when the storage is full, mining waits
    ///   (nothing is taken from the vein, so no ore is lost — DEVELOPMENT_RULES 33).
    /// - STEP 065: each working miner adds its own rate (<see cref="MiningCalculator.MinerPermille"/> from its
    ///   <see cref="WorkerPower"/>: stat efficiency, strength against hard rock), so better miners mine more.
    /// Leftover work below one kilogram is not saved (less than 1 kg per vein).
    /// (채굴 생산: 게임 1분마다 광부가 있는 광맥에서 캐서 광석 저장소에 넣음, 1 kg 미만 자투리 유지, 같은 분 한 번만, 가득 차면 멈춤)
    /// </summary>
    public sealed class MiningProduction
    {
        /// <summary>Reason written on the stock change (DEVELOPMENT_RULES 33).</summary>
        public const string Reason = "mining";

        private const string LogCategory = "Mining";

        private readonly OreVeins _veins;
        private readonly Inventory _inventory;
        private readonly MiningRates _rates;
        private readonly Func<GameId> _newTransactionId;
        private readonly Func<GameId> _newBatchId;
        private readonly Func<GameId> _findOreStorage;
        private readonly Dictionary<GameId, long> _leftoverWork = new Dictionary<GameId, long>();

        public MiningProduction(OreVeins veins, Inventory inventory, Func<GameId> findOreStorage, MiningRates rates,
            Func<GameId> newTransactionId, Func<GameId> newBatchId, long startMinute)
        {
            _veins = veins ?? throw new ArgumentNullException(nameof(veins));
            _inventory = inventory ?? throw new ArgumentNullException(nameof(inventory));
            _newTransactionId = newTransactionId ?? throw new ArgumentNullException(nameof(newTransactionId));
            _newBatchId = newBatchId ?? throw new ArgumentNullException(nameof(newBatchId));
            if (!rates.IsValid)
            {
                throw new ArgumentException("Mining production needs valid rates.", nameof(rates));
            }
            _findOreStorage = findOreStorage ?? throw new ArgumentNullException(nameof(findOreStorage));
            _rates = rates;
            if (!inventory.Holds(OreStorageId, ResourceType.RawOre))
            {
                throw new ArgumentException("No storage holds raw ore (found " + OreStorageId + ").", nameof(findOreStorage));
            }
            LastMinute = startMinute;
        }

        /// <summary>Storage that receives mined ore, looked up each time (storage ids change when the inventory starts a new game).</summary>
        public GameId OreStorageId => _findOreStorage();

        /// <summary>The last game minute produced (or the start / jump time).</summary>
        public long LastMinute { get; private set; }

        /// <summary>True when the last minute could not mine everything because the ore storage was full.</summary>
        public bool IsStorageFull { get; private set; }

        /// <summary>Ore put into storage since this production started, kg.</summary>
        public long MinedKilograms { get; private set; }

        /// <summary>Work below one kilogram waiting for a vein (0..<see cref="MiningCalculator.WorkUnitsPerKilogram"/> - 1).</summary>
        public long LeftoverWork(GameId veinId) => _leftoverWork.TryGetValue(veinId, out long work) ? work : 0;

        /// <summary>
        /// Which workers on a vein are really working (STEP 064, developer decision: only miners that reached their work spot and
        /// are mining produce). Set by the worker system; null = every worker on the vein counts (used before workers exist).
        /// </summary>
        public Func<GameId, bool> IsWorkerWorking { get; set; }

        /// <summary>Workers on the vein that produce now (see <see cref="IsWorkerWorking"/>).</summary>
        public int CountWorking(OreVeinState vein)
        {
            if (vein == null)
            {
                return 0;
            }
            Func<GameId, bool> working = IsWorkerWorking;
            if (working == null)
            {
                return vein.WorkerCount;
            }
            int count = 0;
            foreach (GameId id in vein.WorkerIds)
            {
                if (working(id))
                {
                    count++;
                }
            }
            return count;
        }

        /// <summary>
        /// Each worker's mining power (STEP 065, developer decision: amounts follow the miner's stats). Set by the worker system;
        /// null = every worker is <see cref="MinerPower.Standard"/> (used before workers exist and by older tests).
        /// </summary>
        public Func<GameId, MinerPower> WorkerPower { get; set; }

        /// <summary>One worker's power (see <see cref="WorkerPower"/>).</summary>
        public MinerPower PowerOf(GameId workerId)
        {
            Func<GameId, MinerPower> power = WorkerPower;
            return power == null ? MinerPower.Standard : power(workerId);
        }

        /// <summary>
        /// Sum of <see cref="MiningCalculator.MinerPermille"/> of the workers on the vein that produce now (STEP 065). 0 when the vein
        /// cannot be mined.
        /// </summary>
        public long TeamPermille(OreVeinState vein)
        {
            if (vein == null || !vein.CanMine)
            {
                return 0;
            }
            Func<GameId, bool> working = IsWorkerWorking;
            long total = 0;
            foreach (GameId id in vein.WorkerIds)
            {
                if (working == null || working(id))
                {
                    total += MiningCalculator.MinerPermille(_rates, vein.RockHardness, PowerOf(id));
                }
            }
            return total;
        }

        /// <summary>Ore this worker mines per game hour at this vein while mining, kg (shown in the vein window, STEP 065).</summary>
        public long MinerKilogramsPerHour(OreVeinState vein, GameId workerId)
        {
            return vein == null ? 0 : MiningCalculator.MinerKilogramsPerHour(_rates, vein.RockHardness, PowerOf(workerId));
        }

        /// <summary>
        /// Produces game minute <paramref name="totalMinutes"/>. Ignored (returns 0) when that minute is not newer than
        /// <see cref="LastMinute"/>. Returns the ore put into storage this minute, kg.
        /// </summary>
        public long ProduceMinute(long totalMinutes)
        {
            if (totalMinutes <= LastMinute)
            {
                return 0;
            }
            LastMinute = totalMinutes;
            bool wasFull = IsStorageFull;
            IsStorageFull = false;
            long minedThisMinute = 0;
            foreach (GameId veinId in _veins.VeinIds)
            {
                minedThisMinute += MineVein(veinId);
            }
            MinedKilograms += minedThisMinute;
            if (IsStorageFull && !wasFull)
            {
                GameLog.Warning(LogCategory, "Ore storage is full — mining waits until there is space.");
            }
            return minedThisMinute;
        }

        /// <summary>Game time jumped (save loaded): continue from <paramref name="totalMinutes"/> without producing skipped minutes.</summary>
        public void JumpTo(long totalMinutes)
        {
            LastMinute = totalMinutes;
        }

        /// <summary>Forgets leftover work and the counters (new game).</summary>
        public void Reset(long startMinute)
        {
            _leftoverWork.Clear();
            LastMinute = startMinute;
            MinedKilograms = 0;
            IsStorageFull = false;
        }

        private long MineVein(GameId veinId)
        {
            if (!_veins.TryGet(veinId, out OreVeinState vein) || !vein.CanMine)
            {
                return 0;
            }
            long team = TeamPermille(vein);
            if (team <= 0)
            {
                return 0;
            }
            long work = LeftoverWork(veinId) + MiningCalculator.WorkUnitsPerMinuteForTeam(_rates, team);
            long kilograms = work / MiningCalculator.WorkUnitsPerKilogram;
            _leftoverWork[veinId] = work % MiningCalculator.WorkUnitsPerKilogram;
            if (kilograms <= 0)
            {
                return 0;
            }

            kilograms = MiningCalculator.LimitToRemaining(kilograms, vein.RemainingKilograms);
            GameId store = OreStorageId;
            long space = _inventory.Holds(store, ResourceType.RawOre) ? _inventory.GetFreeSpace(store, ResourceType.RawOre) : 0;
            if (space < kilograms)
            {
                IsStorageFull = true;
                kilograms = Math.Max(0, space);
            }
            if (kilograms <= 0)
            {
                return 0;
            }

            // Take from the vein only after checking the storage has room, so the add below cannot fail.
            VeinResult mined = _veins.TryMineOre(veinId, kilograms, _newBatchId(), out OreBatch batch);
            if (mined != VeinResult.Success)
            {
                return 0;
            }
            InventoryResult added = _inventory.TryAddOre(_newTransactionId(), store, ResourceType.RawOre, batch, Reason);
            if (added != InventoryResult.Success)
            {
                GameLog.Error(LogCategory, "Mined " + batch.Kilograms + " kg from " + veinId + " but the storage refused it: " + added + ".");
                return 0;
            }
            if (vein.IsDepleted)
            {
                _leftoverWork.Remove(veinId);
            }
            return batch.Kilograms;
        }
    }
}
