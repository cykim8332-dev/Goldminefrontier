using System.Collections.Generic;
using System.Linq;
using GoldMineFrontier.Input;
using NUnit.Framework;
using UnityEngine;

namespace GoldMineFrontier.Tests.EditMode
{
    /// <summary>
    /// STEP 032: mouse/touch → common commands, and the gesture conflict rules.
    /// (마우스·터치 → 공통 명령 변환과 제스처 충돌 규칙)
    /// </summary>
    public class GestureRecognizerTests
    {
        private GestureRecognizer _rec;
        private List<InputCommand> _all;
        private List<string> _finished;
        private float _time;

        [SetUp]
        public void SetUp()
        {
            _rec = new GestureRecognizer { DragThresholdPixels = 30f, TapMaxDuration = 0.35f, PinchThreshold = 0.06f, RotateThresholdDegrees = 10f };
            _all = new List<InputCommand>();
            _finished = new List<string>();
            _rec.GestureFinished += s => _finished.Add(s);
            _time = 0f;
        }

        /// <summary>Feeds one frame: pairs of (id, x, y). Returns the commands of that frame.</summary>
        private List<InputCommand> Frame(float dt, params float[] idXY)
        {
            _time += dt;
            var pointers = new List<PointerSample>();
            for (int i = 0; i < idXY.Length; i += 3)
            {
                pointers.Add(new PointerSample((int)idXY[i], new Vector2(idXY[i + 1], idXY[i + 2])));
            }
            var output = new List<InputCommand>();
            _rec.UpdatePointers(pointers, _time, output);
            _all.AddRange(output);
            return output;
        }

        private IEnumerable<InputCommand> Of(InputCommandType type) => _all.Where(c => c.Type == type);

        // ---------- tap ----------

        [Test]
        public void QuickTouch_IsTap_AtReleasePoint()
        {
            Frame(0.016f, 1, 100, 100);
            Frame(0.016f, 1, 105, 102); // small wobble below the threshold
            List<InputCommand> release = Frame(0.05f);

            Assert.AreEqual(1, release.Count);
            Assert.AreEqual(InputCommandType.Tap, release[0].Type);
            Assert.AreEqual(new Vector2(105, 102), release[0].ScreenPosition);
            Assert.AreEqual(0, Of(InputCommandType.Pan).Count());
            StringAssert.StartsWith("Tap", _finished.Single());
        }

        [Test]
        public void LongPress_IsNotTap()
        {
            Frame(0.016f, 1, 100, 100);
            Frame(0.5f, 1, 100, 100);
            Assert.IsEmpty(Frame(0.016f));
            Assert.IsEmpty(_all);
        }

        // ---------- drag on something grabbable (STEP 092) ----------

        [Test]
        public void DragStartingOnAGrabbableThing_IsDrag_NotPan()
        {
            _rec.CanGrab = p => p.x < 200f; // the left part of the screen can be grabbed
            Frame(0.016f, 1, 100, 100);
            List<InputCommand> first = Frame(0.016f, 1, 140, 100);
            Frame(0.016f, 1, 260, 120); // leaving the grabbable part does not turn it into a pan
            Frame(0.016f);

            Assert.AreEqual(InputCommandType.Drag, first.Single().Type);
            Assert.AreEqual(new Vector2(40, 0), first.Single().Delta);
            Assert.AreEqual(new Vector2(140, 100), first.Single().ScreenPosition);
            Assert.AreEqual(0, Of(InputCommandType.Pan).Count(), "the map does not move");
            Vector2 total = Of(InputCommandType.Drag).Aggregate(Vector2.zero, (sum, c) => sum + c.Delta);
            Assert.AreEqual(new Vector2(160, 20), total);
            StringAssert.StartsWith("Drag total", _finished.Single());

            // A drag starting elsewhere is still a pan, and a short touch on the grabbable part is still a tap.
            Frame(0.016f, 1, 500, 100);
            Frame(0.016f, 1, 560, 100);
            Frame(0.016f);
            Assert.AreEqual(1, Of(InputCommandType.Pan).Count());
            Frame(0.016f, 1, 100, 100);
            Assert.AreEqual(InputCommandType.Tap, Frame(0.05f).Single().Type);
        }

