using GoldMineFrontier.Core;
using UnityEngine;

namespace GoldMineFrontier.UI
{
    /// <summary>
    /// The game camera: perspective quarter view looking diagonally down at the mine (STEP 031, developer choice: perspective).
    /// Starts close to the middle of the mine so people are readable (STEP 111); zooming out still shows the whole mine.
    /// Refits when the screen shape changes (different phones, rotation).
    /// Later steps change Focus (move, 033), Distance (zoom, 034) and Yaw (rotate, 035) through this component.
    /// (게임 카메라: 비스듬히 내려다보는 원근 카메라. 시작은 사람이 보이게 가깝게, 축소하면 광산 전체가 화면에 들어옴)
    /// </summary>
    [RequireComponent(typeof(Camera))]
    [DisallowMultipleComponent]
    public sealed class QuarterViewCamera : MonoBehaviour
    {
        private const string LogCategory = "Camera";

        [Header("Area to show (meters)")]
        [Tooltip("Ground center of the mine area.")]
        [SerializeField] private Vector3 _areaCenter = Vector3.zero;

        [Tooltip("Mine width (X), tallest object height (Y), depth (Z). Test mine: 60 x 8 x 60.")]
        [SerializeField] private Vector3 _areaSize = new Vector3(60f, 8f, 60f);

        [Header("View angle")]
        [Tooltip("Starting turn around the vertical axis. 45 = diagonal view of the square mine. Changed at runtime by rotation (STEP 035).")]
        [Range(0f, 360f)] [SerializeField] private float _yaw = 45f;

        [Tooltip("Look-down angle. 90 = straight down, lower = flatter.")]
        [Range(30f, 80f)] [SerializeField] private float _pitch = 50f;

        [Tooltip("Vertical field of view. Narrow = less edge distortion.")]
        [Range(20f, 60f)] [SerializeField] private float _verticalFov = 35f;

        [Tooltip("Free space around the area at the screen edge (1.05 = 5%).")]
        [Range(1f, 1.5f)] [SerializeField] private float _fitMargin = 1.05f;

        [Tooltip("Near clipping distance in meters.")]
        [Min(0.01f)] [SerializeField] private float _nearClip = 0.5f;

        [Header("Zoom")]
        [Tooltip("Closest camera distance in meters (zoom-in limit). 15 m: a 1.75 m miner fills about a fifth of the screen height.")]
        [Range(5f, 60f)] [SerializeField] private float _minDistance = 15f;

        [Header("Start view (STEP 111)")]
        [Tooltip("Camera distance when the game opens, in meters. Kept between the zoom limits; 0 = start with the whole mine.")]
        [Range(0f, 150f)] [SerializeField] private float _startDistance = 40f;

        [Tooltip("Ground point in the middle of the screen when the game opens. Test mine: between vein A, the ore storage and the gold plant.")]
        [SerializeField] private Vector3 _startFocus = new Vector3(-4f, 0f, 5f);

        private Camera _camera;
        private float _lastAspect = -1f;

        /// <summary>Ground point the camera looks at.</summary>
        public Vector3 Focus { get; private set; }

        /// <summary>Meters from the camera to the focus point.</summary>
        public float Distance { get; private set; }

        /// <summary>Distance at which the whole area fits the current screen = the zoom-out limit (STEP 034).</summary>
        public float FitDistance { get; private set; }

        /// <summary>Zoom-in limit in meters (never more than <see cref="FitDistance"/>).</summary>
        public float MinDistance => Mathf.Min(_minDistance, FitDistance);

        /// <summary>Distance the game opens with (before the zoom limits are applied; 0 = whole mine).</summary>
        public float StartDistance => _startDistance;

        /// <summary>Ground point the game opens on.</summary>
        public Vector3 StartFocus => _startFocus;

        public float Yaw => _yaw;

        public float Pitch => _pitch;

        public float VerticalFov => _verticalFov;

        public Vector3 AreaCenter => _areaCenter;

        public Vector3 AreaSize => _areaSize;

        private void Awake()
        {
            ShowStartView();
        }

        private void LateUpdate()
        {
            // Screen shape changed (another phone, split screen, editor window resize): refit the distance, keep the focus.
            if (!Mathf.Approximately(CurrentAspect(), _lastAspect))
            {
                RefitDistance();
            }
        }

