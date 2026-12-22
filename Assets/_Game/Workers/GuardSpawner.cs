using System.Collections.Generic;
using GoldMineFrontier.AI;
using GoldMineFrontier.Core;
using GoldMineFrontier.Data;
using UnityEngine;

namespace GoldMineFrontier.Workers
{
    /// <summary>
    /// Puts hired guards in front of the guard post and takes fired ones out (STEP 100 — developer decisions: a new guard stands at
    /// the first free place in a row in front of the post, a fired guard disappears at once; the guard zone is a circle around the
    /// post). One <see cref="GuardView"/> per hired guard, never two. Follows <see cref="GuardHiredEvent"/> /
    /// <see cref="GuardFiredEvent"/> and matches the guard list again whenever the counts differ (new game). Draws the zone
    /// circle on the ground while <see cref="ShowZone"/> is on (the guard post window turns it on).
    /// (고용된 경비원을 초소 앞에 세우고 해고된 경비원을 없앰, 경비 구역 동그라미 표시)
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class GuardSpawner : MonoBehaviour
    {
        private const string LogCategory = "Workers";
        private const int ZoneSegments = 64;

        [Tooltip("The Guard prefab.")]
        [SerializeField] private GuardView _prefab;

        [Tooltip("Model of a guard with a man's name (STEP 115).")]
        [SerializeField] private GameObject _manModel;

        [Tooltip("Model of a guard with a woman's name (STEP 115).")]
        [SerializeField] private GameObject _womanModel;

        [Tooltip("The guard post building: center of the guard zone.")]
        [SerializeField] private Transform _post;

        [Tooltip("Middle of the row where new guards stand.")]
        [SerializeField] private Transform _placesCenter;

        [Tooltip("Distance between two guards in the row, metres.")]
        [SerializeField, Min(0.8f)] private float _spacing = 1.5f;

        [Tooltip("Line that draws the guard zone on the ground (hidden until the guard post window opens).")]
        [SerializeField] private LineRenderer _zoneLine;

        private readonly Dictionary<GameId, GuardView> _views = new Dictionary<GameId, GuardView>();
        private readonly List<GameId> _scratch = new List<GameId>();
        private EventBus _events;
        private float _drawnRadius = -1f;

        public int Count => _views.Count;

        public Transform Post => _post;

        public GameObject ManModel => _manModel;

        public GameObject WomanModel => _womanModel;

        /// <summary>The model for a guard: the woman's when the name is a woman's, otherwise the man's (STEP 115; nothing is saved).</summary>
        public GameObject ModelFor(string guardName)
        {
            WorkerNamesDefinition names = GuardSystem.Current != null ? GuardSystem.Current.Names : null;
            bool woman = names != null && names.IsWomansName(guardName) == true;
            return woman && _womanModel != null ? _womanModel : _manModel;
        }

        /// <summary>Center of the guard zone (the guard post).</summary>
        public Vector3 ZoneCenter => _post != null ? _post.position : transform.position;

        /// <summary>Radius of the guard zone from the guard rules (0 before start).</summary>
        public float ZoneRadius => GuardSystem.Current != null ? GuardSystem.Current.Rules.ZoneRadius : 0f;

        public bool IsZoneShown => _zoneLine != null && _zoneLine.enabled;

        private static GuardHiring Hiring => GuardSystem.Current != null ? GuardSystem.Current.Hiring : null;

        private void Start()
        {
            if (_prefab == null || _post == null || _placesCenter == null)
            {
                GameLog.Error(LogCategory, "GuardSpawner needs the guard prefab, the guard post and the places; hired guards will not appear.", this);
                return;
            }
            ShowZone(false);
            _events = GameBootstrap.Instance != null ? GameBootstrap.Instance.Events : null;
            _events?.Subscribe<GuardHiredEvent>(OnHired);
            _events?.Subscribe<GuardFiredEvent>(OnFired);
            _events?.Subscribe<GameStateRestoredEvent>(OnRestored);
            Sync();
        }

        private void OnDestroy()
        {
            _events?.Unsubscribe<GuardHiredEvent>(OnHired);
            _events?.Unsubscribe<GuardFiredEvent>(OnFired);
            _events?.Unsubscribe<GameStateRestoredEvent>(OnRestored);
            _events = null;
        }

        /// <summary>A save was loaded (STEP 107): every guard is made again from the restored data (at its starting place).</summary>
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
            GuardHiring hiring = Hiring;
            if (_events != null && hiring != null && hiring.Count != _views.Count)
            {
                Sync();
            }
        }

