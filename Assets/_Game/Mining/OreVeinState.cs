using System;
using System.Collections.Generic;
using GoldMineFrontier.Core;
using GoldMineFrontier.Data;

namespace GoldMineFrontier.Mining
{
    /// <summary>
    /// The changing state of one ore vein during play (STEP 046): ore left, ore taken so far, workers on it,
    /// and whether the player stopped it. Fixed values (grade, hardness, worker limit) come from its card.
    /// Read it freely; change it only through <see cref="OreVeins"/>, which checks every request and publishes events.
    /// (광맥 하나의 플레이 중 상태: 남은 매장량, 캔 양, 작업자, 멈춤 여부. 변경은 OreVeins를 통해서만)
    /// </summary>
    public sealed class OreVeinState : EntityState
    {
        private readonly List<GameId> _workers = new List<GameId>();

        internal OreVeinState(GameId id, string siteKey, OreVeinDefinition definition, long initialReserveKilograms,
            long remainingKilograms, long producedKilograms, bool stopped)
            : base(id, definition != null ? definition.DefinitionId : null)
        {
            if (id.Kind != EntityKind.OreVein)
            {
                throw new ArgumentException("An ore vein needs an OreVein id, got " + id + ".", nameof(id));
            }
            SiteKey = siteKey;
            Definition = definition;
            InitialReserveKilograms = initialReserveKilograms;
            RemainingKilograms = remainingKilograms;
            ProducedKilograms = producedKilograms;
            IsStopped = stopped;
        }

        /// <summary>Map place of this vein (STEP 047); the scene's OreVeinView with the same key shows it.</summary>
        public string SiteKey { get; }

        /// <summary>The vein card (read-only settings).</summary>
        public OreVeinDefinition Definition { get; }

        public string DisplayName => Definition.DisplayName;

        /// <summary>Ore in the vein when it was created, kg. Remaining + Produced always equals this.</summary>
        public long InitialReserveKilograms { get; }

        /// <summary>Ore still in the vein, kg (never negative).</summary>
        public long RemainingKilograms { get; private set; }

        /// <summary>All ore taken from this vein so far, kg.</summary>
        public long ProducedKilograms { get; private set; }

        public OreGrade Grade => Definition.GoldGrade;
        public int RockHardness => Definition.RockHardness;
        public int MiningDifficulty => Definition.MiningDifficulty;
        public int MaxWorkers => Definition.MaxWorkers;

        /// <summary>All gold in the vein at the start, mg (initial reserve × grade, rounded down).</summary>
        public long InitialGoldMilligrams => Grade.TryGoldIn(InitialReserveKilograms, out long mg) ? mg : 0;

        /// <summary>
        /// Gold in all ore taken so far, mg (STEP 050): gold of the produced total, rounded down once. Each mined batch gets
        /// the difference of this before and after, so the batches always add up to exactly this.
        /// </summary>
        public long ProducedGoldMilligrams => Grade.TryGoldIn(ProducedKilograms, out long mg) ? mg : 0;

        /// <summary>Gold still in the vein, mg: initial − produced, so initial = produced + remaining exactly.</summary>
        public long RemainingGoldMilligrams => InitialGoldMilligrams - ProducedGoldMilligrams;

        /// <summary>True when the player stopped mining here (developer decision: stop/resume).</summary>
        public bool IsStopped { get; private set; }

        /// <summary>True when no ore is left. A depleted vein stays in the list with its history (developer decision).</summary>
        public bool IsDepleted => RemainingKilograms == 0;

        /// <summary>Ore can be taken now: not stopped and not depleted.</summary>
        public bool CanMine => !IsStopped && !IsDepleted;

        /// <summary>Workers on this vein (Worker ids), in the order they joined.</summary>
        public IReadOnlyList<GameId> WorkerIds => _workers;

        public int WorkerCount => _workers.Count;

        /// <summary>Another worker may join (below the card's limit and not depleted).</summary>
        public bool HasFreeWorkerSlot => !IsDepleted && _workers.Count < MaxWorkers;

        public bool HasWorker(GameId workerId) => _workers.Contains(workerId);

        /// <summary>The excavator working this vein (STEP 071, developer decision: one per vein, beside the miners), or None.</summary>
        public GameId EquipmentId { get; private set; }

        public bool HasEquipment => EquipmentId.IsValid;

        // ---------- Changes (only OreVeins calls these, after checking the request) ----------

        internal void Take(long kilograms)
        {
            RemainingKilograms -= kilograms;
            ProducedKilograms += kilograms;
        }

        internal void SetStopped(bool stopped) => IsStopped = stopped;

        internal void AddWorker(GameId workerId) => _workers.Add(workerId);

        internal bool RemoveWorker(GameId workerId) => _workers.Remove(workerId);

        internal void SetEquipment(GameId equipmentId) => EquipmentId = equipmentId;
    }
}
