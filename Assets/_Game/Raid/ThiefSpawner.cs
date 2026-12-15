using System;
using System.Collections.Generic;
using GoldMineFrontier.AI;
using GoldMineFrontier.Combat;
using GoldMineFrontier.Core;
using UnityEngine;

namespace GoldMineFrontier.Raid
{
    /// <summary>
    /// Brings thieves into the mine (STEP 102 — developer decision: anywhere along the map edge, just inside the walls). Each one is a
    /// combat character of the thief card with a <see cref="ThiefView"/> body at a random edge spot from which a gold vault can be
    /// walked to; at most <see cref="MaxThieves"/> at once. Development builds call it from the guard post window's "Dev" button.
    /// STEP 106: never inside the guard zone (<see cref="SetSafeZone"/>, fixes KI-032); a raid brings its thieves in together on one
    /// side (<see cref="TrySpawnOnSide"/>).
    /// (도둑 등장: 벽 안쪽 가장자리 무작위 지점, 금 창고까지 걸어갈 수 있는 곳, 경비 구역 밖, 최대 3명, 습격은 한쪽에서 함께)
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ThiefSpawner : MonoBehaviour
    {
        private const string LogCategory = "Raid";
        private const int SpotTries = 16;

        [Tooltip("The Thief prefab.")]
        [SerializeField] private ThiefView _prefab;

        [Tooltip("Most thieves in the mine at once.")]
        [SerializeField, Range(1, 10)] private int _maxThieves = 3;

        [Tooltip("South-west corner of the walkable edge (x, z), just inside the walls.")]
        [SerializeField] private Vector2 _edgeMin = new Vector2(-28.5f, -28.5f);

        [Tooltip("North-east corner of the walkable edge (x, z), just inside the walls.")]
        [SerializeField] private Vector2 _edgeMax = new Vector2(28.5f, 28.5f);

        /// <summary>Thieves keep at least this far outside the guard zone when they come in, metres.</summary>
        public const float SafeMargin = 2f;

        /// <summary>A raid's thieves come in within this share of the side from each other (about 5 m on the test map).</summary>
        public const float RaidSpread = 0.08f;

        private readonly List<ThiefView> _thieves = new List<ThiefView>();
        private GameRandom _random;
        private Vector3 _safeCenter;
        private float _safeRadius;

        /// <summary>The guard zone thieves never come in from (radius 0 = none). Kept up to date by the UI link.</summary>
        public void SetSafeZone(Vector3 center, float radius)
        {
            _safeCenter = center;
            _safeRadius = radius > 0f ? radius : 0f;
        }

        /// <summary>True when a thief may come in here (outside the guard zone and its margin).</summary>
        public bool IsOutsideSafeZone(Vector3 p) =>
            _safeRadius <= 0f || CombatPositions.FlatDistance(p, _safeCenter) > _safeRadius + SafeMargin;

        public int MaxThieves => _maxThieves;
        public Vector2 EdgeMin => _edgeMin;
        public Vector2 EdgeMax => _edgeMax;

        /// <summary>Thieves in the mine now (caught ones too, until they disappear).</summary>
        public IReadOnlyList<ThiefView> Thieves
        {
            get
            {
                _thieves.RemoveAll(t => t == null);
                return _thieves;
            }
        }

        public int Count => Thieves.Count;

        public bool CanSpawn => _prefab != null && Count < _maxThieves && CombatSystem.Current != null && CombatSystem.Current.Roster != null;

        /// <summary>
        /// One thief at a random edge spot from which a vault can be walked to. False (nothing made) at the limit, without the combat
        /// system, or when no such spot is found.
        /// </summary>
        public bool TrySpawn(out ThiefView thief)
        {
            thief = null;
            if (!CanSpawn)
            {
                return false;
            }
            if (!TryFindSpot(out Vector3 spot))
            {
                GameLog.Warning(LogCategory, "No edge spot from which a thief can reach a gold vault.", this);
                return false;
            }
            return TrySpawnAt(spot, out thief);
        }

        /// <summary>One thief at <paramref name="spot"/> (snapped to the walking map). For tests and later raids.</summary>
        public bool TrySpawnAt(Vector3 spot, out ThiefView thief)
        {
            thief = null;
            if (!CanSpawn)
            {
                return false;
            }
            NavMap map = NavMap.Current;
            if (map != null && map.IsReady && map.TrySnap(spot, out Vector3 walkable))
            {
                spot = walkable;
            }
            CombatSystem combat = CombatSystem.Current;
            if (!combat.Roster.TryAdd(combat.Thief, out CombatUnit unit))
            {
                return false;
            }
            Vector3 look = new Vector3(-spot.x, 0f, -spot.z); // face the middle of the mine
            thief = Instantiate(_prefab, spot, look.sqrMagnitude > 0.01f ? Quaternion.LookRotation(look) : Quaternion.identity, transform);
            thief.Bind(unit);
            _thieves.Add(thief);
            GameLog.Info(LogCategory, "Thief " + unit.Id + " came in at " + spot + ".", this);
            return true;
        }

        /// <summary>Takes a thief away (caught and gone, or escaped); its combat character goes with it.</summary>
        public void Remove(ThiefView thief)
        {
            if (thief == null)
            {
                return;
            }
            _thieves.Remove(thief);
            thief.gameObject.SetActive(false);
            Destroy(thief.gameObject);
        }

        /// <summary>Takes every thief away.</summary>
        public void Clear()
        {
            foreach (ThiefView t in _thieves.ToArray())
            {
                Remove(t);
            }
            _thieves.Clear();
        }

        /// <summary>
        /// One raid thief on <paramref name="side"/> near <paramref name="along"/> (0..1 along the side, within <see cref="RaidSpread"/>),
        /// or anywhere on that side when nothing fits there; outside the guard zone, from where a vault can be walked to.
        /// </summary>
        public bool TrySpawnOnSide(RaidSide side, float along, out ThiefView thief)
        {
            thief = null;
            if (!CanSpawn)
            {
                return false;
            }
            for (int i = 0; i < SpotTries; i++)
            {
                float a = Mathf.Clamp01(along + (Random01() * 2f - 1f) * RaidSpread);
                if (TryUse(PointOn(side, a), out Vector3 spot))
                {
                    return TrySpawnAt(spot, out thief);
                }
            }
            return TryFindSpotOn(side, out Vector3 any, out _) && TrySpawnAt(any, out thief);
        }

        /// <summary>A random usable spot on this side (outside the guard zone, a vault can be walked to); <paramref name="along"/> is where.</summary>
        public bool TryFindSpotOn(RaidSide side, out Vector3 spot, out float along)
        {
            for (int i = 0; i < SpotTries; i++)
            {
                along = Random01();
                if (TryUse(PointOn(side, along), out spot))
                {
                    return true;
                }
            }
            spot = default;
            along = 0.5f;
            return false;
        }

        /// <summary>The edge point <paramref name="along"/> (0..1) the side.</summary>
        public Vector3 PointOn(RaidSide side, float along)
        {
            switch (side)
            {
                case RaidSide.West: return new Vector3(_edgeMin.x, 0f, Mathf.Lerp(_edgeMin.y, _edgeMax.y, along));
                case RaidSide.East: return new Vector3(_edgeMax.x, 0f, Mathf.Lerp(_edgeMin.y, _edgeMax.y, along));
                case RaidSide.South: return new Vector3(Mathf.Lerp(_edgeMin.x, _edgeMax.x, along), 0f, _edgeMin.y);
                default: return new Vector3(Mathf.Lerp(_edgeMin.x, _edgeMax.x, along), 0f, _edgeMax.y);
            }
        }

        private bool TryFindSpot(out Vector3 spot)
        {
            for (int i = 0; i < SpotTries; i++)
            {
                if (TryUse(PointOn((RaidSide)NextRandom().Range(0, 3), Random01()), out spot))
                {
                    return true;
                }
            }
            spot = default;
            return false;
        }

        private bool TryUse(Vector3 p, out Vector3 spot)
        {
            spot = p;
            if (!IsOutsideSafeZone(p))
            {
                return false;
            }
            NavMap map = NavMap.Current;
            if (map == null || !map.IsReady)
            {
                return true;
            }
            if (map.TrySnap(p, out Vector3 walkable) && IsOutsideSafeZone(walkable) && CanReachAVault(map, walkable))
            {
                spot = walkable;
                return true;
            }
            return false;
        }

        private float Random01() => NextRandom().Range(0, 1000) / 1000f;

        private GameRandom NextRandom()
        {
            if (_random == null)
            {
                _random = new GameRandom(BitConverter.ToUInt64(Guid.NewGuid().ToByteArray(), 0));
            }
            return _random;
        }

        private static bool CanReachAVault(NavMap map, Vector3 from)
        {
            foreach (RaidTarget target in RaidTarget.All)
            {
                if (map.HasFullPath(from, target.Entrance))
                {
                    return true;
                }
            }
            return false;
        }
    }
}
