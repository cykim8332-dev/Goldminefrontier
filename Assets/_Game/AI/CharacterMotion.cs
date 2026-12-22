using UnityEngine;

namespace GoldMineFrontier.AI
{
    /// <summary>
    /// Plays a character model's standing, walking and running from how fast the model really moves (STEP 116). It only reads the
    /// position, so the game's movement (paths, saving, fights) stays as it is and the animation is only the look: no root motion.
    /// Game speed and pause work through Time.timeScale, which the Animator follows too. Off screen the Animator skips its work.
    /// (캐릭터가 실제로 움직이는 속도로 대기·걷기·달리기를 재생 — 위치는 게임 계산이 정함)
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public sealed class CharacterMotion : MonoBehaviour
    {
        /// <summary>Animator parameter: smoothed ground speed in metres per game second.</summary>
        public const string SpeedParameter = "Speed";

        /// <summary>Animator parameter: how much faster than normal the running steps play above the run clip's own speed.</summary>
        public const string PaceParameter = "Pace";

        /// <summary>A jump faster than this (placing, loading a save, getting off a vehicle) is not walking, metres per second.</summary>
        public const float MaxWalkingSpeed = 10f;

        [Tooltip("Ground speed of the run clip on a person, metres per second (measured by CharacterAnimationSetup).")]
        [SerializeField, Min(0.1f)] private float _runSpeed = 4.9f;

        [Tooltip("Seconds the shown speed takes to follow a change, so starting and stopping look smooth.")]
        [SerializeField, Min(0f)] private float _smoothing = 0.12f;

        private Animator _animator;
        private Vector3 _lastPosition;
        private bool _hasLastPosition;
        private int _speedId;
        private int _paceId;

        /// <summary>The speed the animation is shown at, metres per game second.</summary>
        public float Speed { get; private set; }

        public float RunSpeed => _runSpeed;

        public Animator Animator => _animator;

        private void Awake()
        {
            _animator = GetComponent<Animator>();
            _animator.applyRootMotion = false;
            _animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            _speedId = Animator.StringToHash(SpeedParameter);
            _paceId = Animator.StringToHash(PaceParameter);
        }

        private void OnEnable()
        {
            _hasLastPosition = false;
        }

        /// <summary>Sets the run clip's speed (editor set-up and tests).</summary>
        public void SetRunSpeed(float runSpeed)
        {
            _runSpeed = Mathf.Max(0.1f, runSpeed);
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f)
            {
                return;   // paused: the Animator is stopped by Time.timeScale as well
            }
            Vector3 position = transform.position;
            float measured = 0f;
            if (_hasLastPosition)
            {
                Vector3 moved = position - _lastPosition;
                moved.y = 0f;
                measured = moved.magnitude / dt;
                if (measured > MaxWalkingSpeed)
                {
                    measured = 0f;
                }
            }
            _lastPosition = position;
            _hasLastPosition = true;
            Speed = _smoothing <= 0f ? measured : Mathf.Lerp(Speed, measured, 1f - Mathf.Exp(-dt / _smoothing));
            if (Speed < 0.01f)
            {
                Speed = 0f;
            }
            if (_animator.runtimeAnimatorController != null)
            {
                _animator.SetFloat(_speedId, Speed);
                _animator.SetFloat(_paceId, PaceFor(Speed, _runSpeed));
            }
        }

        /// <summary>Above the run clip's own speed the steps play faster so the feet keep up; below it they play normally.</summary>
        public static float PaceFor(float speed, float runSpeed) => runSpeed > 0f && speed > runSpeed ? speed / runSpeed : 1f;
    }
}
