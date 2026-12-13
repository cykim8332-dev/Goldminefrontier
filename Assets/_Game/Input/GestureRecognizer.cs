using System;
using System.Collections.Generic;
using UnityEngine;

namespace GoldMineFrontier.Input
{
    /// <summary>
    /// Turns raw pointer positions into common commands (pure C#, no device access, testable).
    /// Conflict rules (STEP 032):
    /// - One finger: Tap if released quickly without moving past the drag threshold, otherwise Pan — or Drag when it started on
    ///   something <see cref="CanGrab"/> says can be grabbed (STEP 092).
    /// - Two fingers: locks to Zoom OR Rotate, whichever passes its threshold first, until all fingers lift.
    ///   No Pan or Tap while/after two fingers until every finger is released (no jumps).
    /// - A gesture that starts on UI is ignored entirely until all fingers lift.
    /// - <see cref="Cancel"/> (input blocked) ignores held fingers until they are released.
    /// (손가락 위치를 공통 명령으로 변환. 제스처끼리 섞이지 않게 한 번에 한 종류만)
    /// </summary>
    public sealed class GestureRecognizer
    {
        public const int MousePointerId = -1;

        private enum Mode
        {
            None,
            Pending,
            Pan,
            Drag,
            TwoFinger,
            TwoFingerZoom,
            TwoFingerRotate,
            Consumed,
        }

        private readonly Dictionary<int, Vector2> _previous = new Dictionary<int, Vector2>();
        private Mode _mode = Mode.None;
        private int _primaryId;
        private Vector2 _startPosition;
        private Vector2 _lastPosition;
        private float _startTime;
        private int _firstId, _secondId;
        private float _startDistance, _lastDistance;
        private float _startAngle, _lastAngle;
        private Vector2 _panTotal;
        private bool _grabbed;
        private float _zoomTotal = 1f, _rotateTotal;

        private bool _secondaryActive;
        private bool _secondaryIgnored;
        private Vector2 _secondaryLast;
        private float _secondaryRotateTotal;

        /// <summary>Movement in pixels after which a touch becomes a drag (and can no longer be a tap).</summary>
        public float DragThresholdPixels { get; set; } = 30f;

        /// <summary>Longest press (seconds) that still counts as a tap.</summary>
        public float TapMaxDuration { get; set; } = 0.35f;

        /// <summary>Relative finger distance change (0.06 = 6%) that starts a pinch zoom.</summary>
        public float PinchThreshold { get; set; } = 0.06f;

        /// <summary>Twist angle in degrees that starts a two-finger rotation.</summary>
        public float RotateThresholdDegrees { get; set; } = 10f;

        /// <summary>Zoom factor per mouse wheel notch.</summary>
        public float WheelZoomPerNotch { get; set; } = 1.15f;

        /// <summary>Rotation degrees per pixel of right-mouse horizontal drag.</summary>
        public float RotateDegreesPerPixel { get; set; } = 0.25f;

        /// <summary>Returns true when a screen point is over UI (set by the UI module). Null = no UI.</summary>
        public Func<Vector2, bool> IsOverUi { get; set; }

        /// <summary>
        /// Returns true when a screen point is on something that can be grabbed (STEP 092, set by e.g. the building preview). A one-finger
        /// drag that starts there gives Drag commands instead of Pan, so the map stays still. Null = nothing can be grabbed.
        /// </summary>
        public Func<Vector2, bool> CanGrab { get; set; }

        /// <summary>
        /// When the current (or last) gesture began, on the clock given to <see cref="UpdatePointers"/>; a Tap or Drag belongs to that
        /// gesture. STEP 092 (phone): a very quick tap on a button reaches the buttons a frame before it reaches the input here, so a
        /// window that opens from that button sees the same touch start just after it opened — it ignores gestures that began then.
        /// </summary>
        public float GestureStartTime { get; private set; } = float.NegativeInfinity;

        /// <summary>Raised once when a gesture finishes, with a short summary (for development logs and tests).</summary>
        public event Action<string> GestureFinished;

