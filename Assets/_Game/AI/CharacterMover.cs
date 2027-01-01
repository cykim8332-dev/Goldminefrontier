using System;
using UnityEngine;
using UnityEngine.AI;

namespace GoldMineFrontier.AI
{
    /// <summary>
    /// Walks a character over the walkable map (STEP 061): <see cref="MoveTo"/> checks the destination first (on the map, a full
    /// path exists) and refuses with a reason otherwise, so a character never sets off toward a place it cannot reach. On the way
    /// it notices arrival (within <see cref="ArrivalRadius"/>), a path that broke (<see cref="MoveFailure.Blocked"/>) and no
    /// progress for <see cref="StuckSeconds"/> (<see cref="MoveFailure.Stuck"/>); it then stops and reports once.
    /// Speed is <see cref="Core.WorldScale.MinerWalkSpeed"/> at 1x; 2x/3x and pause follow Time.timeScale.
    /// The NavMeshAgent is switched on in Start, after <see cref="NavMap"/> built the map.
    /// STEP 095: when the map is updated (a building was built) a character on the way looks for a new path to the same place.
    /// STEP 131: a refusal is written to the log once; more refusals for the same reason stay quiet (counted in
    /// <see cref="QuietRefusals"/>) until a move is accepted again.
    /// (캐릭터 이동: 목적지 검사 후 출발, 도착·길 막힘·제자리 판정, 한 번 알림. 속도 초당 2.5 m, 배속·일시정지 따라감)
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class CharacterMover : MonoBehaviour
    {
        /// <summary>Closer than this to the destination counts as arrived, meters.</summary>
        public const float ArrivalRadius = 0.3f;

        /// <summary>Game seconds (scaled time) without getting closer before giving up as stuck.</summary>
        public const float StuckSeconds = 3f;

        /// <summary>Getting at least this much closer resets the stuck timer, meters.</summary>
        public const float ProgressStep = 0.1f;

        private const string LogCategory = "AI";

        [Tooltip("Meters per real second at 1x game speed.")]
        [SerializeField, Min(0.1f)] private float _speed = Core.WorldScale.MinerWalkSpeed;

        private NavMeshAgent _agent;
        private NavMeshPath _path;
        private float _bestDistance;
        private float _stuckTimer;
        private MoveFailure _quietRefusal;

        /// <summary>Sent once when the destination is reached.</summary>
        public event Action<CharacterMover> Arrived;

        /// <summary>Sent once when a move is given up on the way (not for moves refused by <see cref="MoveTo"/>).</summary>
        public event Action<CharacterMover, MoveFailure> Failed;

        public MoveState State { get; private set; }

        /// <summary>Why the last move failed or was refused (None otherwise).</summary>
        public MoveFailure Failure { get; private set; }

        /// <summary>Where the character is walking to (the walkable point nearest the requested one).</summary>
        public Vector3 Destination { get; private set; }

        public float Speed => _speed;

        /// <summary>STEP 081: true while it stands still on the way (a machine ahead); the move goes on afterwards and the stuck timer waits.</summary>
        public bool IsHeld { get; private set; }

        public NavMeshAgent Agent => _agent != null ? _agent : (_agent = GetComponent<NavMeshAgent>());

        /// <summary>True when the agent stands on the walkable map and can take orders.</summary>
        public bool IsReady => Agent != null && Agent.enabled && Agent.isOnNavMesh;

        private void Awake()
        {
            _path = new NavMeshPath();
            NavMeshAgent agent = Agent;
            agent.speed = _speed;
            agent.stoppingDistance = 0f; // arrival is judged here, with ArrivalRadius
            agent.autoBraking = true;
            agent.enabled = false; // switched on in Start, once the map exists
        }

        private void Start()
        {
            EnsureOnMap();
        }

        private void OnEnable()
        {
            NavMap.MapUpdated += OnMapUpdated;
        }

        private void OnDisable()
        {
            NavMap.MapUpdated -= OnMapUpdated;
        }

        /// <summary>STEP 131: refusals not written to the log because the one before had the same reason (for tests).</summary>
        public int QuietRefusals { get; private set; }

        /// <summary>How many times this character looked for a new way after the map changed (STEP 095, for tests).</summary>
        public int Repaths { get; private set; }

        // STEP 095: the walkable map changed (a building was built). On the way: look for a new full path to the same place now,
        // or give up as Blocked when there is none.
        private void OnMapUpdated()
        {
            if (State != MoveState.Moving || !IsReady)
            {
                return;
            }
            Repaths++;
            if (NavMesh.CalculatePath(Agent.nextPosition, Destination, NavMesh.AllAreas, _path) && _path.status == NavMeshPathStatus.PathComplete)
            {
                Agent.SetPath(_path);
                Agent.isStopped = IsHeld;
                _bestDistance = float.MaxValue;
                _stuckTimer = 0f;
                return;
            }
            GiveUp(MoveFailure.Blocked);
        }

        /// <summary>
        /// Sends the character to <paramref name="target"/>. Refused (state <see cref="MoveState.Failed"/>, no movement) when the
        /// map is not ready, the target is not walkable, or no full path leads there. Already there counts as arrived.
        /// </summary>
        public MoveFailure MoveTo(Vector3 target)
        {
            NavMap map = NavMap.Current;
            if (map == null || !map.IsReady || !EnsureOnMap())
            {
                return Refuse(MoveFailure.NoNavMesh, target);
            }
            if (!map.TrySnap(target, out Vector3 walkable))
            {
                return Refuse(MoveFailure.TargetOffMap, target);
            }
            if (!NavMesh.CalculatePath(Agent.nextPosition, walkable, NavMesh.AllAreas, _path) || _path.status != NavMeshPathStatus.PathComplete)
            {
                return Refuse(MoveFailure.Unreachable, target);
            }
            Destination = walkable;
            Failure = MoveFailure.None;
            _quietRefusal = MoveFailure.None; // accepted: the next refusal is written again
            if (FlatDistance(transform.position, walkable) <= ArrivalRadius)
            {
                Agent.ResetPath();
                State = MoveState.Arrived;
                Arrived?.Invoke(this);
                return MoveFailure.None;
            }
            Agent.isStopped = IsHeld;
            Agent.SetPath(_path);
            State = MoveState.Moving;
            _bestDistance = float.MaxValue;
            _stuckTimer = 0f;
            return MoveFailure.None;
        }

        /// <summary>Changes the speed (meters per real second at 1x), e.g. a machine's card speed (STEP 071). Ignored when not above 0.</summary>
        public void SetSpeed(float metersPerSecond)
        {
            if (!(metersPerSecond > 0f))
            {
                return;
            }
            _speed = metersPerSecond;
            if (Agent != null)
            {
                Agent.speed = metersPerSecond;
            }
        }

        /// <summary>
        /// Takes the character off the walkable map (STEP 072: an operator inside its machine) or puts it back on at
        /// <paramref name="position"/> (snapped to the map). Off the map it neither moves nor blocks others.
        /// </summary>
        public void SetOnMap(bool onMap, Vector3 position)
        {
            Stop();
            NavMeshAgent agent = Agent;
            if (!onMap)
            {
                agent.enabled = false;
                transform.position = position;
                return;
            }
            agent.enabled = false;
            transform.position = position;
            EnsureOnMap();
        }

        /// <summary>
        /// STEP 081: holds the character where it is on the way (true) or lets it go on (false). While held it does not move, the
        /// stuck timer waits, and arriving still counts.
        /// </summary>
        public void SetHeld(bool held)
        {
            if (held == IsHeld)
            {
                return;
            }
            IsHeld = held;
            if (IsReady)
            {
                Agent.isStopped = held;
                if (held)
                {
                    Agent.velocity = Vector3.zero;
                }
            }
            _stuckTimer = 0f;
        }

        /// <summary>Stops where it is (state Idle).</summary>
        public void Stop()
        {
            if (IsReady)
            {
                Agent.isStopped = false;
                Agent.ResetPath();
                Agent.velocity = Vector3.zero; // STEP 072: stop on the spot (a machine without a driver must not coast on)
            }
            State = MoveState.Idle;
            Failure = MoveFailure.None;
            IsHeld = false;
        }

        private void Update()
        {
            if (State != MoveState.Moving || !IsReady || Time.deltaTime <= 0f)
            {
                return; // paused: nothing moves and the stuck timer waits
            }
            float distance = FlatDistance(transform.position, Destination);
            if (distance <= ArrivalRadius)
            {
                Agent.ResetPath();
                State = MoveState.Arrived;
                Arrived?.Invoke(this);
                return;
            }
            if (Agent.pathPending)
            {
                return;
            }
            if (IsHeld)
            {
                _stuckTimer = 0f; // STEP 081: waiting for a machine ahead is not being stuck
                return;
            }
            if (!Agent.hasPath || Agent.pathStatus != NavMeshPathStatus.PathComplete)
            {
                // Something blocks the way now: try once for a new full path, otherwise give up.
                if (NavMesh.CalculatePath(Agent.nextPosition, Destination, NavMesh.AllAreas, _path) && _path.status == NavMeshPathStatus.PathComplete)
                {
                    Agent.SetPath(_path);
                }
                else
                {
                    GiveUp(MoveFailure.Blocked);
                    return;
                }
            }
            if (distance < _bestDistance - ProgressStep)
            {
                _bestDistance = distance;
                _stuckTimer = 0f;
            }
            else
            {
                _stuckTimer += Time.deltaTime;
                if (_stuckTimer >= StuckSeconds)
                {
                    GiveUp(MoveFailure.Stuck);
                }
            }
        }

        /// <summary>True when the flat (x, z) distance is within the arrival radius.</summary>
        public static bool IsWithinArrival(Vector3 position, Vector3 destination) => FlatDistance(position, destination) <= ArrivalRadius;

        private static float FlatDistance(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x;
            float dz = a.z - b.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        // Puts the agent on the map (it starts switched off so it is never created before the map).
        private bool EnsureOnMap()
        {
            NavMeshAgent agent = Agent;
            if (agent.enabled && agent.isOnNavMesh)
            {
                return true;
            }
            NavMap map = NavMap.Current;
            if (map == null || !map.IsReady || !map.TrySnap(transform.position, out Vector3 start))
            {
                return false;
            }
            agent.enabled = true;
            agent.Warp(start);
            return agent.isOnNavMesh;
        }

        private MoveFailure Refuse(MoveFailure failure, Vector3 target)
        {
            if (IsReady)
            {
                Agent.ResetPath();
            }
            State = MoveState.Failed;
            Failure = failure;
            if (failure == _quietRefusal)
            {
                QuietRefusals++; // same reason as the last refusal: already in the log
                return failure;
            }
            _quietRefusal = failure;
            Core.GameLog.Warning(LogCategory, name + " cannot walk to " + target + ": " + failure + ".", this);
            return failure;
        }

        private void GiveUp(MoveFailure failure)
        {
            Agent.ResetPath();
            State = MoveState.Failed;
            Failure = failure;
            Core.GameLog.Warning(LogCategory, name + " stopped on the way to " + Destination + ": " + failure + ".", this);
            Failed?.Invoke(this, failure);
        }
    }
}
