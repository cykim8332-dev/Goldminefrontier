using UnityEngine;

namespace GoldMineFrontier.Logistics
{
    /// <summary>
    /// A loading or unloading work spot in the scene (STEP 077, developer decisions: one of each, trucks line up behind it, a coloured mark
    /// on the ground). Put it on a route point of the TruckRoute: the truck faces the point's forward when it drives in, and the line goes
    /// back from the spot, <see cref="QueueSpacing"/> metres per truck. At play time it lays a flat mark (no collider: neither tapped nor
    /// part of the walkable map).
    /// (장면의 적재·하역 자리: 경로 지점에 붙임, 대기 줄은 자리 뒤로 9 m 간격, 실행하면 땅에 색깔 표시)
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TransportSpot : MonoBehaviour
    {
        private const float MarkThickness = 0.04f;
        private const float MarkHeight = 0.04f; // just above the road

        [Tooltip("Loading (at the ore storage) or unloading (at the crusher).")]
        [SerializeField] private SpotKind _kind = SpotKind.Loading;

        [Tooltip("Reservation key, unique per spot.")]
        [SerializeField] private string _spotKey = "spot.loading";

        [Tooltip("Name shown in the truck window, e.g. Loading spot.")]
        [SerializeField] private string _displayName = "Loading spot";

        [Tooltip("Metres between trucks waiting in line behind the spot.")]
        [Min(4f)] [SerializeField] private float _queueSpacing = 9f;

        [Tooltip("Size of the ground mark (width x length, metres).")]
        [SerializeField] private Vector2 _markSize = new Vector2(4f, 8f);

        [Tooltip("Material of the ground mark (temporary colour).")]
        [SerializeField] private Material _markMaterial;

        private Transform _mark;

        public SpotKind Kind => _kind;
        public string Key => _spotKey;
        public string DisplayName => _displayName;
        public float QueueSpacing => _queueSpacing;

        /// <summary>Size of the ground mark: width x length, metres (STEP 091: the cells it covers are taken on the build grid).</summary>
        public Vector2 MarkSize => _markSize;

        /// <summary>The ground mark laid at play time (for tests), or null.</summary>
        public Transform Mark => _mark;

        /// <summary>Sets what the spot is (spots made in code and tests; scene spots are set in the Inspector).</summary>
        public void Configure(SpotKind kind, string spotKey, string displayName)
        {
            if (string.IsNullOrEmpty(spotKey) || string.IsNullOrEmpty(displayName))
            {
                throw new System.ArgumentException("A work spot needs a key and a name.");
            }
            _kind = kind;
            _spotKey = spotKey;
            _displayName = displayName;
        }

        /// <summary>Where the truck at <paramref name="place"/> in line waits (1 = next): back from the spot along its forward.</summary>
        public Vector3 WaitPosition(int place)
        {
            Vector3 back = -transform.forward;
            back.y = 0f;
            back = back.sqrMagnitude > 0.0001f ? back.normalized : Vector3.back;
            return transform.position + back * (_queueSpacing * Mathf.Max(1, place));
        }

        private void Start()
        {
            BuildMark();
        }

        /// <summary>(Re)lays the ground mark.</summary>
        public void BuildMark()
        {
            if (_mark != null)
            {
                Destroy(_mark.gameObject);
            }
            GameObject mark = GameObject.CreatePrimitive(PrimitiveType.Cube);
            mark.name = "SpotMark";
            Collider c = mark.GetComponent<Collider>();
            if (c != null)
            {
                Destroy(c);
            }
            _mark = mark.transform;
            _mark.SetParent(transform, false);
            _mark.position = new Vector3(transform.position.x, MarkHeight, transform.position.z);
            _mark.rotation = Quaternion.Euler(0f, transform.eulerAngles.y, 0f);
            _mark.localScale = new Vector3(_markSize.x, MarkThickness, _markSize.y);
            Renderer r = mark.GetComponent<Renderer>();
            if (r != null)
            {
                if (_markMaterial != null)
                {
                    r.sharedMaterial = _markMaterial;
                }
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = _kind == SpotKind.Loading ? Color.green : new Color(1f, 0.5f, 0f);
            Gizmos.matrix = Matrix4x4.TRS(transform.position, Quaternion.Euler(0f, transform.eulerAngles.y, 0f), Vector3.one);
            Gizmos.DrawWireCube(Vector3.zero, new Vector3(_markSize.x, 0.1f, _markSize.y));
            Gizmos.matrix = Matrix4x4.identity;
            for (int place = 1; place <= 2; place++)
            {
                Gizmos.DrawWireSphere(WaitPosition(place), 0.8f);
            }
        }
    }
}
