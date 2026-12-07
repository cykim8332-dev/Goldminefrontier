using System.Collections.Generic;
using GoldMineFrontier.Core;
using GoldMineFrontier.Input;
using UnityEngine;

namespace GoldMineFrontier.UI
{
    /// <summary>
    /// Moves the quarter-view camera from common input commands (STEP 033: pan; zoom 034 and rotate 035 come here too).
    /// Pan keeps the ground point under the finger exactly under the finger at every zoom level.
    /// After release the view glides a little and slows down smoothly. The focus never leaves the mine area.
    /// (공통 입력 명령으로 카메라를 움직인다: 손가락 밑 땅이 손가락을 따라오고, 놓으면 미끄러지듯 멈춤, 맵 밖으로 못 나감)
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

        private QuarterViewCamera _rig;
        private Camera _camera;
        private Vector3 _velocity;

        /// <summary>Current pan speed in meters per second (measured while dragging, then the glide speed).</summary>
        public Vector3 Velocity => _velocity;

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
            if (!inputEnabled)
            {
                _velocity = Vector3.zero; // a popup opened: stop moving
                return;
            }

            Vector3 moved = Vector3.zero;
            foreach (InputCommand command in commands)
            {
                if (command.Type == InputCommandType.Pan)
                {
                    moved += PanByScreen(command.ScreenPosition, command.Delta);
                }
            }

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
