using System.Diagnostics;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;

namespace GoldMineFrontier.AI
{
    /// <summary>
    /// The walkable map of the scene (STEP 061, developer decision: calculated when the game starts, no baked file — it always
    /// matches the scene, and construction (STEP 091~) can rebuild it the same way). Builds its <see cref="NavMeshSurface"/> from
    /// the physics colliders before any character starts: ground is walkable; buildings, ore rocks, walls and vehicles are
    /// obstacles (each has a "Not Walkable" NavMeshModifierVolume so its hollow inside and roof are left out). Also answers "is this point walkable" and "is there a full path".
    /// (걸을 수 있는 지도: 게임 시작 때 계산, 건물·광맥·벽은 장애물, 걸을 수 있는지·길이 있는지 확인)
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-500)] // before characters start
    public sealed class NavMap : MonoBehaviour
    {
        /// <summary>How far a point may be from the walkable map and still count as on it, meters.</summary>
        public const float SnapDistance = 1f;

        private const string LogCategory = "AI";

        [SerializeField] private NavMeshSurface _surface;

        /// <summary>The scene's walkable map, or null before it is built / after it is gone.</summary>
        public static NavMap Current { get; private set; }

        /// <summary>True after the walkable map was built.</summary>
        public bool IsReady { get; private set; }

        /// <summary>How long the last build took, milliseconds (measured on the device in STEP 062).</summary>
        public double BuildMilliseconds { get; private set; }

        public NavMeshSurface Surface => _surface;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Current = null;
        }

        private void Awake()
        {
            Current = this;
        }

        // Built in Start, not Awake: the "not walkable" volumes on buildings and ore rocks (NavMeshModifierVolume) only join
        // the build after their own OnEnable, which comes after this object's Awake. Execution order -500 still builds the map
        // before any character's Start. (건물 안·지붕 제외 볼륨이 등록된 뒤에 지도를 만든다)
        private void Start()
        {
            Build();
        }

        private void OnDestroy()
        {
            if (Current == this)
            {
                Current = null;
            }
        }

        /// <summary>(Re)builds the walkable map from the scene now. Returns false when it could not be built.</summary>
        public bool Build()
        {
            if (_surface == null)
            {
                Core.GameLog.Error(LogCategory, "NavMap has no NavMeshSurface; characters cannot walk.", this);
                IsReady = false;
                return false;
            }
            var watch = Stopwatch.StartNew();
            _surface.BuildNavMesh();
            watch.Stop();
            BuildMilliseconds = watch.Elapsed.TotalMilliseconds;
            IsReady = _surface.navMeshData != null;
            if (IsReady)
            {
                Core.GameLog.Info(LogCategory, "Walkable map built in " + BuildMilliseconds.ToString("0") + " ms.", this);
            }
            else
            {
                Core.GameLog.Error(LogCategory, "Walkable map could not be built.", this);
            }
            return IsReady;
        }

        /// <summary>The nearest walkable point within <see cref="SnapDistance"/> of <paramref name="point"/>.</summary>
        public bool TrySnap(Vector3 point, out Vector3 walkable)
        {
            if (IsReady && NavMesh.SamplePosition(point, out NavMeshHit hit, SnapDistance, NavMesh.AllAreas))
            {
                walkable = hit.position;
                return true;
            }
            walkable = point;
            return false;
        }

        /// <summary>True when a full path leads from <paramref name="from"/> to <paramref name="to"/> (both must be walkable).</summary>
        public bool HasFullPath(Vector3 from, Vector3 to, NavMeshPath path = null)
        {
            if (!TrySnap(from, out Vector3 a) || !TrySnap(to, out Vector3 b))
            {
                return false;
            }
            path = path ?? new NavMeshPath();
            return NavMesh.CalculatePath(a, b, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete;
        }
    }
}
