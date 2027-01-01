using System.Collections.Generic;
using UnityEngine;

namespace GoldMineFrontier.Vehicles
{
    /// <summary>
    /// A fixed truck route in the scene (STEP 074, developer decisions: fixed route points with path finding between them, a
    /// thin road drawn on the ground). Its points are its child transforms whose names start with "Point", in sibling order —
    /// move them in the scene to change the route. At play time it lays a flat grey road (4 m wide, one lane) between the points:
    /// no collider, so it is neither tapped nor part of the walkable map.
    /// (장면의 고정 트럭 경로: 자식 Point들이 순서대로 지점, 실행하면 지점 사이에 얇은 회색 도로를 깖)
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TruckRoute : MonoBehaviour
    {
        public const string PointPrefix = "Point";
        public const float RoadWidth = 4f;
        private const float RoadThickness = 0.04f;
        private const float RoadHeight = 0.03f; // just above the ground, below everything standing on it
        /// <summary>One repeat of the road texture covers this many metres (STEP 119-B).</summary>
        public const float RoadTileMeters = 4f;
        private static readonly int BaseMapTiling = Shader.PropertyToID("_BaseMap_ST");

        [Tooltip("Material of the drawn road (temporary grey).")]
        [SerializeField] private Material _roadMaterial;

        [Tooltip("Draw the road at play time.")]
        [SerializeField] private bool _drawRoad = true;

        private readonly List<Transform> _points = new List<Transform>();
        private Transform _road;

        /// <summary>Number of route points.</summary>
        public int Count
        {
            get
            {
                Collect();
                return _points.Count;
            }
        }

        /// <summary>Road pieces laid at play time (for tests).</summary>
        public int RoadPieceCount => _road != null ? _road.childCount : 0;

        /// <summary>The route point object (STEP 077: work spots sit on route points).</summary>
        public Transform PointTransformAt(int index)
        {
            Collect();
            return index >= 0 && index < _points.Count ? _points[index] : null;
        }

        /// <summary>World position of a route point (on the ground plane of the point).</summary>
        public Vector3 PointAt(int index)
        {
            Collect();
            return _points[index].position;
        }

        private void Start()
        {
            if (_drawRoad)
            {
                BuildRoad();
            }
        }

        /// <summary>(Re)lays the road pieces between the points.</summary>
        public void BuildRoad()
        {
            Collect();
            if (_road != null)
            {
                Destroy(_road.gameObject);
            }
            _road = new GameObject("Road").transform;
            _road.SetParent(transform, false);
            for (int i = 0; i + 1 < _points.Count; i++)
            {
                Vector3 a = _points[i].position;
                Vector3 b = _points[i + 1].position;
                Vector3 flat = new Vector3(b.x - a.x, 0f, b.z - a.z);
                float length = flat.magnitude;
                if (length < 0.01f)
                {
                    continue;
                }
                GameObject piece = GameObject.CreatePrimitive(PrimitiveType.Cube);
                piece.name = "Road " + i;
                Collider c = piece.GetComponent<Collider>();
                if (c != null)
                {
                    Destroy(c); // not tappable, not in the walkable map
                }
                piece.transform.SetParent(_road, false);
                piece.transform.position = new Vector3((a.x + b.x) / 2f, RoadHeight, (a.z + b.z) / 2f);
                piece.transform.rotation = Quaternion.LookRotation(flat.normalized, Vector3.up);
                piece.transform.localScale = new Vector3(RoadWidth, RoadThickness, length + RoadWidth); // ends overlap at the corners
                Renderer r = piece.GetComponent<Renderer>();
                if (r != null && _roadMaterial != null)
                {
                    r.sharedMaterial = _roadMaterial;
                }
                if (r != null)
                {
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    // STEP 119-B: the gravel repeats every RoadTileMeters instead of stretching along the piece (drawing only)
                    var tiling = new MaterialPropertyBlock();
                    r.GetPropertyBlock(tiling);
                    tiling.SetVector(BaseMapTiling, new Vector4(RoadWidth / RoadTileMeters, (length + RoadWidth) / RoadTileMeters, 0f, 0f));
                    r.SetPropertyBlock(tiling);
                }
            }
        }

        // STEP 130: while the game runs the points are read many times a frame; they are collected again only when the children
        // change (reading every child's name made garbage each time).
        private int _collectedChildren = -1;

        private void Collect()
        {
            if (Application.isPlaying && _collectedChildren == transform.childCount && PointsAlive())
            {
                return;
            }
            _collectedChildren = transform.childCount;
            _points.Clear();
            foreach (Transform child in transform)
            {
                if (child.name.StartsWith(PointPrefix, System.StringComparison.Ordinal))
                {
                    _points.Add(child);
                }
            }
        }

        private bool PointsAlive()
        {
            for (int i = 0; i < _points.Count; i++)
            {
                if (_points[i] == null || _points[i].parent != transform)
                {
                    return false;
                }
            }
            return true;
        }

        private void OnDrawGizmos()
        {
            Collect();
            Gizmos.color = Color.yellow;
            for (int i = 0; i < _points.Count; i++)
            {
                Gizmos.DrawWireSphere(_points[i].position, 0.8f);
                if (i + 1 < _points.Count)
                {
                    Gizmos.DrawLine(_points[i].position, _points[i + 1].position);
                }
            }
        }
    }
}
