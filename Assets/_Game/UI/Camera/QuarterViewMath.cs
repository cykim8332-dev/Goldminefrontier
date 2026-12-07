using UnityEngine;

namespace GoldMineFrontier.UI
{
    /// <summary>
    /// Pure math for the quarter-view camera (no scene access, testable in EditMode).
    /// The camera orbits a focus point on the ground: rotation = (pitch, yaw), position = focus - forward * distance.
    /// (쿼터뷰 카메라 계산: 바라보는 점·각도·거리 → 위치, 영역 전체가 보이는 거리)
    /// </summary>
    public static class QuarterViewMath
    {
        /// <summary>Camera rotation looking down by <paramref name="pitch"/> degrees, turned by <paramref name="yaw"/> degrees around Y.</summary>
        public static Quaternion ViewRotation(float yaw, float pitch) => Quaternion.Euler(pitch, yaw, 0f);

        /// <summary>Camera position <paramref name="distance"/> meters behind the focus point along the view direction.</summary>
        public static Vector3 CameraPosition(Vector3 focus, Quaternion rotation, float distance) =>
            focus - rotation * Vector3.forward * distance;

        /// <summary>Horizontal field of view (degrees) for a vertical FOV and screen aspect (width / height).</summary>
        public static float HorizontalFov(float verticalFov, float aspect) =>
            2f * Mathf.Atan(Mathf.Tan(verticalFov * 0.5f * Mathf.Deg2Rad) * aspect) * Mathf.Rad2Deg;

        /// <summary>Where a ray hits the flat ground at height <paramref name="groundY"/>. False if it points away from the ground.</summary>
        public static bool TryRayToGround(Ray ray, float groundY, out Vector3 point)
        {
            float dy = ray.direction.y;
            if (dy > -1e-4f)
            {
                point = default;
                return false; // looking at the sky or parallel to the ground
            }
            float t = (groundY - ray.origin.y) / dy;
            if (t < 0f)
            {
                point = default;
                return false; // ground is behind the ray start
            }
            point = ray.origin + ray.direction * t;
            return true;
        }

        /// <summary>Keeps a focus point inside the area rectangle (x/z), on the ground height of the area.</summary>
        public static Vector3 ClampFocus(Vector3 focus, Vector3 areaCenter, Vector3 areaSize)
        {
            float hx = areaSize.x * 0.5f, hz = areaSize.z * 0.5f;
            return new Vector3(
                Mathf.Clamp(focus.x, areaCenter.x - hx, areaCenter.x + hx),
                focus.y,
                Mathf.Clamp(focus.z, areaCenter.z - hz, areaCenter.z + hz));
        }

        /// <summary>Slows a glide speed down smoothly. Same result at any frame rate (two half steps = one full step).</summary>
        public static Vector3 DecayVelocity(Vector3 velocity, float damping, float deltaTime)
        {
            return velocity * Mathf.Exp(-damping * deltaTime);
        }

        /// <summary>
        /// Smallest distance from the focus point (bottom center of the area) at which the whole box
        /// <paramref name="areaSize"/> (x width, y height above ground, z depth) fits on screen with a perspective camera.
        /// <paramref name="margin"/> 1.05 keeps 5% free space at the screen edge.
        /// </summary>
        public static float DistanceToFit(Vector3 areaSize, Quaternion rotation, float verticalFov, float aspect, float margin)
        {
            float tanV = Mathf.Tan(verticalFov * 0.5f * Mathf.Deg2Rad);
            float tanH = tanV * aspect;
            Quaternion toCamera = Quaternion.Inverse(rotation);
            float hx = areaSize.x * 0.5f, hz = areaSize.z * 0.5f;
            float distance = 0f;

            for (int i = 0; i < 8; i++)
            {
                var corner = new Vector3((i & 1) == 0 ? -hx : hx, (i & 2) == 0 ? 0f : areaSize.y, (i & 4) == 0 ? -hz : hz);
                Vector3 p = toCamera * corner; // corner relative to the focus, in camera axes (x right, y up, z forward)
                // On screen when |x| <= (z + d) * tanH and |y| <= (z + d) * tanV.
                distance = Mathf.Max(distance, Mathf.Abs(p.x) * margin / tanH - p.z);
                distance = Mathf.Max(distance, Mathf.Abs(p.y) * margin / tanV - p.z);
            }
            return distance;
        }
    }
}
