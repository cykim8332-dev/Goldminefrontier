using UnityEngine;

namespace GoldMineFrontier.UI
{
    /// <summary>
    /// Keeps a UI panel inside the screen's safe area (away from notches, punch holes and rounded corners) — KI-003, STEP 044.
    /// Put it on a full-screen RectTransform under the Canvas; place HUD elements inside it.
    /// Re-fits when the safe area or screen size changes (rotation, split screen).
    /// (노치·펀치홀을 피해 UI를 안전 영역 안에 두기)
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    [DisallowMultipleComponent]
    public sealed class SafeAreaFitter : MonoBehaviour
    {
        private RectTransform _rect;
        private Rect _appliedArea;
        private Vector2Int _appliedScreen;

        /// <summary>Safe area last applied, in pixels.</summary>
        public Rect AppliedArea => _appliedArea;

        private void Awake()
        {
            _rect = (RectTransform)transform;
        }

        private void OnEnable()
        {
            Apply(true);
        }

        private void Update()
        {
            Apply(false);
        }

        /// <summary>Fits now (also called every frame when something changed).</summary>
        public void Apply(bool force)
        {
            if (_rect == null)
            {
                _rect = (RectTransform)transform;
            }
            Rect area = Screen.safeArea;
            var screen = new Vector2Int(Screen.width, Screen.height);
            if (!force && area == _appliedArea && screen == _appliedScreen)
            {
                return;
            }
            if (ComputeAnchors(area, screen, out Vector2 min, out Vector2 max))
            {
                _rect.anchorMin = min;
                _rect.anchorMax = max;
                _rect.offsetMin = Vector2.zero;
                _rect.offsetMax = Vector2.zero;
            }
            _appliedArea = area;
            _appliedScreen = screen;
        }

        /// <summary>
        /// Safe area in pixels → anchors 0..1. False (leave as is) for an empty screen. The area is clamped to the screen.
        /// </summary>
        public static bool ComputeAnchors(Rect safeArea, Vector2Int screen, out Vector2 anchorMin, out Vector2 anchorMax)
        {
            anchorMin = Vector2.zero;
            anchorMax = Vector2.one;
            if (screen.x <= 0 || screen.y <= 0 || safeArea.width <= 0 || safeArea.height <= 0)
            {
                return false;
            }
            anchorMin = new Vector2(Mathf.Clamp01(safeArea.xMin / screen.x), Mathf.Clamp01(safeArea.yMin / screen.y));
            anchorMax = new Vector2(Mathf.Clamp01(safeArea.xMax / screen.x), Mathf.Clamp01(safeArea.yMax / screen.y));
            return true;
        }
    }
}