        [Test]
        public void GestureStartTime_IsWhenTheTouchBegan_KeptUntilItsTap()
        {
            Assert.AreEqual(float.NegativeInfinity, _rec.GestureStartTime);
            Frame(0.016f, 1, 100, 100);
            float first = _time;
            Assert.AreEqual(first, _rec.GestureStartTime);
            Frame(0.016f, 1, 100, 100, 2, 300, 100); // a second finger is the same gesture
            Assert.AreEqual(first, _rec.GestureStartTime);
            Frame(0.016f);
            Frame(0.016f, 1, 200, 200);
            float second = _time;
            Assert.AreEqual(second, _rec.GestureStartTime);
            Assert.AreEqual(InputCommandType.Tap, Frame(0.05f).Single().Type);
            Assert.AreEqual(second, _rec.GestureStartTime, "the tap still carries its touch's start");
        }

        [Test]
        public void SecondFingerDuringDrag_SwitchesToTwoFingerGesture()
        {
            _rec.CanGrab = p => true;
            Frame(0.016f, 1, 100, 100);
            Frame(0.016f, 1, 150, 100);
            Frame(0.016f, 1, 150, 100, 2, 400, 100);
            Frame(0.016f, 1, 100, 100, 2, 450, 100); // pinch out
            Frame(0.016f);
            Assert.AreEqual(1, Of(InputCommandType.Drag).Count());
            Assert.AreEqual(1, Of(InputCommandType.Zoom).Count());
            Assert.AreEqual(0, Of(InputCommandType.Pan).Count());
        }

        // ---------- pan ----------

        [Test]
        public void Drag_BecomesPan_FollowsFinger_AndIsNotTap()
        {
            Frame(0.016f, 1, 100, 100);
            Frame(0.016f, 1, 120, 100);                  // below threshold: nothing yet
            List<InputCommand> first = Frame(0.016f, 1, 140, 100); // 40 px: becomes a pan
            Frame(0.016f, 1, 150, 110);
            Frame(0.016f);

            Assert.AreEqual(InputCommandType.Pan, first.Single().Type);
            Assert.AreEqual(new Vector2(40, 0), first.Single().Delta, "first pan catches up from the touch start");
            Vector2 total = Of(InputCommandType.Pan).Aggregate(Vector2.zero, (sum, c) => sum + c.Delta);
            Assert.AreEqual(new Vector2(50, 10), total, "map moves exactly as far as the finger");
            Assert.AreEqual(0, Of(InputCommandType.Tap).Count());
            StringAssert.StartsWith("Pan total", _finished.Single());
        }

        [Test]
        public void MouseLeftButton_BehavesLikeOneFinger()
        {
            int mouse = GestureRecognizer.MousePointerId;
            Frame(0.016f, mouse, 10, 10);
            Frame(0.016f, mouse, 60, 10);
            Frame(0.016f);
            Assert.AreEqual(new Vector2(50, 0), Of(InputCommandType.Pan).Single().Delta);
        }

        // ---------- pinch / twist ----------

        [Test]
        public void Pinch_ZoomsOnly_EvenWithSmallTwist()
        {
            Frame(0.016f, 1, 400, 300, 2, 500, 300);    // distance 100
            Frame(0.016f, 1, 380, 300, 2, 520, 303);    // spread to ~140, tiny twist
            Frame(0.016f, 1, 350, 290, 2, 550, 312);    // ~201, twist ~6 deg
            Frame(0.016f, 1, 340, 280, 2, 560, 330);    // keeps twisting after zoom locked
            Frame(0.016f);

            float factor = Of(InputCommandType.Zoom).Aggregate(1f, (p, c) => p * c.Value);
            float expected = Vector2.Distance(new Vector2(340, 280), new Vector2(560, 330)) / 100f;
            Assert.AreEqual(expected, factor, 1e-3f, "total zoom = final finger distance / start distance");
            Assert.Greater(factor, 1f, "spreading fingers zooms in");
            Assert.AreEqual(0, Of(InputCommandType.Rotate).Count(), "zoom locked: no rotation mixed in");
            Assert.AreEqual(0, Of(InputCommandType.Pan).Count() + Of(InputCommandType.Tap).Count());
        }

