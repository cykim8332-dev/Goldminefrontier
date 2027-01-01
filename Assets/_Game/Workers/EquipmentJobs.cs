using System;
using GoldMineFrontier.Core;
using GoldMineFrontier.Data;
using GoldMineFrontier.Mining;
using GoldMineFrontier.Vehicles;

namespace GoldMineFrontier.Workers
{
    /// <summary>
    /// Sends excavators to ore veins and calls them back (STEP 071) — the only place a machine gets or loses a vein job.
    /// Vehicles and Mining may not use each other (PROJECT_STRUCTURE 4), so this worker-side class links them: the vein keeps the
    /// excavator's id (<see cref="OreVeins.TryAddEquipment"/>, saved with the vein), the fleet keeps the machine's state.
    /// Developer decisions: one excavator per vein, beside the miners; until operators come (STEP 072) it digs at its card rate
    /// without one. A depleted vein, or a machine that broke down or ran dry, lets its excavator go. The scene's
    /// EquipmentWorkController drives the machines to match (to the vein → Working; no job → back to a parking spot).
    /// (굴착기 광맥 배정·회수의 유일한 곳: 광맥마다 1대, 고갈·고장·연료 없음이면 해제, 작업 중일 때만 채굴 속도)
    /// </summary>
    public sealed class EquipmentJobs : IDisposable
    {
        private const string LogCategory = "Vehicles";

        private readonly OreVeins _veins;
        private readonly EquipmentFleet _fleet;
        private readonly EquipmentModels _models;
        private readonly EventBus _events;

        public EquipmentJobs(OreVeins veins, EquipmentFleet fleet, EquipmentModels models, EventBus events)
        {
            _veins = veins ?? throw new ArgumentNullException(nameof(veins));
            _fleet = fleet ?? throw new ArgumentNullException(nameof(fleet));
            _models = models ?? throw new ArgumentNullException(nameof(models));
            _events = events;
            _events?.Subscribe<VeinChangedEvent>(OnVeinChanged);
            _events?.Subscribe<EquipmentChangedEvent>(OnEquipmentChanged);
            ResetToVeins();
        }

        public void Dispose()
        {
            _events?.Unsubscribe<VeinChangedEvent>(OnVeinChanged);
            _events?.Unsubscribe<EquipmentChangedEvent>(OnEquipmentChanged);
        }

        /// <summary>True for an owned machine whose model is an excavator.</summary>
        public bool IsExcavator(GameId equipmentId) =>
            _fleet.TryGet(equipmentId, out EquipmentState e) && e.Model != null && e.Model.Category == EquipmentCategory.Excavator;

        /// <summary>The vein an excavator works, or None.</summary>
        public GameId FindVeinOf(GameId equipmentId) => _veins.FindVeinOfEquipment(equipmentId);

        /// <summary>The excavator of a vein, or None.</summary>
        public GameId FindExcavatorOn(GameId veinId) => _veins.TryGet(veinId, out OreVeinState vein) ? vein.EquipmentId : GameId.None;

        /// <summary>True when the machine can run (not out of fuel, not broken).</summary>
        public static bool CanRun(EquipmentWorkState state) =>
            state != EquipmentWorkState.OutOfFuel && state != EquipmentWorkState.Broken;

        /// <summary>An excavator with no vein that can run — a parked one first — or None.</summary>
        public GameId FindFreeExcavator()
        {
            GameId moving = GameId.None;
            for (int k = 0; k < _fleet.EquipmentIds.Count; k++)
            {
                GameId id = _fleet.EquipmentIds[k];
                if (!IsExcavator(id) || FindVeinOf(id).IsValid || !_fleet.TryGet(id, out EquipmentState e) || !CanRun(e.WorkState))
                {
                    continue;
                }
                if (e.WorkState == EquipmentWorkState.Parked)
                {
                    return id;
                }
                if (!moving.IsValid)
                {
                    moving = id; // still driving back; it can turn around
                }
            }
            return moving;
        }

        /// <summary>What <see cref="TrySend(GameId, out GameId)"/> would answer now, without changing anything (for the button).</summary>
        public EquipmentJobResult CheckSend(GameId veinId)
        {
            EquipmentJobResult vein = CheckVein(veinId);
            if (vein != EquipmentJobResult.Success)
            {
                return vein;
            }
            return FindFreeExcavator().IsValid ? EquipmentJobResult.Success : EquipmentJobResult.NoFreeExcavator;
        }

        /// <summary>Sends a free excavator (<see cref="FindFreeExcavator"/>) to the vein.</summary>
        public EquipmentJobResult TrySend(GameId veinId, out GameId equipmentId)
        {
            equipmentId = GameId.None;
            EquipmentJobResult check = CheckSend(veinId);
            if (check != EquipmentJobResult.Success)
            {
                return check;
            }
            GameId free = FindFreeExcavator();
            EquipmentJobResult result = TrySend(veinId, free);
            if (result == EquipmentJobResult.Success)
            {
                equipmentId = free;
            }
            return result;
        }

