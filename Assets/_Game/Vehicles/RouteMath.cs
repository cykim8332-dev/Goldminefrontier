using UnityEngine;

namespace GoldMineFrontier.Vehicles
{
    /// <summary>
    /// Route geometry on the ground (STEP 074): distance from the leg a vehicle drives, to keep it on its route.
    /// (경로 계산: 지금 구간에서 얼마나 벗어났는지 — 땅 위 평면 거리)
    /// </summary>
    public static class RouteMath
    {
        /// <summary>Developer decision: more than 6 m off the current leg = off the route (it heads for its point again).</summary>
        public const float MaxOffRouteMeters = 6f;

        /// <summary>Flat (x, z) distance from <paramref name="point"/> to the segment <paramref name="from"/> → <paramref name="to"/>.</summary>
        public static float FlatDistanceToSegment(Vector3 from, Vector3 to, Vector3 point)
        {
            var a = new Vector2(from.x, from.z);
            var b = new Vector2(to.x, to.z);
            var p = new Vector2(point.x, point.z);
            Vector2 ab = b - a;
            float lengthSquared = ab.sqrMagnitude;
            if (lengthSquared < 0.0001f)
            {
                return Vector2.Distance(p, a);
            }
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / lengthSquared);
            return Vector2.Distance(p, a + ab * t);
        }

        /// <summary>True when the vehicle is farther than <see cref="MaxOffRouteMeters"/> from its leg.</summary>
        public static bool IsOffRoute(Vector3 from, Vector3 to, Vector3 point) => FlatDistanceToSegment(from, to, point) > MaxOffRouteMeters;
    }
}
