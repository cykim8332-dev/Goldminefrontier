using System.Collections.Generic;
using GoldMineFrontier.AI;
using GoldMineFrontier.Combat;
using GoldMineFrontier.Core;
using UnityEngine;

namespace GoldMineFrontier.Raid
{
    /// <summary>
    /// Puts practice thieves in the mine for checking the guards (STEP 101, development builds only — the guard post window's
    /// "Dev" button). Each one is a combat character of the thief card with a <see cref="PracticeThief"/> body at the edge of
    /// the guard zone (the first walkable direction; later ones stand next to the earlier ones), at most
    /// <see cref="MaxThieves"/> at once.
    /// (개발용 연습 도둑 생성: 경비 구역 가장자리, 최대 3명)
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PracticeThiefSpawner : MonoBehaviour
    {
        private const string LogCategory = "Raid";

        /// <summary>Distances inside the zone edge where a practice thief may appear (the edge first), metres.</summary>
        private static readonly float[] Insets = { 1f, 4f, 7f };

        /// <summary>Distance between practice thieves standing together, metres.</summary>
        public const float Spacing = 0.8f;

        [Tooltip("The PracticeThief prefab.")]
        [SerializeField] private PracticeThief _prefab;

        [Tooltip("Most practice thieves at once.")]
        [SerializeField, Range(1, 10)] private int _maxThieves = 3;

        private readonly List<PracticeThief> _thieves = new List<PracticeThief>();

        // East first, so the guards (west of the post) walk across the zone.
        private static readonly Vector2[] Directions =
        {
            new Vector2(1f, 0f), new Vector2(0f, 1f), new Vector2(0f, -1f), new Vector2(0.7071f, 0.7071f),
            new Vector2(0.7071f, -0.7071f), new Vector2(-0.7071f, 0.7071f), new Vector2(-0.7071f, -0.7071f), new Vector2(-1f, 0f),
        };

        public int MaxThieves => _maxThieves;

        /// <summary>Practice thieves in the mine now (lying ones too, until they disappear).</summary>
        public int Count
        {
            get
            {
                _thieves.RemoveAll(t => t == null);
                return _thieves.Count;
            }
        }

        public IReadOnlyList<PracticeThief> Thieves
        {
            get
            {
                _thieves.RemoveAll(t => t == null);
                return _thieves;
            }
        }

        public bool CanSpawn => _prefab != null && Count < _maxThieves && CombatSystem.Current != null && CombatSystem.Current.Roster != null;

        /// <summary>
        /// Puts one practice thief at the edge of the zone around <paramref name="center"/>, at a spot with a walking path from
        /// <paramref name="reachableFrom"/> (where the guards stand; not behind the mine wall). False (nothing made) when the limit is
        /// reached, there is no combat system or no walkable spot on the edge.
        /// </summary>
        public bool TrySpawn(Vector3 center, float radius, Vector3 reachableFrom, out PracticeThief thief)
        {
            thief = null;
            if (!CanSpawn)
            {
                return false;
            }
            if (!TryFindSpot(center, radius, reachableFrom, Count, out Vector3 spot))
            {
                GameLog.Warning(LogCategory, "No walkable spot at the guard zone edge for a practice thief.", this);
                return false;
            }
            CombatSystem combat = CombatSystem.Current;
            if (!combat.Roster.TryAdd(combat.Thief, out CombatUnit unit))
            {
                return false;
            }
            Vector3 look = center - spot;
            look.y = 0f;
            thief = Instantiate(_prefab, spot, look.sqrMagnitude > 0.01f ? Quaternion.LookRotation(look) : Quaternion.identity, transform);
            thief.Bind(unit.Id);
            _thieves.Add(thief);
            GameLog.Info(LogCategory, "Practice thief " + unit.Id + " at " + spot + ".", this);
            return true;
        }

        /// <summary>Takes every practice thief away (and its combat character).</summary>
        public void Clear()
        {
            foreach (PracticeThief t in _thieves)
            {
                if (t != null)
                {
                    t.gameObject.SetActive(false);
                    Destroy(t.gameObject);
                }
            }
            _thieves.Clear();
        }

        private static bool TryFindSpot(Vector3 center, float radius, Vector3 reachableFrom, int index, out Vector3 spot)
        {
            NavMap map = NavMap.Current;
            bool haveFrom = map != null && map.IsReady && map.TrySnap(reachableFrom, out reachableFrom);
            foreach (float inset in Insets)
            {
                float r = Mathf.Max(0f, radius - inset);
                foreach (Vector2 d in Directions)
                {
                    // later thieves stand beside the first one, along the edge
                    Vector3 side = new Vector3(-d.y, 0f, d.x) * (index * Spacing);
                    Vector3 p = new Vector3(center.x + d.x * r, center.y, center.z + d.y * r) + side;
                    if (map == null)
                    {
                        spot = p;
                        return true;
                    }
                    if (map.IsReady && map.TrySnap(p, out Vector3 walkable) && (!haveFrom || map.HasFullPath(reachableFrom, walkable)))
                    {
                        spot = walkable;
                        return true;
                    }
                }
            }
            spot = center;
            return false;
        }
    }
}
