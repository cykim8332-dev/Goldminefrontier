using System.Collections.Generic;
using GoldMineFrontier.AI;
using GoldMineFrontier.Core;
using GoldMineFrontier.Data;
using UnityEngine;

namespace GoldMineFrontier.Vehicles
{
    /// <summary>
    /// Puts owned machines into the mine (STEP 071): one <see cref="EquipmentView"/> per machine in the fleet, never two, at the
    /// machine's saved position and heading. Follows <see cref="EquipmentChangedEvent"/> (Added → appears) and, at start and
    /// whenever the fleet was replaced without events (new game, loading a save), matches the fleet again.
    /// Moving the machines is the job of the worker-side EquipmentWorkController (it knows the veins).
    /// (보유 장비를 광산에 내보냄. Fleet의 장비마다 정확히 하나, 저장된 위치·방향에)
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class EquipmentSpawner : MonoBehaviour
    {
        private const string LogCategory = "Vehicles";

        [Tooltip("Prefab for excavators (Prefabs/Vehicles/Excavator).")]
        [SerializeField] private EquipmentView _excavatorPrefab;

        [Tooltip("Prefab for dump trucks (Prefabs/Vehicles/DumpTruck).")]
        [SerializeField] private EquipmentView _truckPrefab;

        private readonly Dictionary<GameId, EquipmentView> _views = new Dictionary<GameId, EquipmentView>();
        private readonly List<GameId> _scratch = new List<GameId>();
        private EventBus _events;

        /// <summary>Number of machines in the mine now.</summary>
        public int Count => _views.Count;

        /// <summary>Every machine in the mine (no copy; do not add or remove while looping).</summary>
        public IReadOnlyCollection<EquipmentView> Views => _views.Values;

        public EquipmentView ExcavatorPrefab => _excavatorPrefab;

        public EquipmentView TruckPrefab => _truckPrefab;

        private static EquipmentFleet Fleet => VehicleSystem.Current != null ? VehicleSystem.Current.Fleet : null;

        private void Start()
        {
            if (_excavatorPrefab == null || _truckPrefab == null)
            {
                GameLog.Error(LogCategory, "EquipmentSpawner needs the excavator and truck prefabs; bought machines will not appear.", this);
                return;
            }
            _events = GameBootstrap.Instance != null ? GameBootstrap.Instance.Events : null;
            _events?.Subscribe<EquipmentChangedEvent>(OnEquipmentChanged);
            _events?.Subscribe<GameStateRestoredEvent>(OnRestored);
            Sync();
        }

        private void OnDestroy()
        {
            _events?.Unsubscribe<EquipmentChangedEvent>(OnEquipmentChanged);
            _events?.Unsubscribe<GameStateRestoredEvent>(OnRestored);
            _events = null;
        }

        /// <summary>A save was loaded (STEP 107): every machine is made again from the restored data (at its starting place).</summary>
        private void OnRestored(GameStateRestoredEvent e)
        {
            _scratch.Clear();
            _scratch.AddRange(_views.Keys);
            foreach (GameId id in _scratch)
            {
                Despawn(id);
            }
            Sync();
        }

        private void LateUpdate()
        {
            EquipmentFleet fleet = Fleet;
            if (_events != null && fleet != null && (fleet.Count != _views.Count || IsStale(fleet)))
            {
                Sync();
            }
        }

        /// <summary>The object of a machine, if it is in the mine.</summary>
        public bool TryGetView(GameId equipmentId, out EquipmentView view)
        {
            if (_views.TryGetValue(equipmentId, out view) && view != null)
            {
                return true;
            }
            view = null;
            return false;
        }

        /// <summary>Makes the objects match the fleet: one for every owned machine (made again after loading), none for others.</summary>
        public void Sync()
        {
            EquipmentFleet fleet = Fleet;
            _scratch.Clear();
            foreach (KeyValuePair<GameId, EquipmentView> pair in _views)
            {
                if (pair.Value == null || fleet == null || !fleet.TryGet(pair.Key, out EquipmentState state) || state != pair.Value.State)
                {
                    _scratch.Add(pair.Key);
                }
            }
            foreach (GameId id in _scratch)
            {
                Despawn(id);
            }
            if (fleet == null)
            {
                return;
            }
            foreach (GameId id in fleet.EquipmentIds)
            {
                Spawn(id);
            }
        }

        // The fleet was replaced (load, new game) when an object still points at an old entry.
        private bool IsStale(EquipmentFleet fleet)
        {
            foreach (KeyValuePair<GameId, EquipmentView> pair in _views)
            {
                if (pair.Value == null || !fleet.TryGet(pair.Key, out EquipmentState state) || state != pair.Value.State)
                {
                    return true;
                }
            }
            return false;
        }

        private void OnEquipmentChanged(EquipmentChangedEvent e)
        {
            if (e.Change == EquipmentChange.Added)
            {
                Spawn(e.EquipmentId);
            }
        }

        private void Spawn(GameId equipmentId)
        {
            if (_views.ContainsKey(equipmentId))
            {
                return; // never two objects for one machine
            }
            EquipmentFleet fleet = Fleet;
            if (fleet == null || !fleet.TryGet(equipmentId, out EquipmentState state))
            {
                return;
            }
            EquipmentView prefab = state.Model != null && state.Model.Category == EquipmentCategory.Excavator ? _excavatorPrefab : _truckPrefab;
            if (prefab == null)
            {
                return;
            }
            Vector3 position = new Vector3(state.X, transform.position.y, state.Z);
            NavMap map = NavMap.Current;
            if (map != null && map.TrySnap(position, out Vector3 walkable))
            {
                position = walkable;
            }
            EquipmentView view = Instantiate(prefab, position, Quaternion.Euler(0f, state.Heading, 0f), transform);
            view.Bind(state);
            _views.Add(equipmentId, view);
        }

        private void Despawn(GameId equipmentId)
        {
            if (_views.TryGetValue(equipmentId, out EquipmentView view) && view != null)
            {
                view.gameObject.SetActive(false);
                Destroy(view.gameObject);
            }
            _views.Remove(equipmentId);
        }
    }
}
