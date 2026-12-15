using System;
using System.Collections.Generic;
using GoldMineFrontier.AI;
using GoldMineFrontier.Core;
using GoldMineFrontier.Data;
using GoldMineFrontier.Economy;
using UnityEngine;

namespace GoldMineFrontier.Vehicles
{
    /// <summary>
    /// The owned equipment and the only place that changes it (STEP 069, ISaveable "vehicles.fleet"). Developer decisions:
    /// - new equipment comes with a full fuel tank — a storage made for it in the central inventory (fuel, and a truck's load);
    /// - work states Parked · Moving · Working · OutOfFuel · Broken; Parked/Moving/Working change among themselves, any state can become
    ///   OutOfFuel or Broken, and those two go back to Parked (after refuelling / repair, STEP 075);
    /// - loading keeps position, durability, operator, fuel; Moving and Working become Parked, OutOfFuel and Broken stay.
    /// Buying (paying, STEP 070) wraps <see cref="TryAdd"/>. A refused request changes nothing.
    /// (보유 장비 목록: 추가(연료 가득 저장소)·상태·위치·내구도·운전원·업그레이드 변경과 저장)
    /// </summary>
    public sealed class EquipmentFleet : ISaveable
    {
        private const string LogCategory = "Vehicles";

        /// <summary>Fine durability units per point (durability goes down by small steps every game minute, STEP 075).</summary>
        public const long DurabilityScale = 10_000;

        /// <summary>Highest upgrade level (STEP 097: see <see cref="EquipmentUpgrades"/>).</summary>
        public const int MaxUpgradeLevel = 3;

        /// <summary>Most machines one mine can own.</summary>
        public const int MaxEquipment = 100;

        /// <summary>Furthest position from the centre, metres.</summary>
        public const float MaxCoordinate = 10_000f;

        private readonly EventBus _events;
        private readonly EquipmentModels _models;
        private readonly Inventory _inventory;
        private readonly Func<GameId> _newEquipmentId;
        private readonly List<GameId> _ids = new List<GameId>();
        private EntityRegistry<EquipmentState> _equipment = new EntityRegistry<EquipmentState>(EntityKind.Equipment);

        public EquipmentFleet(EventBus events, EquipmentModels models, Inventory inventory, Func<GameId> newEquipmentId)
        {
            _events = events;
            _models = models ?? throw new ArgumentNullException(nameof(models));
            _inventory = inventory ?? throw new ArgumentNullException(nameof(inventory));
            _newEquipmentId = newEquipmentId ?? throw new ArgumentNullException(nameof(newEquipmentId));
        }

        public string SaveKey => "vehicles.fleet";

        public int SaveDataVersion => 1;

        public int Count => _ids.Count;

        /// <summary>Equipment ids in the order they were added.</summary>
        public IReadOnlyList<GameId> EquipmentIds => _ids;

        public bool Contains(GameId equipmentId) => _equipment.Contains(equipmentId);

        public bool TryGet(GameId equipmentId, out EquipmentState equipment) => _equipment.TryGet(equipmentId, out equipment);

        /// <summary>The allowed work-state changes (developer decision).</summary>
        internal static StateMachine<EquipmentWorkState> NewMachine(EquipmentWorkState start)
        {
            var machine = new StateMachine<EquipmentWorkState>(start)
                .Allow(EquipmentWorkState.Parked, EquipmentWorkState.Moving, EquipmentWorkState.Working)
                .Allow(EquipmentWorkState.Moving, EquipmentWorkState.Parked, EquipmentWorkState.Working)
                .Allow(EquipmentWorkState.Working, EquipmentWorkState.Parked, EquipmentWorkState.Moving)
                .Allow(EquipmentWorkState.OutOfFuel, EquipmentWorkState.Parked, EquipmentWorkState.Broken)
                .Allow(EquipmentWorkState.Broken, EquipmentWorkState.Parked);
            foreach (EquipmentWorkState from in new[] { EquipmentWorkState.Parked, EquipmentWorkState.Moving, EquipmentWorkState.Working })
            {
                machine.Allow(from, EquipmentWorkState.OutOfFuel, EquipmentWorkState.Broken);
            }
            return machine;
        }

        /// <summary>True when the change is allowed by the work-state rules.</summary>
        public static bool IsAllowed(EquipmentWorkState from, EquipmentWorkState to) => NewMachine(from).IsAllowed(from, to);

        // ---------- Reading ----------