        /// <summary>Sends this excavator to the vein. Refused when the vein cannot take one or the machine cannot go.</summary>
        public EquipmentJobResult TrySend(GameId veinId, GameId equipmentId)
        {
            EquipmentJobResult vein = CheckVein(veinId);
            if (vein != EquipmentJobResult.Success)
            {
                return vein;
            }
            if (!_fleet.TryGet(equipmentId, out EquipmentState e))
            {
                return EquipmentJobResult.UnknownEquipment;
            }
            if (!IsExcavator(equipmentId))
            {
                return EquipmentJobResult.NotExcavator;
            }
            if (FindVeinOf(equipmentId).IsValid)
            {
                return EquipmentJobResult.EquipmentBusy;
            }
            if (!CanRun(e.WorkState))
            {
                return EquipmentJobResult.EquipmentUnavailable;
            }
            VeinResult added = _veins.TryAddEquipment(veinId, equipmentId);
            if (added != VeinResult.Success)
            {
                GameLog.Warning(LogCategory, "Could not send " + equipmentId + " to " + veinId + ": " + added + ".");
                return added == VeinResult.Depleted ? EquipmentJobResult.VeinDepleted : EquipmentJobResult.VeinHasExcavator;
            }
            GameLog.Info(LogCategory, e.Model.DisplayName + " (" + equipmentId + ") sent to " + VeinName(veinId) + ".");
            return EquipmentJobResult.Success;
        }

        /// <summary>Calls the vein's excavator back (it drives to a free parking spot).</summary>
        public EquipmentJobResult TryRecall(GameId veinId)
        {
            if (!_veins.TryGet(veinId, out OreVeinState vein))
            {
                return EquipmentJobResult.UnknownVein;
            }
            if (!vein.HasEquipment)
            {
                return EquipmentJobResult.NotAssigned;
            }
            GameId equipmentId = vein.EquipmentId;
            _veins.TryRemoveEquipment(veinId, equipmentId);
            GameLog.Info(LogCategory, equipmentId + " called back from " + vein.DisplayName + ".");
            return EquipmentJobResult.Success;
        }

        /// <summary>
        /// STEP 072: how well a machine's operator drives it now, permille of the card rate (developer decisions: 0 without an
        /// operator aboard and Driving; otherwise the card's technique efficiency × the operator's fatigue speed). Set by the
        /// worker system; null = every machine works at its card rate (used before operators existed and by older tests).
        /// </summary>
        public Func<GameId, int> OperatorPermille { get; set; }

        /// <summary>
        /// How fast an excavator digs now, kg per game hour before the vein's hardness — the production hook (STEP 071). Only an
        /// excavator that is Working at its vein digs; STEP 072: × its operator's efficiency (<see cref="OperatorPermille"/>).
        /// </summary>
        public long KilogramsPerHour(GameId equipmentId)
        {
            if (!_fleet.TryGet(equipmentId, out EquipmentState e) || e.WorkState != EquipmentWorkState.Working
                || !IsExcavator(equipmentId) || !FindVeinOf(equipmentId).IsValid)
            {
                return 0;
            }
            if (!_models.TryGetStats(e.DefinitionId, out EquipmentStats stats))
            {
                return 0;
            }
            int permille = OperatorPermille != null ? OperatorPermille(equipmentId) : EquipmentStats.FullPermille;
            // STEP 097: each upgrade level digs 20% more.
            return permille <= 0 ? 0 : EquipmentUpgrades.Boosted(stats.WorkKilogramsPerHour, e.UpgradeLevel) * permille / EquipmentStats.FullPermille;
        }

        /// <summary>
        /// Drops vein jobs that no longer fit (after loading, a new game): a machine that is not an owned excavator, or one that
        /// cannot run. Returns how many were dropped.
        /// </summary>
        public int ResetToVeins()
        {
            int dropped = 0;
            foreach (GameId veinId in _veins.VeinIds)
            {
                if (!_veins.TryGet(veinId, out OreVeinState vein) || !vein.HasEquipment)
                {
                    continue;
                }
                GameId id = vein.EquipmentId;
                bool keep = IsExcavator(id) && _fleet.TryGet(id, out EquipmentState e) && CanRun(e.WorkState) && !vein.IsDepleted;
                if (!keep && _veins.TryRemoveEquipment(veinId, id) == VeinResult.Success)
                {
                    dropped++;
                }
            }
            return dropped;
        }

        private EquipmentJobResult CheckVein(GameId veinId)
        {
            if (!_veins.TryGet(veinId, out OreVeinState vein))
            {
                return EquipmentJobResult.UnknownVein;
            }
            if (vein.IsDepleted)
            {
                return EquipmentJobResult.VeinDepleted;
            }
            return vein.HasEquipment ? EquipmentJobResult.VeinHasExcavator : EquipmentJobResult.Success;
        }

        private string VeinName(GameId veinId) => _veins.TryGet(veinId, out OreVeinState vein) ? vein.DisplayName : veinId.ToString();

        private void OnVeinChanged(VeinChangedEvent e)
        {
            if (e.Change == VeinChange.Depleted)
            {
                TryRecall(e.VeinId); // developer decision (like miners): a dry vein lets its excavator go
            }
        }

        private void OnEquipmentChanged(EquipmentChangedEvent e)
        {
            if (e.Change == EquipmentChange.StateChanged && !CanRun(e.State))
            {
                GameId veinId = FindVeinOf(e.EquipmentId);
                if (veinId.IsValid)
                {
                    TryRecall(veinId); // broke down or ran dry (STEP 075): it stops working the vein
                }
            }
        }
    }
}