        /// <summary>
        /// Processes the fingers that are down this frame. Pointers missing compared to the last call were released.
        /// </summary>
        public void UpdatePointers(IReadOnlyList<PointerSample> pointers, float time, List<InputCommand> output)
        {
            int count = pointers.Count;

            if (count == 0)
            {
                if (_mode == Mode.Pending && time - _startTime <= TapMaxDuration && CheckUi(_lastPosition))
                {
                    // Seen on the phone (STEP 092): a very quick tap on a button could pass the check at its start. A tap that ends
                    // on UI is the button's, never the map's.
                    Finish("Tap on UI ignored at " + _lastPosition);
                }
                else if (_mode == Mode.Pending && time - _startTime <= TapMaxDuration)
                {
                    output.Add(InputCommand.Tap(_lastPosition));
                    Finish("Tap at " + _lastPosition);
                }
                else
                {
                    FinishCurrent();
                }
                _mode = Mode.None;
                _previous.Clear();
                return;
            }

            if (_mode == Mode.None)
            {
                Begin(pointers, time);
            }
            else if (_mode != Mode.Consumed && StartedOverUi(pointers))
            {
                // A new finger landed on UI during a map gesture: stop the gesture.
                FinishCurrent();
                _mode = Mode.Consumed;
            }

            switch (_mode)
            {
                case Mode.Pending:
                case Mode.Pan:
                case Mode.Drag:
                    if (count >= 2)
                    {
                        FinishCurrent();
                        BeginTwoFinger(pointers);
                    }
                    else
                    {
                        UpdateOneFinger(pointers[0], output);
                    }
                    break;

                case Mode.TwoFinger:
                case Mode.TwoFingerZoom:
                case Mode.TwoFingerRotate:
                    if (count < 2)
                    {
                        FinishCurrent();
                        _mode = Mode.Consumed; // wait for all fingers to lift
                    }
                    else
                    {
                        UpdateTwoFinger(pointers, output);
                    }
                    break;
            }

            Remember(pointers);
        }

        /// <summary>Mouse wheel: <paramref name="notches"/> positive = away from the user = zoom in.</summary>
        public void MouseWheel(float notches, Vector2 position, List<InputCommand> output)
        {
            if (Mathf.Approximately(notches, 0f) || CheckUi(position))
            {
                return;
            }
            notches = Mathf.Clamp(notches, -3f, 3f);
            output.Add(InputCommand.Zoom(position, Mathf.Pow(WheelZoomPerNotch, notches)));
        }

        /// <summary>Right mouse button: horizontal drag rotates. Ignored if the press started on UI.</summary>
        public void SecondaryDrag(bool pressed, Vector2 position, List<InputCommand> output)
        {
            if (!pressed)
            {
                if (_secondaryActive && !_secondaryIgnored && !Mathf.Approximately(_secondaryRotateTotal, 0f))
                {
                    Finish("Rotate " + _secondaryRotateTotal.ToString("0.0") + " deg (mouse)");
                }
                _secondaryActive = false;
                return;
            }

            if (!_secondaryActive)
            {
                _secondaryActive = true;
                _secondaryIgnored = CheckUi(position);
                _secondaryLast = position;
                _secondaryRotateTotal = 0f;
                return;
            }

            float dx = position.x - _secondaryLast.x;
            _secondaryLast = position;
            if (_secondaryIgnored || Mathf.Approximately(dx, 0f))
            {
                return;
            }
            float degrees = dx * RotateDegreesPerPixel;
            _secondaryRotateTotal += degrees;
            output.Add(InputCommand.Rotate(position, degrees));
        }

        /// <summary>Stops the current gesture; fingers still down are ignored until released (input was blocked).</summary>
        public void Cancel()
        {
            if (_mode != Mode.None)
            {
                _mode = Mode.Consumed;
            }
            if (_secondaryActive)
            {
                _secondaryIgnored = true;
            }
        }

        private void Begin(IReadOnlyList<PointerSample> pointers, float time)
        {
            GestureStartTime = time;
            _panTotal = Vector2.zero;
            _zoomTotal = 1f;
            _rotateTotal = 0f;

            foreach (PointerSample p in pointers)
            {
                if (CheckUi(p.Position))
                {
                    _mode = Mode.Consumed;
                    return;
                }
            }

            if (pointers.Count >= 2)
            {
                BeginTwoFinger(pointers);
                return;
            }

            _mode = Mode.Pending;
            _primaryId = pointers[0].Id;
            _startPosition = pointers[0].Position;
            _lastPosition = _startPosition;
            _startTime = time;
            _grabbed = CanGrab != null && CanGrab(_startPosition);
        }

        private void UpdateOneFinger(PointerSample p, List<InputCommand> output)
        {
            if (p.Id != _primaryId)
            {
                // The finger changed without a frame of zero fingers: treat as a new, ignored gesture.
                FinishCurrent();
                _mode = Mode.Consumed;
                return;
            }

            if (_mode == Mode.Pending)
            {
                if ((p.Position - _startPosition).magnitude > DragThresholdPixels)
                {
                    _mode = _grabbed ? Mode.Drag : Mode.Pan;
                    EmitPan(p.Position, p.Position - _startPosition, output);
                }
            }
            else
            {
                Vector2 delta = p.Position - _lastPosition;
                if (delta != Vector2.zero)
                {
                    EmitPan(p.Position, delta, output);
                }
            }
            _lastPosition = p.Position;
        }