        [Test]
        public void PinchIn_ZoomsOut()
        {
            Frame(0.016f, 1, 300, 300, 2, 500, 300);
            Frame(0.016f, 1, 350, 300, 2, 450, 300);
            Frame(0.016f);
            Assert.Less(Of(InputCommandType.Zoom).Single().Value, 1f);
        }

        [Test]
        public void Twist_RotatesOnly()
        {
            Vector2 center = new Vector2(400, 300);
            Frame(0.016f, 1, 350, 300, 2, 450, 300);
            foreach (float deg in new[] { 5f, 15f, 30f })
            {
                Vector2 offset = new Vector2(Mathf.Cos(deg * Mathf.Deg2Rad), Mathf.Sin(deg * Mathf.Deg2Rad)) * 50f;
                Frame(0.016f, 1, center.x - offset.x, center.y - offset.y, 2, center.x + offset.x, center.y + offset.y);
            }
            Frame(0.016f);

            float total = Of(InputCommandType.Rotate).Sum(c => c.Value);
            Assert.AreEqual(30f, total, 0.01f, "counter-clockwise twist of 30 degrees");
            Assert.AreEqual(0, Of(InputCommandType.Zoom).Count(), "rotation locked: no zoom mixed in");
            Assert.AreEqual(center, Of(InputCommandType.Rotate).First().ScreenPosition);
        }

        [Test]
        public void AfterTwoFingers_RemainingFinger_DoesNotPan_UntilAllLifted()
        {
            Frame(0.016f, 1, 300, 300, 2, 500, 300);
            Frame(0.016f, 1, 250, 300, 2, 550, 300);    // zoom
            Frame(0.016f, 1, 250, 300);                 // finger 2 lifted
            Frame(0.016f, 1, 400, 380);                 // finger 1 drags far
            Frame(0.016f);                              // all lifted: no tap
            Assert.AreEqual(0, Of(InputCommandType.Pan).Count() + Of(InputCommandType.Tap).Count());

            // A fresh gesture works normally again.
            Frame(0.016f, 3, 100, 100);
            Frame(0.016f, 3, 200, 100);
            Assert.AreEqual(1, Of(InputCommandType.Pan).Count());
        }

        [Test]
        public void SecondFinger_DuringPan_StopsPan_AndStartsTwoFinger()
        {
            Frame(0.016f, 1, 100, 100);
            Frame(0.016f, 1, 200, 100);                 // pan
            int pans = Of(InputCommandType.Pan).Count();
            Frame(0.016f, 1, 210, 100, 2, 310, 100);    // second finger
            Frame(0.016f, 1, 160, 100, 2, 360, 100);    // spread: zoom
            Frame(0.016f);

            Assert.AreEqual(pans, Of(InputCommandType.Pan).Count(), "no pan while two fingers are down");
            Assert.AreEqual(1, Of(InputCommandType.Zoom).Count());
            Assert.AreEqual(0, Of(InputCommandType.Tap).Count());
        }

        // ---------- UI ----------

        [Test]
        public void GestureStartingOnUi_IsIgnored()
        {
            _rec.IsOverUi = p => p.x < 50; // a button strip on the left edge
            Frame(0.016f, 1, 10, 100);
            Frame(0.016f, 1, 300, 100);   // drags out of the button onto the map
            Frame(0.016f);
            Assert.IsEmpty(_all, "touching a button must not move the map or select");

            Frame(0.016f, 2, 200, 100);
            Frame(0.016f);
            Assert.AreEqual(InputCommandType.Tap, _all.Single().Type, "touch on the map still works");
        }

        [Test]
        public void QuickTapEndingOnUi_IsNotAMapTap()
        {
            // STEP 092 (phone): the button check missed the start of a very quick tap; the end is checked too.
            bool uiReady = false;
            _rec.IsOverUi = p => uiReady && p.x < 50;
            Frame(0.016f, 1, 10, 100); // the check misses at the start
            uiReady = true;
            Frame(0.016f);
            Assert.IsEmpty(_all, "a tap on a button never reaches the map");
            StringAssert.StartsWith("Tap on UI ignored", _finished.Single());
        }

