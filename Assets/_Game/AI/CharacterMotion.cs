using UnityEngine;

namespace GoldMineFrontier.AI
{
    /// <summary>
    /// Plays a character model's standing, walking and running from how fast the model really moves (STEP 116). It only reads the
    /// position, so the game's movement (paths, saving, fights) stays as it is and the animation is only the look: no root motion.
    /// Game speed and pause work through Time.timeScale, which the Animator follows too. Off screen the Animator skips its work.
    /// STEP 117: the views tell it what the person is doing (<see cref="SetAction"/>: mining, resting, shooting, lying down) and
    /// when it is hurt (<see cref="PlayHit"/>); a tool in the right hand (pickaxe, rifle, revolver) is shown while it is needed; a gun flashes at
    /// the muzzle on each shot (<see cref="PlayShot"/>).
    /// (캐릭터가 실제로 움직이는 속도로 대기·걷기·달리기를 재생 — 위치는 게임 계산이 정함. 채굴·휴식·공격·맞기·쓰러짐, 손 도구)
    /// </summary>
    [RequireComponent(typeof(Animator))]
    public sealed class CharacterMotion : MonoBehaviour
    {
        /// <summary>Animator parameter: smoothed ground speed in metres per game second.</summary>
        public const string SpeedParameter = "Speed";

        /// <summary>Animator parameter: how much faster than normal the running steps play above the run clip's own speed.</summary>
        public const string PaceParameter = "Pace";

        /// <summary>Animator parameter (whole number): the <see cref="CharacterAction"/> shown.</summary>
        public const string ActionParameter = "Action";

        /// <summary>Animator trigger: a short flinch when hurt.</summary>
        public const string HitParameter = "Hit";

        /// <summary>A jump faster than this (placing, loading a save, getting off a vehicle) is not walking, metres per second.</summary>
        public const float MaxWalkingSpeed = 10f;

        [Tooltip("Ground speed of the run clip on a person, metres per second (measured by CharacterAnimationSetup).")]
        [SerializeField, Min(0.1f)] private float _runSpeed = 4.9f;

        [Tooltip("Seconds the shown speed takes to follow a change, so starting and stopping look smooth.")]
        [SerializeField, Min(0f)] private float _smoothing = 0.12f;

        [Tooltip("The tool in the right hand (a miner's pickaxe, a guard's rifle, a thief's revolver).")]
        [SerializeField] private GameObject _tool;

        [Tooltip("On: the tool is always in the hand (guns). Off: only while mining (pickaxe).")]
        [SerializeField] private bool _toolAlways;

        [Tooltip("Optional: the other hand. A two-handed tool (pickaxe, rifle) turns each frame so its handle runs through this hand too.")]
        [SerializeField] private Transform _otherHand;

        [Tooltip("Optional: the right forearm. A one-handed gun (revolver) turns each frame so its barrel (-X after import) follows the forearm.")]
        [SerializeField] private Transform _forearm;

        private Quaternion _toolRest;
        private bool _hasToolRest;
        private GameObject _flash;
        private float _flashLeft;

        /// <summary>Game seconds the muzzle flash shows for one shot.</summary>
        public const float FlashSeconds = 0.08f;

        /// <summary>Name of a gun's muzzle flash part (made in ArtSource/Props/hand_tools.py).</summary>
        public const string FlashName = "MuzzleFlash";

        private Animator _animator;
        private Vector3 _lastPosition;
        private bool _hasLastPosition;
        private int _speedId;
        private int _paceId;
        private int _actionId;
        private int _hitId;

        /// <summary>The speed the animation is shown at, metres per game second.</summary>
        public float Speed { get; private set; }

        public float RunSpeed => _runSpeed;

        public Animator Animator => _animator != null ? _animator : (_animator = GetComponent<Animator>());

        /// <summary>What the person is shown doing.</summary>
        public CharacterAction Action { get; private set; } = CharacterAction.Move;

        /// <summary>The tool in the right hand, or null.</summary>
        public GameObject Tool => _tool;

        public bool ToolAlways => _toolAlways;

        /// <summary>The other hand a two-handed tool is held with, or null.</summary>
        public Transform OtherHand => _otherHand;

        /// <summary>The forearm a one-handed gun points along, or null.</summary>
        public Transform Forearm => _forearm;

        /// <summary>How many flinches were asked for (tests and the look check).</summary>
        public int Hits { get; private set; }

        /// <summary>How many shots were shown (tests and the look check).</summary>
        public int Shots { get; private set; }