        private void EmitPan(Vector2 position, Vector2 delta, List<InputCommand> output)
        {
            _panTotal += delta;
            output.Add(_mode == Mode.Drag ? InputCommand.Drag(position, delta) : InputCommand.Pan(position, delta));
        }

        private void BeginTwoFinger(IReadOnlyList<PointerSample> pointers)
        {
            _mode = Mode.TwoFinger;
            _firstId = pointers[0].Id;
            _secondId = pointers[1].Id;
            Measure(pointers[0].Position, pointers[1].Position, out _startDistance, out _startAngle);
            _lastDistance = _startDistance;
            _lastAngle = _startAngle;
            _zoomTotal = 1f;
            _rotateTotal = 0f;
        }

        private void UpdateTwoFinger(IReadOnlyList<PointerSample> pointers, List<InputCommand> output)
        {
            if (!TryFind(pointers, _firstId, out Vector2 a) || !TryFind(pointers, _secondId, out Vector2 b))
            {
                // One tracked finger lifted while others remain: re-anchor on the current pair (no jump).
                Mode locked = _mode;
                BeginTwoFinger(pointers);
                _mode = locked;
                return;
            }

            Measure(a, b, out float distance, out float angle);
            Vector2 center = (a + b) * 0.5f;
            if (_startDistance < 1f)
            {
                return; // fingers on the same spot: nothing measurable
            }

            switch (_mode)
            {
                case Mode.TwoFinger:
                    float scale = distance / _startDistance;
                    float twist = Mathf.DeltaAngle(_startAngle, angle);
                    if (Mathf.Abs(scale - 1f) >= PinchThreshold)
                    {
                        _mode = Mode.TwoFingerZoom;
                        EmitZoom(center, scale, output);
                    }
                    else if (Mathf.Abs(twist) >= RotateThresholdDegrees)
                    {
                        _mode = Mode.TwoFingerRotate;
                        EmitRotate(center, twist, output);
                    }
                    break;

                case Mode.TwoFingerZoom:
                    if (_lastDistance >= 1f && !Mathf.Approximately(distance, _lastDistance))
                    {
                        EmitZoom(center, distance / _lastDistance, output);
                    }
                    break;

                case Mode.TwoFingerRotate:
                    float step = Mathf.DeltaAngle(_lastAngle, angle);
                    if (!Mathf.Approximately(step, 0f))
                    {
                        EmitRotate(center, step, output);
                    }
                    break;
            }

            _lastDistance = distance;
            _lastAngle = angle;
        }

        private void EmitZoom(Vector2 center, float factor, List<InputCommand> output)
        {
            _zoomTotal *= factor;
            output.Add(InputCommand.Zoom(center, factor));
        }

        private void EmitRotate(Vector2 center, float degrees, List<InputCommand> output)
        {
            _rotateTotal += degrees;
            output.Add(InputCommand.Rotate(center, degrees));
        }

        private bool StartedOverUi(IReadOnlyList<PointerSample> pointers)
        {
            foreach (PointerSample p in pointers)
            {
                if (!_previous.ContainsKey(p.Id) && CheckUi(p.Position))
                {
                    return true;
                }
            }
            return false;
        }

        private bool CheckUi(Vector2 position) => IsOverUi != null && IsOverUi(position);

        private void Remember(IReadOnlyList<PointerSample> pointers)
        {
            _previous.Clear();
            foreach (PointerSample p in pointers)
            {
                _previous[p.Id] = p.Position;
            }
        }

        private void FinishCurrent()
        {
            switch (_mode)
            {
                case Mode.Pan:
                    Finish("Pan total " + _panTotal);
                    break;
                case Mode.Drag:
                    Finish("Drag total " + _panTotal);
                    break;
                case Mode.TwoFingerZoom:
                    Finish("Zoom total x" + _zoomTotal.ToString("0.00"));
                    break;
                case Mode.TwoFingerRotate:
                    Finish("Rotate total " + _rotateTotal.ToString("0.0") + " deg");
                    break;
            }
        }

        private void Finish(string summary)
        {
            GestureFinished?.Invoke(summary);
        }

        private static bool TryFind(IReadOnlyList<PointerSample> pointers, int id, out Vector2 position)
        {
            foreach (PointerSample p in pointers)
            {
                if (p.Id == id)
                {
                    position = p.Position;
                    return true;
                }
            }
            position = default;
            return false;
        }

        private static void Measure(Vector2 a, Vector2 b, out float distance, out float angleDegrees)
        {
            Vector2 d = b - a;
            distance = d.magnitude;
            angleDegrees = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
        }
    }
}