        /// <summary>
        /// Moves the focus point by a ground offset, kept inside the mine area (the camera never leaves the map).
        /// Returns the offset actually applied (smaller than asked when the edge was reached).
        /// </summary>
        public Vector3 MoveFocus(Vector3 groundOffset)
        {
            Vector3 before = Focus;
            Focus = QuarterViewMath.ClampFocus(Focus + new Vector3(groundOffset.x, 0f, groundOffset.z), _areaCenter, _areaSize);
            ApplyView();
            return Focus - before;
        }

        /// <summary>Sets the camera distance (zoom), kept between <see cref="MinDistance"/> and <see cref="FitDistance"/>. Returns the distance used.</summary>
        public float SetDistance(float distance)
        {
            Distance = Mathf.Clamp(distance, MinDistance, FitDistance);
            ApplyView();
            return Distance;
        }

        /// <summary>
        /// Recomputes the whole-area distance for the current screen shape without moving the focus.
        /// Fully zoomed out stays fully zoomed out; otherwise the zoom level is kept (within the new limits).
        /// </summary>
        public void RefitDistance()
        {
            RecalculateLimits();
        }

        /// <summary>
        /// Turns the view around the focus point (STEP 035). Any angle is allowed (wraps to 0–360);
        /// the look-down angle stays the same. The zoom-out limit is recalculated so the whole mine still fits.
        /// </summary>
        public void SetYaw(float yaw)
        {
            _yaw = Mathf.Repeat(yaw, 360f);
            RecalculateLimits();
        }

        private void RecalculateLimits()
        {
            EnsureCamera();
            bool wasFullyOut = Distance >= FitDistance - 0.01f;
            float aspect = CurrentAspect();
            _lastAspect = aspect;
            FitDistance = QuarterViewMath.DistanceToFit(_areaSize, QuarterViewMath.ViewRotation(_yaw, _pitch), _verticalFov, aspect, _fitMargin);
            Distance = wasFullyOut ? FitDistance : Mathf.Clamp(Distance, MinDistance, FitDistance);
            ApplyView();
        }

        /// <summary>
        /// The view the game opens with: close enough to see people, on the working part of the mine (STEP 111).
        /// On a screen or mine where the whole area already fits closer, the whole area is shown.
        /// </summary>
        [ContextMenu("Show Start View")]
        public void ShowStartView()
        {
            FitWholeArea();
            if (_startDistance <= 0f || _startDistance >= FitDistance)
            {
                return;
            }
            Focus = QuarterViewMath.ClampFocus(new Vector3(_startFocus.x, WorldScale.GroundHeight, _startFocus.z), _areaCenter, _areaSize);
            SetDistance(_startDistance);
        }

        /// <summary>Looks at the area center from the distance that shows the whole area, then applies the view.</summary>
        [ContextMenu("Fit Whole Area")]
        public void FitWholeArea()
        {
            EnsureCamera();
            float aspect = CurrentAspect();
            _lastAspect = aspect;
            Quaternion rotation = QuarterViewMath.ViewRotation(_yaw, _pitch);
            FitDistance = QuarterViewMath.DistanceToFit(_areaSize, rotation, _verticalFov, aspect, _fitMargin);
            Focus = new Vector3(_areaCenter.x, WorldScale.GroundHeight, _areaCenter.z);
            Distance = FitDistance;
            ApplyView();
            GameLog.Info(LogCategory, "Fit whole area: aspect " + aspect.ToString("0.00") + ", distance " + Distance.ToString("0.0") + " m.", this);
        }

        /// <summary>Places the camera from Focus, Yaw, Pitch and Distance, and sets lens and clipping.</summary>
        public void ApplyView()
        {
            EnsureCamera();
            Quaternion rotation = QuarterViewMath.ViewRotation(_yaw, _pitch);
            transform.SetPositionAndRotation(QuarterViewMath.CameraPosition(Focus, rotation, Distance), rotation);
            _camera.orthographic = false;
            _camera.fieldOfView = _verticalFov;
            _camera.nearClipPlane = _nearClip;
            // Far enough to see the far corner of the area plus the ground around it.
            _camera.farClipPlane = Distance + _areaSize.magnitude + 50f;
        }

        private float CurrentAspect()
        {
            EnsureCamera();
            return _camera.aspect > 0f ? _camera.aspect : 16f / 9f;
        }

        private void EnsureCamera()
        {
            if (_camera == null)
            {
                _camera = GetComponent<Camera>();
            }
        }
    }
}
