using UnityEngine;

namespace GoldMineFrontier.Vehicles
{
    /// <summary>
    /// Keeping a gap between vehicles (STEP 081, developer decision: a truck stops when another machine is close ahead on its way
    /// and drives on once it has gone). Pure ground geometry (x, z) and the head-on rule: when two trucks wait for each other, the
    /// one bought first (smaller id) goes, so they never wait for each other for ever.
    /// (차간 거리: 앞쪽 약 4 m·좌우 35° 안에 다른 장비가 있으면 정지, 서로 마주 보면 번호가 작은 트럭이 먼저 감)
    /// </summary>
    public static class TrafficRules
    {
        /// <summary>Developer decision: about 4 m from centre to centre (a dump truck is about 2.6 m wide).</summary>
        public const float SafeDistance = 4f;

        /// <summary>How far to each side of the way ahead counts as "ahead", degrees.</summary>
        public const float AheadHalfAngle = 35f;

        /// <summary>
        /// True when the machine at (<paramref name="otherX"/>, <paramref name="otherZ"/>) is within <see cref="SafeDistance"/> in front
        /// of a vehicle at (<paramref name="x"/>, <paramref name="z"/>) heading along (<paramref name="forwardX"/>, <paramref name="forwardZ"/>).
        /// Two machines on the same spot count as ahead; no heading means nothing is ahead.
        /// </summary>
        public static bool IsAhead(float x, float z, float forwardX, float forwardZ, float otherX, float otherZ)
        {
            float forward = Mathf.Sqrt(forwardX * forwardX + forwardZ * forwardZ);
            if (forward < 0.0001f)
            {
                return false;
            }
            float dx = otherX - x;
            float dz = otherZ - z;
            float distanceSquared = dx * dx + dz * dz;
            if (distanceSquared > SafeDistance * SafeDistance)
            {
                return false;
            }
            if (distanceSquared < 0.0001f)
            {
                return true;
            }
            float cos = (dx * forwardX + dz * forwardZ) / (Mathf.Sqrt(distanceSquared) * forward);
            return cos >= Mathf.Cos(AheadHalfAngle * Mathf.Deg2Rad);
        }

        /// <summary>
        /// Whether a truck with a machine ahead waits: always, unless that machine is a truck waiting for it too (head-on) — then only
        /// the truck with the larger id waits.
        /// </summary>
        public static bool MustWait(long ownId, long otherId, bool otherWaitsForOwn) => !otherWaitsForOwn || ownId > otherId;
    }
}