        [Test]
        public void FingerLandingOnUi_DuringPan_StopsTheGesture()
        {
            _rec.IsOverUi = p => p.x < 50;
            Frame(0.016f, 1, 300, 100);
            Frame(0.016f, 1, 400, 100);   // pan
            int pans = Of(InputCommandType.Pan).Count();
            Frame(0.016f, 1, 450, 100, 2, 10, 10);
            Frame(0.016f, 1, 500, 100, 2, 10, 10);
            Frame(0.016f);
            Assert.AreEqual(pans, Of(InputCommandType.Pan).Count());
            Assert.AreEqual(0, Of(InputCommandType.Zoom).Count() + Of(InputCommandType.Rotate).Count());
        }

        // ---------- blocking ----------

        [Test]
        public void Cancel_IgnoresHeldFinger_UntilReleased()
        {
            Frame(0.016f, 1, 100, 100);
            Frame(0.016f, 1, 200, 100);
            int pans = Of(InputCommandType.Pan).Count();
            _rec.Cancel();                 // e.g. a popup opened
            Frame(0.016f, 1, 300, 100);
            Frame(0.016f);
            Assert.AreEqual(pans, Of(InputCommandType.Pan).Count());
            Assert.AreEqual(0, Of(InputCommandType.Tap).Count());

            Frame(0.016f, 2, 100, 100);
            Frame(0.016f);
            Assert.AreEqual(1, Of(InputCommandType.Tap).Count(), "next touch works again");
        }

        [Test]
        public void FingerSwappedWithoutRelease_IsIgnored()
        {
            Frame(0.016f, 1, 100, 100);
            Frame(0.016f, 2, 400, 100);   // id changed in one frame (device glitch)
            Frame(0.016f, 2, 500, 100);
            Frame(0.016f);
            Assert.IsEmpty(_all);
        }

        // ---------- mouse wheel / right drag ----------

        [Test]
        public void MouseWheel_Zooms_PerNotch_AndIgnoresUi()
        {
            var output = new List<InputCommand>();
            _rec.MouseWheel(1f, new Vector2(300, 300), output);
            _rec.MouseWheel(-1f, new Vector2(300, 300), output);
            _rec.MouseWheel(10f, new Vector2(300, 300), output); // clamped to 3 notches
            _rec.MouseWheel(0f, new Vector2(300, 300), output);
            Assert.AreEqual(3, output.Count);
            Assert.AreEqual(1.15f, output[0].Value, 1e-4f);
            Assert.AreEqual(1f / 1.15f, output[1].Value, 1e-4f);
            Assert.AreEqual(Mathf.Pow(1.15f, 3f), output[2].Value, 1e-4f);

            _rec.IsOverUi = p => true;
            output.Clear();
            _rec.MouseWheel(1f, new Vector2(10, 10), output);
            Assert.IsEmpty(output, "scrolling over UI does not zoom the map");
        }

        [Test]
        public void RightMouseDrag_Rotates_AndIgnoresPressOnUi()
        {
            var output = new List<InputCommand>();
            _rec.SecondaryDrag(true, new Vector2(100, 100), output);
            _rec.SecondaryDrag(true, new Vector2(140, 100), output);
            _rec.SecondaryDrag(false, new Vector2(140, 100), output);
            Assert.AreEqual(InputCommandType.Rotate, output.Single().Type);
            Assert.AreEqual(40f * 0.25f, output.Single().Value, 1e-4f);
            StringAssert.Contains("mouse", _finished.Single());

            _rec.IsOverUi = p => p.x < 50;
            output.Clear();
            _rec.SecondaryDrag(true, new Vector2(10, 100), output);
            _rec.SecondaryDrag(true, new Vector2(300, 100), output);
            _rec.SecondaryDrag(false, new Vector2(300, 100), output);
            Assert.IsEmpty(output);
        }
    }
}
