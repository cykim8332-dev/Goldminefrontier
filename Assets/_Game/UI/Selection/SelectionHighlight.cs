using GoldMineFrontier.Core;
using UnityEngine;

namespace GoldMineFrontier.UI
{
    /// <summary>
    /// Shows what is selected (STEP 036): a bright outline on the ground around the selected object's footprint.
    /// Follows the object if it moves and keeps the line readable at any zoom (thicker when far away).
    /// Temporary look until the art pass; hidden when nothing is selected.
    /// (선택 표시: 고른 물체 바닥 둘레에 밝은 테두리. 물체를 따라가고, 멀리서도 보이게 선 굵기 조절)
    /// </summary>
    [RequireComponent(typeof(LineRenderer))]
    [DisallowMultipleComponent]
    public sealed class SelectionHighlight : MonoBehaviour
    {
        private const float GroundOffset = 0.06f; // just above the ground so it is not hidden by it

        [Tooltip("Selection to show. Empty = the SelectionController in the scene.")]
        [SerializeField] private SelectionController _selection;

        [Tooltip("Gap between the object and the outline, in meters.")]
        [Min(0f)] [SerializeField] private float _padding = 0.5f;

        [Tooltip("Smallest half-size of the outline in meters (keeps a miner's outline visible).")]
        [Min(0.1f)] [SerializeField] private float _minHalfSize = 0.9f;

        [Tooltip("Line width per meter of camera distance (keeps the same thickness on screen).")]
        [Min(0f)] [SerializeField] private float _widthPerMeter = 0.006f;

        [Tooltip("Line width limits in meters.")]
        [SerializeField] private Vector2 _widthRange = new Vector2(0.08f, 1.2f);

        private LineRenderer _line;
        private SelectableObject _target;
        private readonly Vector3[] _corners = new Vector3[4];

        /// <summary>Object currently outlined, or null.</summary>
        public SelectableObject Target => _target;

        /// <summary>True when the outline is showing.</summary>
        public bool IsVisible => _line != null && _line.enabled;

        /// <summary>Outline line width now (meters).</summary>
        public float LineWidth => _line != null ? _line.widthMultiplier : 0f;

        private void Awake()
        {
            EnsureRefs();
            _line.loop = true;
            _line.positionCount = 4;
            _line.useWorldSpace = true;
            _line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _line.receiveShadows = false;
            _line.enabled = false;
        }

        private void OnEnable()
        {
            EnsureRefs();
            if (_selection != null)
            {
                _selection.SelectionChanged += OnSelectionChanged;
                OnSelectionChanged(_selection.Current);
            }
        }

        private void OnDisable()
        {
            if (_selection != null)
            {
                _selection.SelectionChanged -= OnSelectionChanged;
            }
        }

        private void LateUpdate()
        {
            Refresh();
        }

        /// <summary>Recomputes the outline now (called every frame; tests call it directly).</summary>
        public void Refresh()
        {
            if (_target == null || !TryGetFootprint(_target, out Bounds bounds))
            {
                _line.enabled = false;
                return;
            }

            float hx = Mathf.Max(bounds.extents.x + _padding, _minHalfSize);
            float hz = Mathf.Max(bounds.extents.z + _padding, _minHalfSize);
            Vector3 c = bounds.center;
            float y = GroundOffset;
            _corners[0] = new Vector3(c.x - hx, y, c.z - hz);
            _corners[1] = new Vector3(c.x - hx, y, c.z + hz);
            _corners[2] = new Vector3(c.x + hx, y, c.z + hz);
            _corners[3] = new Vector3(c.x + hx, y, c.z - hz);
            _line.SetPositions(_corners);

            Camera cam = Camera.main;
            float distance = cam != null ? Vector3.Distance(cam.transform.position, new Vector3(c.x, y, c.z)) : 50f;
            _line.widthMultiplier = Mathf.Clamp(distance * _widthPerMeter, _widthRange.x, _widthRange.y);
            _line.enabled = true;
        }

        /// <summary>Outline corners on the ground (valid while visible).</summary>
        public Vector3 GetCorner(int index) => _corners[index];

        private void OnSelectionChanged(SelectableObject target)
        {
            _target = target;
            Refresh();
        }

        /// <summary>World bounds of all colliders of the object (falls back to its renderers).</summary>
        private static bool TryGetFootprint(SelectableObject target, out Bounds bounds)
        {
            bounds = default;
            bool any = false;
            foreach (Collider col in target.GetComponentsInChildren<Collider>())
            {
                if (!col.enabled)
                {
                    continue;
                }
                if (any) bounds.Encapsulate(col.bounds); else { bounds = col.bounds; any = true; }
            }
            if (any)
            {
                return true;
            }
            foreach (Renderer r in target.GetComponentsInChildren<Renderer>())
            {
                if (any) bounds.Encapsulate(r.bounds); else { bounds = r.bounds; any = true; }
            }
            return any;
        }

        private void EnsureRefs()
        {
            if (_line == null)
            {
                _line = GetComponent<LineRenderer>();
            }
            if (_selection == null)
            {
                _selection = FindAnyObjectByType<SelectionController>();
            }
        }
    }
}