        /// <summary>True when the point is inside the guard zone (flat distance from the post).</summary>
        public bool IsInZone(Vector3 point)
        {
            Vector3 center = ZoneCenter;
            float dx = point.x - center.x;
            float dz = point.z - center.z;
            float r = ZoneRadius;
            return r > 0f && dx * dx + dz * dz <= r * r;
        }

        /// <summary>The guard body of a hired guard, if it is in the mine.</summary>
        public bool TryGetGuard(GameId guardId, out GuardView guard)
        {
            if (_views.TryGetValue(guardId, out guard) && guard != null)
            {
                return true;
            }
            guard = null;
            return false;
        }

        /// <summary>Where place <paramref name="index"/> is: a row along the post's front, centered on the places point.</summary>
        public Vector3 PlacePosition(int index)
        {
            int max = GuardSystem.Current != null ? GuardSystem.Current.Rules.MaxGuards : 4;
            Vector3 center = _placesCenter != null ? _placesCenter.position : transform.position;
            float x = (index - (max - 1) * 0.5f) * _spacing;
            return new Vector3(center.x + x, center.y, center.z);
        }

        /// <summary>Shows or hides the guard zone circle on the ground.</summary>
        public void ShowZone(bool show)
        {
            if (_zoneLine == null)
            {
                return;
            }
            if (show && !Mathf.Approximately(_drawnRadius, ZoneRadius))
            {
                DrawZone();
            }
            if (_zoneLine.enabled != show)
            {
                _zoneLine.enabled = show;
            }
        }

        /// <summary>Makes the guards match the guard list: one for every hired guard, none for anybody else.</summary>
        public void Sync()
        {
            GuardHiring hiring = Hiring;
            _scratch.Clear();
            foreach (KeyValuePair<GameId, GuardView> pair in _views)
            {
                if (pair.Value == null || hiring == null || !hiring.Contains(pair.Key))
                {
                    _scratch.Add(pair.Key);
                }
            }
            foreach (GameId id in _scratch)
            {
                Despawn(id);
            }
            if (hiring == null)
            {
                return;
            }
            foreach (GuardRecord guard in hiring.Guards)
            {
                Spawn(guard);
            }
        }

        private void OnHired(GuardHiredEvent e)
        {
            GuardHiring hiring = Hiring;
            if (hiring != null && hiring.TryGet(e.GuardId, out GuardRecord guard))
            {
                Spawn(guard);
            }
        }

        private void OnFired(GuardFiredEvent e) => Despawn(e.GuardId);

        private void Spawn(GuardRecord guard)
        {
            if (_prefab == null || guard == null || _views.ContainsKey(guard.Id))
            {
                return; // never two bodies for one guard
            }
            Vector3 position = PlacePosition(guard.Place);
            NavMap map = NavMap.Current;
            if (map != null && map.TrySnap(position, out Vector3 walkable))
            {
                position = walkable;
            }
            Vector3 look = ZoneCenter - position;
            look.y = 0f;
            Quaternion facing = look.sqrMagnitude > 0.01f ? Quaternion.LookRotation(-look) : Quaternion.identity; // back to the post
            GuardView view = Instantiate(_prefab, position, facing, transform);
            view.Bind(guard, ModelFor(guard.Name));
            _views.Add(guard.Id, view);
        }

        private void Despawn(GameId guardId)
        {
            if (_views.TryGetValue(guardId, out GuardView view) && view != null)
            {
                view.gameObject.SetActive(false); // gone this frame (cannot be tapped), destroyed at the end of it
                Destroy(view.gameObject);
            }
            _views.Remove(guardId);
        }

        private void DrawZone()
        {
            float r = ZoneRadius;
            Vector3 c = ZoneCenter;
            _zoneLine.useWorldSpace = true;
            _zoneLine.loop = true;
            _zoneLine.positionCount = ZoneSegments;
            for (int i = 0; i < ZoneSegments; i++)
            {
                float a = i * Mathf.PI * 2f / ZoneSegments;
                _zoneLine.SetPosition(i, new Vector3(c.x + Mathf.Cos(a) * r, c.y + 0.05f, c.z + Mathf.Sin(a) * r));
            }
            _drawnRadius = r;
        }
    }
}
