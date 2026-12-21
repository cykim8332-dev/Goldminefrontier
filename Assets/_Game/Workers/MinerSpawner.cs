using System.Collections.Generic;
using GoldMineFrontier.AI;
using GoldMineFrontier.Core;
using GoldMineFrontier.Data;
using UnityEngine;

namespace GoldMineFrontier.Workers
{
    /// <summary>
    /// Puts hired miners into the mine and takes fired ones out (STEP 062, developer decisions: new miners appear in a row next
    /// to the ore storage; a fired miner disappears at once). One <see cref="MinerView"/> per worker in the roster, never two.
    /// Follows <see cref="WorkerChangedEvent"/> (Added → appear, Removed → gone) and, at start and whenever the roster was
    /// replaced without events (new game, loading a save — STEP 109 calls <see cref="Sync"/>), matches the roster again.
    /// The miners live in the scene; the worker data stays in the <see cref="WorkerRoster"/> (it outlives scene reloads).
    /// (고용된 광부를 광산에 내보내고 해고된 광부를 없앰. 명부의 광부마다 정확히 하나)
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MinerSpawner : MonoBehaviour
    {
        private const string LogCategory = "Workers";

        [Tooltip("The miner prefab (Prefabs/Workers/Miner).")]
        [SerializeField] private MinerView _prefab;

        [Tooltip("Who the miners look like (STEP 114).")]
        [SerializeField] private MinerPeople _people;

        [Tooltip("Center of the spot where new miners line up (next to the ore storage).")]
        [SerializeField] private Transform _spawnPoint;

        [Tooltip("Miners per row at the spawn spot.")]
        [SerializeField, Min(1)] private int _columns = 4;

        [Tooltip("Rows at the spawn spot (columns x rows places; more miners reuse the places).")]
        [SerializeField, Min(1)] private int _rows = 2;

        [Tooltip("Meters between neighboring places.")]
        [SerializeField, Min(0.8f)] private float _spacing = 1.5f;

        // New miners look towards the game's opening view (yaw 45 degrees), so their faces are seen (STEP 114).
        private static readonly Quaternion FacingTheView = Quaternion.Euler(0f, 225f, 0f);

        private readonly Dictionary<GameId, MinerView> _views = new Dictionary<GameId, MinerView>();
        private readonly Dictionary<GameId, int> _places = new Dictionary<GameId, int>();
        private readonly List<GameId> _scratch = new List<GameId>();
        private EventBus _events;

        /// <summary>Number of miners in the mine now.</summary>
        public int Count => _views.Count;

        /// <summary>Number of places at the spawn spot.</summary>
        public int PlaceCount => _columns * _rows;

        public MinerView Prefab => _prefab;

        public MinerPeople People => _people;

        public Transform SpawnPoint => _spawnPoint;

        private static WorkerRoster Roster => WorkerSystem.Current != null ? WorkerSystem.Current.Roster : null;

        private void Start()
        {
            if (_prefab == null || _spawnPoint == null)
            {
                GameLog.Error(LogCategory, "MinerSpawner needs the miner prefab and the spawn point; hired miners will not appear.", this);
                return;
            }
            _events = GameBootstrap.Instance != null ? GameBootstrap.Instance.Events : null;
            _events?.Subscribe<WorkerChangedEvent>(OnWorkerChanged);
            _events?.Subscribe<GameStateRestoredEvent>(OnRestored);
            Sync();
        }

        private void OnDestroy()
        {
            _events?.Unsubscribe<WorkerChangedEvent>(OnWorkerChanged);
            _events?.Unsubscribe<GameStateRestoredEvent>(OnRestored);
            _events = null;
        }

        private void LateUpdate()
        {
            // The roster can be replaced without events (new game, load). A count mismatch means it was; match it again.
            WorkerRoster roster = Roster;
            if (_events != null && roster != null && roster.Count != _views.Count)
            {
                Sync();
            }
        }

        /// <summary>The miner of a worker, if it is in the mine.</summary>
        public bool TryGetMiner(GameId workerId, out MinerView miner)
        {
            if (_views.TryGetValue(workerId, out miner) && miner != null)
            {
                return true;
            }
            miner = null;
            return false;
        }

        /// <summary>Every miner in the mine (a copy).</summary>
        public List<MinerView> GetMiners() => new List<MinerView>(_views.Values);

        /// <summary>Every miner in the mine (no copy; do not add or remove miners while looping).</summary>
        public IReadOnlyCollection<MinerView> Miners => _views.Values;

        /// <summary>
        /// Where a miner waits when it has no job (STEP 064, developer decision: back to its place next to the ore storage).
        /// False when the worker has no miner here.
        /// </summary>
        public bool TryGetHome(GameId workerId, out Vector3 home)
        {
            if (_places.TryGetValue(workerId, out int place))
            {
                home = PlacePosition(place);
                return true;
            }
            home = default;
            return false;
        }

        /// <summary>Where place <paramref name="index"/> of the spawn spot is (rows of <c>columns</c>, centered on the spawn point).</summary>
        public Vector3 PlacePosition(int index)
        {
            int places = PlaceCount;
            int i = ((index % places) + places) % places;
            int column = i % _columns;
            int row = i / _columns;
            Vector3 center = _spawnPoint != null ? _spawnPoint.position : transform.position;
            float x = (column - (_columns - 1) * 0.5f) * _spacing;
            float z = -(row - (_rows - 1) * 0.5f) * _spacing;
            return new Vector3(center.x + x, center.y, center.z + z);
        }

        /// <summary>Makes the miners match the roster: one for every hired worker, none for anybody else.</summary>
        public void Sync()
        {
            WorkerRoster roster = Roster;
            _scratch.Clear();
            foreach (KeyValuePair<GameId, MinerView> pair in _views)
            {
                if (pair.Value == null || roster == null || !roster.Contains(pair.Key))
                {
                    _scratch.Add(pair.Key);
                }
            }
            foreach (GameId id in _scratch)
            {
                Despawn(id);
            }
            if (roster == null)
            {
                return;
            }
            foreach (GameId id in roster.WorkerIds)
            {
                Spawn(id);
            }
        }

        /// <summary>A save was loaded (STEP 107): every miner is made again from the restored data (at its starting place).</summary>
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

        private void OnWorkerChanged(WorkerChangedEvent e)
        {
            if (e.Change == WorkerChange.Added)
            {
                Spawn(e.WorkerId);
            }
            else if (e.Change == WorkerChange.Removed)
            {
                Despawn(e.WorkerId);
            }
        }

        private void Spawn(GameId workerId)
        {
            if (_prefab == null || _views.ContainsKey(workerId))
            {
                return; // never two miners for one worker
            }
            WorkerRoster roster = Roster;
            if (roster == null || !roster.TryGet(workerId, out WorkerState worker))
            {
                return;
            }
            int place = FreePlace();
            Vector3 position = PlacePosition(place);
            NavMap map = NavMap.Current;
            if (map != null && map.TrySnap(position, out Vector3 walkable))
            {
                position = walkable;
            }
            MinerView miner = Instantiate(_prefab, position, FacingTheView, transform);
            miner.Bind(worker, ChoosePerson(roster, worker));
            _views.Add(workerId, miner);
            _places.Add(workerId, place);
        }

        // Nobody looks like another miner as long as there are enough people; the choice is kept in the roster (and its save).
        private GameObject ChoosePerson(WorkerRoster roster, WorkerState worker)
        {
            if (_people == null)
            {
                return null;
            }
            var others = new List<int>();
            foreach (GameId id in roster.WorkerIds)
            {
                if (id != worker.Id && roster.TryGet(id, out WorkerState other))
                {
                    others.Add(other.Person);
                }
            }
            WorkerNamesDefinition names = WorkerSystem.Current != null ? WorkerSystem.Current.Names : null;
            bool? woman = worker.Type != null && worker.Type.WomenOnly ? true : names != null ? names.IsWomansName(worker.Name) : null;
            int person = _people.Choose(worker.Person, woman, others, worker.Id.Value);
            roster.TrySetPerson(worker.Id, person);
            return _people.Find(person)?.Model;
        }

        private void Despawn(GameId workerId)
        {
            if (_views.TryGetValue(workerId, out MinerView miner) && miner != null)
            {
                miner.gameObject.SetActive(false); // gone this frame (cannot be tapped), destroyed at the end of it
                Destroy(miner.gameObject);
            }
            _views.Remove(workerId);
            _places.Remove(workerId);
        }

        // The first place nobody was given; when all are taken, places are shared in turn.
        private int FreePlace()
        {
            int places = PlaceCount;
            for (int i = 0; i < places; i++)
            {
                if (!_places.ContainsValue(i))
                {
                    return i;
                }
            }
            return _places.Count % places;
        }
    }
}