        /// <summary>The gun's muzzle flash, or null (no gun).</summary>
        public GameObject Flash => _flash;

        private void Awake()
        {
            _animator = GetComponent<Animator>();
            _animator.applyRootMotion = false;
            _animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            _speedId = Animator.StringToHash(SpeedParameter);
            _paceId = Animator.StringToHash(PaceParameter);
            _actionId = Animator.StringToHash(ActionParameter);
            _hitId = Animator.StringToHash(HitParameter);
            FindFlash();
            ShowTool();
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

        /// <summary>Gives the person its hand tool (editor set-up); <paramref name="otherHand"/> for a tool held with both hands.</summary>
        public void SetTool(GameObject tool, bool always, Transform otherHand = null, Transform forearm = null)
        {
            _tool = tool;
            _toolAlways = always;
            _otherHand = otherHand;
            _forearm = forearm;
            _hasToolRest = false;
            FindFlash();
            ShowTool();
        }

        /// <summary>Shows the person doing <paramref name="action"/>; the same action again changes nothing.</summary>
        public void SetAction(CharacterAction action)
        {
            if (action == Action)
            {
                return;
            }
            Action = action;
            ShowTool();
            if (HasController)
            {
                Animator.SetInteger(_actionId, (int)action);
            }
        }

        /// <summary>A short flinch (hurt). Lying bodies do not flinch.</summary>
        public void PlayHit()
        {
            if (Action == CharacterAction.Down)
            {
                return;
            }
            Hits++;
            if (HasController)
            {
                Animator.SetTrigger(_hitId);
            }
        }

        /// <summary>A shot (an attack landed): the muzzle flashes for a moment. Nothing without a gun.</summary>
        public void PlayShot()
        {
            if (_flash == null)
            {
                return;
            }
            Shots++;
            _flashLeft = FlashSeconds;
            _flash.SetActive(true);
        }

        private void FindFlash()
        {
            _flash = null;
            if (_tool == null)
            {
                return;
            }
            foreach (Transform t in _tool.GetComponentsInChildren<Transform>(true))
            {
                if (t.name.StartsWith(FlashName, System.StringComparison.Ordinal))
                {
                    _flash = t.gameObject;
                    _flash.SetActive(false);
                    return;
                }
            }
        }

        /// <summary>The tool shows always (guns) or only while mining (pickaxe).</summary>
        public static bool ShowsTool(bool always, CharacterAction action) => always || action == CharacterAction.Mine;

        private bool HasController => Animator != null && Animator.runtimeAnimatorController != null && _actionId != 0;

        private void ShowTool()
        {
            bool show = ShowsTool(_toolAlways, Action);
            if (_tool != null && _tool.activeSelf != show)
            {
                _tool.SetActive(show);
            }
        }

        private void LateUpdate()
        {
            HoldWithBothHands();
            float dt = Time.deltaTime;
            if (_flash != null && _flashLeft > 0f && dt > 0f)
            {
                _flashLeft -= dt;
                if (_flashLeft <= 0f)
                {
                    _flash.SetActive(false);
                }
            }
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
                _animator.SetInteger(_actionId, (int)Action); // kept after the Animator was switched off and on
            }
        }

        // after the animation has posed the hands: the handle (the rifle's barrel) leaves the right hand towards the left one
        private void HoldWithBothHands()
        {
            if (_tool == null || (_otherHand == null && _forearm == null) || !_tool.activeSelf)
            {
                return;
            }
            Transform tool = _tool.transform;
            if (!_hasToolRest)
            {
                _toolRest = tool.localRotation;
                _hasToolRest = true;
            }
            tool.localRotation = _toolRest;
            if (_otherHand != null)
            {
                Vector3 towards = _otherHand.position - tool.position;
                if (towards.sqrMagnitude > 0.0025f)
                {
                    tool.rotation = Quaternion.FromToRotation(tool.up, towards) * tool.rotation;
                }
                return;
            }
            Vector3 along = tool.parent.position - _forearm.position;      // elbow to wrist: the barrel goes on from the fist
            if (along.sqrMagnitude > 0.0025f)
            {
                tool.rotation = Quaternion.FromToRotation(-tool.right, along) * tool.rotation; // the import mirrors X: the barrel is -X
            }
        }

        /// <summary>Above the run clip's own speed the steps play faster so the feet keep up; below it they play normally.</summary>
        public static float PaceFor(float speed, float runSpeed) => runSpeed > 0f && speed > runSpeed ? speed / runSpeed : 1f;
    }
}