        /// <summary>Fuel in the tank, mL (0 for unknown equipment).</summary>
        public long FuelMilliliters(GameId equipmentId) =>
            TryGet(equipmentId, out EquipmentState e) ? _inventory.GetAmount(e.TankStorageId, ResourceType.Fuel) : 0;

        /// <summary>Tank size, mL (0 for unknown equipment).</summary>
        public long FuelCapacityMilliliters(GameId equipmentId) =>
            TryGet(equipmentId, out EquipmentState e) ? _inventory.GetCapacity(e.TankStorageId, ResourceType.Fuel) : 0;

        /// <summary>A truck's load (raw ore, kg; 0 for unknown equipment or a machine without a load space) — STEP 073.</summary>
        public long LoadKilograms(GameId equipmentId) =>
            TryGet(equipmentId, out EquipmentState e) ? _inventory.GetAmount(e.TankStorageId, ResourceType.RawOre) : 0;

        /// <summary>Load space, kg (0 for a machine that carries nothing) — STEP 073.</summary>
        public long LoadCapacityKilograms(GameId equipmentId) =>
            TryGet(equipmentId, out EquipmentState e) ? _inventory.GetCapacity(e.TankStorageId, ResourceType.RawOre) : 0;

        /// <summary>
        /// True when the storage is a machine's own storage (fuel tank and truck bed) — STEP 073: the top bar leaves these out
        /// of its ore total (developer decision).
        /// </summary>
        public bool IsMachineStorage(GameId storageId)
        {
            if (!storageId.IsValid)
            {
                return false;
            }
            foreach (GameId id in _ids)
            {
                if (_equipment.TryGet(id, out EquipmentState e) && e.TankStorageId == storageId)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>Full durability of a model, fine units.</summary>
        public static long FullDurabilityFine(EquipmentDefinition model) => model.MaxDurability * DurabilityScale;

        // ---------- Changing ----------

        /// <summary>
        /// Adds a new machine of <paramref name="modelId"/> at (x, z) facing <paramref name="heading"/>: full durability, no operator,
        /// Parked, upgrade 0, and a new storage in the central inventory with a full fuel tank (trucks: also an empty load space).
        /// Refused (nothing made) for an unknown model, a bad position, a full fleet, a bad id or when the storage cannot be made.
        /// </summary>
        public EquipmentResult TryAdd(string modelId, float x, float z, float heading, out GameId equipmentId)
        {
            equipmentId = GameId.None;
            EquipmentDefinition model = _models.FindCard(modelId);
            if (model == null)
            {
                return Refuse(EquipmentResult.UnknownModel, "add unknown model '" + modelId + "'");
            }
            if (!IsValidPosition(x, z, heading))
            {
                return Refuse(EquipmentResult.InvalidValue, "add " + modelId + " at a bad position");
            }
            if (_ids.Count >= MaxEquipment)
            {
                return Refuse(EquipmentResult.FleetFull, "add " + modelId + ": already " + MaxEquipment + " machines");
            }
            GameId id = _newEquipmentId();
            if (!id.IsValid || id.Kind != EntityKind.Equipment || _equipment.Contains(id))
            {
                return Refuse(EquipmentResult.InvalidId, "add " + modelId + " with id " + id);
            }
            long tank = model.FuelTankMilliliters;
            var setup = new StorageSetup(model.DisplayName + " " + id).Holds(ResourceType.Fuel, tank, tank);
            if (model.CapacityKilograms > 0)
            {
                setup.Holds(ResourceType.RawOre, model.CapacityKilograms);
            }
            if (!_inventory.TryCreateStorage(setup, out GameId storageId))
            {
                return Refuse(EquipmentResult.StorageFailed, "add " + modelId + ": its tank storage could not be made");
            }
            var equipment = new EquipmentState(id, model, storageId, FullDurabilityFine(model), GameId.None, EquipmentWorkState.Parked,
                x, z, heading, 0);
            _equipment.TryAdd(equipment, out _);
            _ids.Add(id);
            equipmentId = id;
            GameLog.Info(LogCategory, "Added " + model.DisplayName + " (" + id + ") with a full tank (" + ResourceUnits.Format(ResourceType.Fuel, tank) + ").");
            Publish(equipment, EquipmentChange.Added);
            return EquipmentResult.Success;
        }

        /// <summary>Changes the work state when the rules allow it. Already in that state = NotAllowed (no event).</summary>
        public EquipmentResult TryChangeState(GameId equipmentId, EquipmentWorkState to)
        {
            if (!TryGet(equipmentId, out EquipmentState e))
            {
                return EquipmentResult.UnknownEquipment;
            }
            if (!e.Machine.TryChange(to))
            {
                return Refuse(EquipmentResult.NotAllowed, "change " + equipmentId + " from " + e.WorkState + " to " + to);
            }
            Publish(e, EquipmentChange.StateChanged);
            return EquipmentResult.Success;
        }

        /// <summary>Moves the machine (metres on the ground, heading 0..360). Same place = Success without event.</summary>
        public EquipmentResult TryMove(GameId equipmentId, float x, float z, float heading)
        {
            if (!TryGet(equipmentId, out EquipmentState e))
            {
                return EquipmentResult.UnknownEquipment;
            }
            if (!IsValidPosition(x, z, heading))
            {
                return EquipmentResult.InvalidValue;
            }
            if (e.X == x && e.Z == z && e.Heading == heading)
            {
                return EquipmentResult.Success;
            }
            e.SetPosition(x, z, heading);
            Publish(e, EquipmentChange.Moved);
            return EquipmentResult.Success;
        }

        /// <summary>
        /// Raises (positive) or lowers (negative) durability in fine units, kept within 0..full. 0 is refused. Hitting a limit stops there;
        /// no event when nothing changes. (What happens at 0 is decided in STEP 075.)
        /// </summary>
        public EquipmentResult TryChangeDurability(GameId equipmentId, long deltaFine)
        {
            if (!TryGet(equipmentId, out EquipmentState e))
            {
                return EquipmentResult.UnknownEquipment;
            }
            if (deltaFine == 0)
            {
                return EquipmentResult.InvalidValue;
            }
            long full = FullDurabilityFine(e.Model);
            long next = deltaFine > 0 ? (deltaFine >= full - e.DurabilityFine ? full : e.DurabilityFine + deltaFine)
                : (-deltaFine >= e.DurabilityFine ? 0 : e.DurabilityFine + deltaFine);
            if (next != e.DurabilityFine)
            {
                e.SetDurability(next);
                Publish(e, EquipmentChange.DurabilityChanged);
            }
            return EquipmentResult.Success;
        }

        /// <summary>Sets the operator (a Worker id) or clears it (GameId.None). Who may drive is checked by the worker side (STEP 072).</summary>
        public EquipmentResult TrySetOperator(GameId equipmentId, GameId workerId)
        {
            if (!TryGet(equipmentId, out EquipmentState e))
            {
                return EquipmentResult.UnknownEquipment;
            }
            if (workerId != GameId.None && (!workerId.IsValid || workerId.Kind != EntityKind.Worker))
            {
                return EquipmentResult.InvalidId;
            }
            if (e.OperatorId == workerId)
            {
                return EquipmentResult.Success;
            }
            e.SetOperator(workerId);
            Publish(e, EquipmentChange.OperatorChanged);
            return EquipmentResult.Success;
        }

        /// <summary>Sets the upgrade level, 0..<see cref="MaxUpgradeLevel"/>.</summary>
        public EquipmentResult TrySetUpgrade(GameId equipmentId, int level)
        {
            if (!TryGet(equipmentId, out EquipmentState e))
            {
                return EquipmentResult.UnknownEquipment;
            }
            if (level < 0 || level > MaxUpgradeLevel)
            {
                return EquipmentResult.InvalidValue;
            }
            if (e.UpgradeLevel == level)
            {
                return EquipmentResult.Success;
            }
            e.SetUpgrade(level);
            Publish(e, EquipmentChange.Upgraded);
            return EquipmentResult.Success;
        }

        public static bool IsValidPosition(float x, float z, float heading) =>
            IsFinite(x) && IsFinite(z) && IsFinite(heading) && Math.Abs(x) <= MaxCoordinate && Math.Abs(z) <= MaxCoordinate
            && heading >= 0f && heading < 360f;

        private static bool IsFinite(float v) => !float.IsNaN(v) && !float.IsInfinity(v);

        private void Publish(EquipmentState e, EquipmentChange change)
        {
            _events?.Publish(new EquipmentChangedEvent(e.Id, change, e.WorkState));
        }

        private static EquipmentResult Refuse(EquipmentResult result, string what)
        {
            GameLog.Warning(LogCategory, "Refused to " + what + ": " + result + ".");
            return result;
        }

        // ---------- Saving (ISaveable) ----------

        public string CaptureJson()
        {
            var data = new EquipmentFleetSaveData();
            foreach (GameId id in _ids)
            {
                _equipment.TryGet(id, out EquipmentState e);
                data.equipment.Add(new EquipmentSaveData
                {
                    id = id.Value,
                    modelId = e.DefinitionId,
                    tankStorageId = e.TankStorageId.Value,
                    durabilityFine = e.DurabilityFine,
                    operatorId = e.OperatorId.IsValid ? e.OperatorId.Value : 0,
                    state = (int)e.WorkState,
                    x = e.X,
                    z = e.Z,
                    heading = e.Heading,
                    upgradeLevel = e.UpgradeLevel,
                });
            }
            return JsonUtility.ToJson(data);
        }

        public bool TryValidateJson(string json, int version, out string error) => TryParse(json, version, out _, out error);

        /// <summary>Restores the fleet (developer decision: same place; Moving and Working become Parked; OutOfFuel and Broken stay). No events.</summary>
        public void RestoreJson(string json, int version)
        {
            if (!TryParse(json, version, out EquipmentFleetSaveData data, out string error))
            {
                throw new InvalidOperationException("RestoreJson called with invalid data: " + error);
            }
            Clear();
            foreach (EquipmentSaveData saved in data.equipment)
            {
                var state = (EquipmentWorkState)saved.state;
                if (state == EquipmentWorkState.Moving || state == EquipmentWorkState.Working)
                {
                    state = EquipmentWorkState.Parked;
                }
                var e = new EquipmentState(new GameId(EntityKind.Equipment, saved.id), _models.FindCard(saved.modelId),
                    new GameId(EntityKind.Storage, saved.tankStorageId), saved.durabilityFine,
                    saved.operatorId > 0 ? new GameId(EntityKind.Worker, saved.operatorId) : GameId.None, state,
                    saved.x, saved.z, saved.heading, saved.upgradeLevel);
                _equipment.TryAdd(e, out _);
                _ids.Add(e.Id);
            }
        }

        public void ResetToNewGame() => Clear();

        // The registry never reuses removed ids, so start a fresh one instead of removing.
        private void Clear()
        {
            _ids.Clear();
            _equipment = new EntityRegistry<EquipmentState>(EntityKind.Equipment);
        }

        private bool TryParse(string json, int version, out EquipmentFleetSaveData data, out string error)
        {
            data = null;
            if (version != SaveDataVersion)
            {
                error = "Unsupported equipment data version " + version + " (this game reads " + SaveDataVersion + ").";
                return false;
            }
            if (string.IsNullOrWhiteSpace(json))
            {
                error = "Equipment data is empty.";
                return false;
            }
            try
            {
                data = JsonUtility.FromJson<EquipmentFleetSaveData>(json);
            }
            catch (ArgumentException e)
            {
                error = "Equipment data is not valid JSON: " + e.Message;
                return false;
            }
            if (data == null)
            {
                error = "Equipment data is missing.";
                return false;
            }
            data.equipment = data.equipment ?? new List<EquipmentSaveData>();
            if (data.equipment.Count > MaxEquipment)
            {
                error = "Too many machines (" + data.equipment.Count + ").";
                return false;
            }
            var ids = new HashSet<long>();
            var tanks = new HashSet<long>();
            foreach (EquipmentSaveData s in data.equipment)
            {
                if (s == null)
                {
                    error = "An equipment entry is empty.";
                    return false;
                }
                if (s.id <= 0 || !ids.Add(s.id))
                {
                    error = "Equipment id " + s.id + " is invalid or used twice.";
                    return false;
                }
                EquipmentDefinition model = _models.FindCard(s.modelId);
                if (model == null)
                {
                    error = "Equipment " + s.id + " uses an unknown model '" + s.modelId + "'.";
                    return false;
                }
                if (s.tankStorageId <= 0 || !tanks.Add(s.tankStorageId))
                {
                    error = "Equipment " + s.id + " tank storage " + s.tankStorageId + " is invalid or shared.";
                    return false;
                }
                if (s.durabilityFine < 0 || s.durabilityFine > FullDurabilityFine(model))
                {
                    error = "Equipment " + s.id + " durability " + s.durabilityFine + " is out of range.";
                    return false;
                }
                if (s.operatorId < 0 || s.state < (int)EquipmentWorkState.Parked || s.state > (int)EquipmentWorkState.Broken)
                {
                    error = "Equipment " + s.id + " operator " + s.operatorId + " or state " + s.state + " is invalid.";
                    return false;
                }
                if (!IsValidPosition(s.x, s.z, s.heading) || s.upgradeLevel < 0 || s.upgradeLevel > MaxUpgradeLevel)
                {
                    error = "Equipment " + s.id + " position or upgrade level is out of range.";
                    return false;
                }
            }
            error = null;
            return true;
        }
    }
}
