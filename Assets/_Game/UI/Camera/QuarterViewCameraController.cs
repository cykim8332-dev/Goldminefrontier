using System.Collections.Generic;
using GoldMineFrontier.Core;
using GoldMineFrontier.Input;
using UnityEngine;

namespace GoldMineFrontier.UI
{
    /// <summary>
    /// Moves the quarter-view camera from common input commands (STEP 033 pan, STEP 034 zoom, STEP 035 rotate).
    /// Rotate turns the view around the screen-center ground point; a frame that rotates does not pan (no mixed moves).
    /// Pan keeps the ground point under the finger exactly under the finger at every zoom level.
    /// After release the view glides a little and slows down smoothly. The focus never leaves the mine area.
    /// Zoom keeps the ground point under the cursor / pinch center in place; wheel zoom is smoothed, pinch follows the fingers.
    /// (공통 입력 명령으로 카메라를 움직인다: 손가락 밑 땅이 손가락을 따라오고, 놓으면 미끄러지듯 멈춤, 맵 밖으로 못 나감, 짚은 곳을 중심으로 확대)
    /// </summary>
    [RequireComponent(typeof(QuarterViewCamera))]
    [DisallowMultipleComponent]
    public sealed class QuarterViewCameraController : MonoBehaviour
    {
        private const float VelocitySmoothing = 15f; // how fast the measured drag speed follows the finger (per second)

        [Header("Pan")]
        [Tooltip("1 = the ground follows the finger exactly. Higher moves farther per drag.")]
        [Range(0.25f, 3f)] [SerializeField] private float _panSpeed = 1f;

        [Tooltip("How quickly the glide after releasing slows down (higher = stops sooner).")]
        [Range(0.5f, 20f)] [SerializeField] private float _glideDamping = 5f;

        [Tooltip("Fastest glide in meters per second (prevents a flick from shooting across the map).")]
        [Min(0f)] [SerializeField] private float _maxGlideSpeed = 120f;

        [Tooltip("Glide stops below this speed (meters per second).")]
        [Min(0.01f)] [SerializeField] private float _minGlideSpeed = 0.3f;

        [Header("Zoom")]
        [Tooltip("How quickly a mouse-wheel zoom reaches its target (higher = snappier). Pinch zoom always follows the fingers directly.")]
        [Range(2f, 40f)] [SerializeField] private float _zoomSmoothing = 12f;

        [Header("Rotate")]
        [Tooltip("1 = the view turns exactly as much as the input asks (two-finger twist follows the fingers). Higher turns more.")]
        [Range(0.25f, 3f)] [SerializeField] private float _rotateSpeed = 1f;

        private QuarterViewCamera _rig;
        private Camera _camera;
        private Vector3 _velocity;
        private float _targetDistance = -1f;
        private bool _wheelZooming;
        private Vector2 _zoomAnchor;

        /// <summary>Current pan speed in meters per second (measured while dragging, then the glide speed).</summary>
        public Vector3 Velocity => _velocity;

        /// <summary>Distance the camera is smoothly zooming to (equals the current distance when idle).</summary>
        public float TargetDistance => _targetDistance;

        private void Awake()
        {
            EnsureRefs();
        }

        private void LateUpdate()
        {
            GameInput input = GameInput.Current;
            if (input == null)
            {
                return;
            }
            ProcessFrame(input.Commands, input.ActivePointerCount, input.IsEnabled, Time.unscaledDeltaTime);
        }

        /// <summary>
        /// Applies one frame of input. Called every frame with GameInput's data; tests call it with made-up commands.
        /// <paramref name="activePointers"/> &gt; 0 means a finger is on the screen (no glide, touching stops a glide).
        /// </summary>
        public void ProcessFrame(IReadOnlyList<InputCommand> commands, int activePointers, bool inputEnabled, float deltaTime)
        {
            EnsureRefs();
            if (_targetDistance < 0f || !_wheelZooming)
            {
                // Not in a wheel zoom: follow the real distance (it can change when the limits change,
                // e.g. screen shape or rotation while fully zoomed out).
                _targetDistance = _rig.Distance;
            }
            // Limits may change (screen shape changed, rotated): keep the target inside them.
            _targetDistance = Mathf.Clamp(_targetDistance, _rig.MinDistance, _rig.FitDistance);

            if (!inputEnabled)
            {
                _velocity = Vector3.zero; // a popup opened: stop moving
                _targetDistance = _rig.Distance;
                _wheelZooming = false;
                return;
            }

            bool rotating = false;
            for (int nCommand = 0; nCommand < commands.Count; nCommand++)
            {
                InputCommand command = commands[nCommand];
                if (command.Type == InputCommandType.Rotate)
                {
                    rotating = true;
                    break;
                }
            }
            if (rotating)
            {
                _velocity = Vector3.zero; // rotating stops a glide
            }

            Vector3 moved = Vector3.zero;
            for (int nCommand = 0; nCommand < commands.Count; nCommand++)
            {
                InputCommand command = commands[nCommand];
                if (command.Type == InputCommandType.Pan)
                {
                    if (!rotating)
                    {
                        moved += PanByScreen(command.ScreenPosition, command.Delta);
                    }
                }
                else if (command.Type == InputCommandType.Zoom)
                {
                    HandleZoom(command, activePointers);
                }
                else if (command.Type == InputCommandType.Rotate)
                {
                    // Positive = counter-clockwise on screen; the ground turns with the drag ("grab the ground").
                    _rig.SetYaw(_rig.Yaw + command.Value * _rotateSpeed);
                }
            }
            SmoothZoom(deltaTime);

            if (activePointers > 0)
            {
                // Finger on screen: measure drag speed for the glide; holding still lets it fall to zero.
                if (deltaTime > 0f)
                {
                    float k = 1f - Mathf.Exp(-VelocitySmoothing * deltaTime);
                    _velocity = Vector3.Lerp(_velocity, moved / deltaTime, k);
                }
                return;
            }

            Glide(deltaTime);
        }

