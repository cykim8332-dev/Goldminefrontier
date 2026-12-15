using System.Collections.Generic;
using GoldMineFrontier.Core;
using GoldMineFrontier.Data;
using UnityEngine;

namespace GoldMineFrontier.Mining
{
    /// <summary>
    /// The ore vein object in the scene (STEP 047, prefab Prefabs/Mining/OreVein): temporary rock with a selectable collider,
    /// work spots where miners stand, and the spot where mined ore is put down.
    /// It finds its runtime state by <see cref="SiteKey"/> (same key as the MiningSystem's vein site) and gives the id
    /// to its <see cref="SelectableObject"/>. Spot markers are hidden until the vein is selected (developer decision).
    /// (장면의 광맥 물체: 바위·선택 충돌체·작업 위치·광석 내려놓는 위치. 자리 이름으로 광맥 상태 ID와 연결)
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(SelectableObject))]
    public sealed class OreVeinView : MonoBehaviour
    {
        /// <summary>Name of the marker child under each spot (shown only while the vein is selected).</summary>
        public const string MarkerName = "Marker";

        [Tooltip("Map place key; must match a vein site in the MiningSystem (e.g. test_a).")]
        [SerializeField] private string _siteKey = "";

        [Tooltip("Vein card shown here (used to check the number of work spots).")]
        [SerializeField] private OreVeinDefinition _definition;

        [Tooltip("Parent of the work spots, in order. A vein uses the first MaxWorkers spots.")]
        [SerializeField] private Transform _workSpotsRoot;

        [Tooltip("Where mined ore is put down for pickup.")]
        [SerializeField] private Transform _oreDropPoint;

        [Tooltip("Where the vein's excavator stands while it digs (STEP 071).")]
        [SerializeField] private Transform _equipmentSpot;

        private readonly List<Transform> _workSpots = new List<Transform>();
        private readonly List<GameObject> _markers = new List<GameObject>();
        private SelectableObject _selectable;
        private EventBus _events;

        public string SiteKey => _siteKey;

        public OreVeinDefinition Definition => _definition;

        /// <summary>Id of the linked vein state, or None when not linked.</summary>
        public GameId VeinId => Selectable.Id;

        /// <summary>Work spots in use: the first <see cref="OreVeinDefinition.MaxWorkers"/> spots (one per worker).</summary>
        public IReadOnlyList<Transform> WorkSpots
        {
            get
            {
                CollectParts();
                return _workSpots;
            }
        }

        /// <summary>Where mined ore is put down.</summary>
        public Transform OreDropPoint => _oreDropPoint;

        /// <summary>Where the vein's excavator digs (STEP 071), or null when this vein has no spot for one.</summary>
        public Transform EquipmentSpot => _equipmentSpot;

        /// <summary>True while the spot markers are showing.</summary>
        public bool MarkersVisible { get; private set; }

        private SelectableObject Selectable => _selectable != null ? _selectable : (_selectable = GetComponent<SelectableObject>());

        private void Awake()
        {
            CollectParts();
            SetMarkersVisible(false);
        }

        private void Start()
        {
            Link();
            // STEP 110 fix: a new game or a load makes the veins again with new ids; link to them again, or a tap on the vein finds
            // nothing (no vein window) and miners and machines cannot find their vein.
            _events = GameBootstrap.Instance != null ? GameBootstrap.Instance.Events : null;
            _events?.Subscribe<GameStateRestoredEvent>(OnRestored);
        }

        private void OnDestroy()
        {
            _events?.Unsubscribe<GameStateRestoredEvent>(OnRestored);
            _events = null;
        }

        private void OnRestored(GameStateRestoredEvent e) => Link();

        /// <summary>
        /// Finds the vein state with this view's site key and stores its id on the SelectableObject.
        /// Returns false (id None) when there is no running MiningSystem or no vein at this site.
        /// Runs again by itself after a new game or a load (GameStateRestoredEvent).
        /// </summary>
        public bool Link()
        {
            MiningSystem mining = MiningSystem.Current;
            GameId id = mining != null && mining.Veins != null ? mining.Veins.FindBySite(_siteKey) : GameId.None;
            Selectable.SetId(id);
            if (!id.IsValid)
            {
                GameLog.Warning("Mining", "Vein object '" + name + "' found no vein at site '" + _siteKey + "'.", this);
                return false;
            }
            return true;
        }

        /// <summary>Shows or hides the work spot and ore drop markers.</summary>
        public void SetMarkersVisible(bool visible)
        {
            CollectParts();
            MarkersVisible = visible;
            foreach (GameObject marker in _markers)
            {
                marker.SetActive(visible);
            }
        }

        /// <summary>Problems with the prefab setup (empty when fine). Used by tests and the editor.</summary>
        public List<string> Validate()
        {
            var errors = new List<string>();
            if (!VeinSite.IsValidKey(_siteKey))
            {
                errors.Add(name + ": site key '" + _siteKey + "' is invalid.");
            }
            if (_definition == null)
            {
                errors.Add(name + ": no vein card.");
            }
            if (_workSpotsRoot == null)
            {
                errors.Add(name + ": no work spots parent.");
            }
            else if (_definition != null && _workSpotsRoot.childCount < _definition.MaxWorkers)
            {
                errors.Add(name + ": " + _workSpotsRoot.childCount + " work spots, card needs " + _definition.MaxWorkers + ".");
            }
            if (_oreDropPoint == null)
            {
                errors.Add(name + ": no ore drop point.");
            }
            if (GetComponentInChildren<Collider>() == null)
            {
                errors.Add(name + ": no collider to tap.");
            }
            return errors;
        }

        private void CollectParts()
        {
            _workSpots.Clear();
            _markers.Clear();
            if (_workSpotsRoot != null)
            {
                int count = _definition != null ? Mathf.Min(_definition.MaxWorkers, _workSpotsRoot.childCount) : _workSpotsRoot.childCount;
                for (int i = 0; i < _workSpotsRoot.childCount; i++)
                {
                    Transform spot = _workSpotsRoot.GetChild(i);
                    Transform marker = spot.Find(MarkerName);
                    if (i < count)
                    {
                        _workSpots.Add(spot);
                        if (marker != null)
                        {
                            _markers.Add(marker.gameObject);
                        }
                    }
                    else if (marker != null)
                    {
                        marker.gameObject.SetActive(false); // spare spot beyond the card's worker limit: never shown
                    }
                }
            }
            if (_oreDropPoint != null)
            {
                Transform marker = _oreDropPoint.Find(MarkerName);
                if (marker != null)
                {
                    _markers.Add(marker.gameObject);
                }
            }
        }
    }
}
