using System.Collections.Generic;
using GoldMineFrontier.Core;
using UnityEngine;

namespace GoldMineFrontier.Combat
{
    /// <summary>
    /// Where every combat character stands (STEP 101): each guard and thief body registers its transform under its combat id,
    /// so guards can find thieves and thieves can find guards without knowing each other's modules. A destroyed body counts as
    /// gone. Distances are flat (x, z), like the walking map.
    /// (전투 캐릭터 위치 목록: 경비원·도둑이 자기 위치를 등록, 평면 거리)
    /// </summary>
    public sealed class CombatPositions
    {
        private readonly Dictionary<GameId, Transform> _byId = new Dictionary<GameId, Transform>();

        public int Count => _byId.Count;

        /// <summary>Registers (or replaces) the body of a combat character. False for an invalid id or no transform.</summary>
        public bool Register(GameId id, Transform body)
        {
            if (!id.IsValid || body == null)
            {
                return false;
            }
            _byId[id] = body;
            return true;
        }

        /// <summary>Takes the body out, only when it is the one registered (a newer body for the same id stays).</summary>
        public void Unregister(GameId id, Transform body)
        {
            if (_byId.TryGetValue(id, out Transform registered) && (registered == body || registered == null))
            {
                _byId.Remove(id);
            }
        }

        public bool Contains(GameId id) => _byId.TryGetValue(id, out Transform body) && body != null;

        /// <summary>Where the character stands now. False when it has no body (or the body was destroyed).</summary>
        public bool TryGet(GameId id, out Vector3 position)
        {
            if (_byId.TryGetValue(id, out Transform body) && body != null)
            {
                position = body.position;
                return true;
            }
            position = default;
            return false;
        }

        /// <summary>Flat (x, z) distance between two characters; false when either has no body.</summary>
        public bool TryDistance(GameId a, GameId b, out float distance)
        {
            distance = float.MaxValue;
            if (!TryGet(a, out Vector3 pa) || !TryGet(b, out Vector3 pb))
            {
                return false;
            }
            distance = FlatDistance(pa, pb);
            return true;
        }

        public static float FlatDistance(Vector3 a, Vector3 b)
        {
            float dx = a.x - b.x;
            float dz = a.z - b.z;
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        public void Clear()
        {
            _byId.Clear();
        }
    }
}