        /// <summary>Stops any glide immediately (e.g. when the camera jumps to a selected object later).</summary>
        public void StopGlide()
        {
            _velocity = Vector3.zero;
        }

        private void HandleZoom(InputCommand command, int activePointers)
        {
            float factor = command.Value;
            if (factor <= 0f)
            {
                return;
            }
            _velocity = Vector3.zero; // zooming stops a glide so the view does not drift while zooming

            if (activePointers >= 2)
            {
                // Pinch: follow the fingers directly (no lag).
                ZoomAround(command.ScreenPosition, _rig.Distance / factor);
                _targetDistance = _rig.Distance;
                _wheelZooming = false;
            }
            else
            {
                // Mouse wheel: move the target, reach it smoothly over the next frames.
                _targetDistance = Mathf.Clamp(_targetDistance / factor, _rig.MinDistance, _rig.FitDistance);
                _zoomAnchor = command.ScreenPosition;
                _wheelZooming = true;
            }
        }

        private void SmoothZoom(float deltaTime)
        {
            if (!_wheelZooming)
            {
                return;
            }
            float current = _rig.Distance;
            if (Mathf.Abs(current - _targetDistance) < 0.01f)
            {
                _wheelZooming = false; // arrived
                return;
            }
            if (deltaTime <= 0f)
            {
                return;
            }
            float k = 1f - Mathf.Exp(-_zoomSmoothing * deltaTime);
            float next = Mathf.Lerp(current, _targetDistance, k);
            if (Mathf.Abs(next - _targetDistance) < 0.01f)
            {
                next = _targetDistance;
            }
            ZoomAround(_zoomAnchor, next);
        }

        /// <summary>Changes the distance while the ground point under <paramref name="screenPosition"/> stays under it.</summary>
        private void ZoomAround(Vector2 screenPosition, float distance)
        {
            bool hadAnchor = GroundAt(screenPosition, out Vector3 before);
            _rig.SetDistance(distance);
            if (hadAnchor && GroundAt(screenPosition, out Vector3 after))
            {
                _rig.MoveFocus(before - after);
            }
        }

        private Vector3 PanByScreen(Vector2 screenPosition, Vector2 screenDelta)
        {
            Vector2 from = screenPosition - screenDelta * _panSpeed;
            if (!GroundAt(from, out Vector3 groundFrom) || !GroundAt(screenPosition, out Vector3 groundTo))
            {
                return Vector3.zero;
            }
            // The ground point that was under the finger must end up under the finger again.
            return _rig.MoveFocus(groundFrom - groundTo);
        }

        private void Glide(float deltaTime)
        {
            if (deltaTime <= 0f)
            {
                return;
            }
            if (_velocity.magnitude > _maxGlideSpeed)
            {
                _velocity = _velocity.normalized * _maxGlideSpeed;
            }
            if (_velocity.magnitude < _minGlideSpeed)
            {
                _velocity = Vector3.zero;
                return;
            }

            Vector3 wanted = _velocity * deltaTime;
            Vector3 applied = _rig.MoveFocus(wanted);
            // Hit the map edge: stop gliding in that direction.
            if (Mathf.Abs(applied.x - wanted.x) > 1e-4f)
            {
                _velocity.x = 0f;
            }
            if (Mathf.Abs(applied.z - wanted.z) > 1e-4f)
            {
                _velocity.z = 0f;
            }
            _velocity = QuarterViewMath.DecayVelocity(_velocity, _glideDamping, deltaTime);
        }

        private bool GroundAt(Vector2 screenPosition, out Vector3 point)
        {
            return QuarterViewMath.TryRayToGround(_camera.ScreenPointToRay(screenPosition), WorldScale.GroundHeight, out point);
        }

        private void EnsureRefs()
        {
            if (_rig == null)
            {
                _rig = GetComponent<QuarterViewCamera>();
                _camera = GetComponent<Camera>();
            }
        }
    }
}
