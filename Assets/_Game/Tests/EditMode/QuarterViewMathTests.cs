using GoldMineFrontier.UI;
using NUnit.Framework;
using UnityEngine;

namespace GoldMineFrontier.Tests.EditMode
{
    /// <summary>
    /// STEP 031: quarter-view camera math — angle, position and "whole mine fits on screen" for many screen shapes.
    /// (쿼터뷰 카메라 계산: 각도·위치·여러 화면 비율에서 광산 전체가 화면에 들어오는지)
    /// </summary>
    public class QuarterViewMathTests
    {
        private static readonly Vector3 MineSize = new Vector3(60f, 8f, 60f);

        // 4:3 tablet, 16:9, 20:9 (Galaxy A52s), 21:9 tall phones.
        private static readonly float[] Aspects = { 4f / 3f, 16f / 9f, 20f / 9f, 21f / 9f };

        [Test]
        public void ViewRotation_LooksDownDiagonally()
        {
            Vector3 forward = QuarterViewMath.ViewRotation(45f, 50f) * Vector3.forward;
            Assert.Less(forward.y, 0f, "camera looks down");
            Assert.AreEqual(-Mathf.Sin(50f * Mathf.Deg2Rad), forward.y, 1e-4f, "pitch 50 degrees");
            Assert.AreEqual(forward.x, forward.z, 1e-4f, "yaw 45: looks along the mine diagonal");
        }

        [Test]
        public void CameraPosition_IsDistanceBehindFocus_AndAboveGround()
        {
            Quaternion rot = QuarterViewMath.ViewRotation(45f, 50f);
            var focus = new Vector3(5f, 0f, -3f);
            Vector3 pos = QuarterViewMath.CameraPosition(focus, rot, 100f);
            Assert.AreEqual(100f, Vector3.Distance(pos, focus), 1e-3f);
            Assert.Greater(pos.y, 0f);
            Vector3 toFocus = (focus - pos).normalized;
            Assert.Greater(Vector3.Dot(toFocus, rot * Vector3.forward), 0.9999f, "focus is at the screen center");
        }

        [Test]
        public void HorizontalFov_GrowsWithAspect()
        {
            Assert.AreEqual(35f, QuarterViewMath.HorizontalFov(35f, 1f), 1e-3f);
            Assert.Greater(QuarterViewMath.HorizontalFov(35f, 20f / 9f), QuarterViewMath.HorizontalFov(35f, 16f / 9f));
        }

        [Test]
        public void WholeMine_FitsOnScreen_ForEveryAspect()
        {
            var go = new GameObject("TestCamera");
            try
            {
                Camera cam = go.AddComponent<Camera>();
                cam.fieldOfView = 35f;
                Quaternion rot = QuarterViewMath.ViewRotation(45f, 50f);
                foreach (float aspect in Aspects)
                {
                    cam.aspect = aspect;
                    float d = QuarterViewMath.DistanceToFit(MineSize, rot, 35f, aspect, 1.05f);
                    go.transform.SetPositionAndRotation(QuarterViewMath.CameraPosition(Vector3.zero, rot, d), rot);

                    float maxEdge = 0f;
                    foreach (Vector3 corner in Corners(MineSize))
                    {
                        Vector3 v = cam.WorldToViewportPoint(corner);
                        Assert.Greater(v.z, 0f, "corner in front of camera");
                        Assert.That(v.x, Is.InRange(0f, 1f), "aspect " + aspect + " corner " + corner + " x");
                        Assert.That(v.y, Is.InRange(0f, 1f), "aspect " + aspect + " corner " + corner + " y");
                        maxEdge = Mathf.Max(maxEdge, Mathf.Abs(v.x - 0.5f) * 2f, Mathf.Abs(v.y - 0.5f) * 2f);
                    }
                    // Fitted tightly: the outermost corner uses most of the screen (not tiny in the middle).
                    Assert.That(maxEdge, Is.InRange(0.9f, 0.96f), "aspect " + aspect + " fill");
                }
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void WiderScreen_NeverNeedsMoreDistance()
        {
            Quaternion rot = QuarterViewMath.ViewRotation(45f, 50f);
            float previous = float.MaxValue;
            foreach (float aspect in Aspects)
            {
                float d = QuarterViewMath.DistanceToFit(MineSize, rot, 35f, aspect, 1.05f);
                Assert.LessOrEqual(d, previous + 1e-3f, "aspect " + aspect);
                previous = d;
            }
        }

        [Test]
        public void BiggerMargin_MovesCameraBack()
        {
            Quaternion rot = QuarterViewMath.ViewRotation(45f, 50f);
            Assert.Greater(QuarterViewMath.DistanceToFit(MineSize, rot, 35f, 2f, 1.2f),
                QuarterViewMath.DistanceToFit(MineSize, rot, 35f, 2f, 1.0f));
        }

        private static Vector3[] Corners(Vector3 size)
        {
            float hx = size.x / 2f, hz = size.z / 2f;
            return new[]
            {
                new Vector3(-hx, 0, -hz), new Vector3(hx, 0, -hz), new Vector3(-hx, 0, hz), new Vector3(hx, 0, hz),
                new Vector3(-hx, size.y, -hz), new Vector3(hx, size.y, -hz), new Vector3(-hx, size.y, hz), new Vector3(hx, size.y, hz),
            };
        }
    }
}
