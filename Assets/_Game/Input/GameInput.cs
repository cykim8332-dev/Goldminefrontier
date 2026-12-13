using System;
using System.Collections.Generic;
using GoldMineFrontier.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using EnhancedTouch = UnityEngine.InputSystem.EnhancedTouch;

namespace GoldMineFrontier.Input
{
    /// <summary>
    /// Reads mouse and touch (Input System only) once per frame and publishes this frame's common commands
    /// in <see cref="Commands"/>. Put it on a child of GameBootstrap; it starts as a game system (InitOrder Input).
    /// Consumers read <see cref="Current"/>.Commands in Update/LateUpdate and never read devices themselves.
    /// Input can be paused with <see cref="AddBlocker"/> (e.g. while a popup is open).
    /// (마우스·터치를 읽어 이번 프레임의 공통 명령 목록을 만든다. 팝업 등으로 잠시 끌 수 있다)
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    [DisallowMultipleComponent]
    public sealed class GameInput : MonoBehaviour, IGameSystem
    {
        private const string LogCategory = "Input";

        [Header("Touch")]
        [Tooltip("Finger movement (millimeters on the screen) after which a touch becomes a drag instead of a tap.")]
        [Range(0.5f, 10f)] [SerializeField] private float _dragThresholdMm = 3f;

        [Tooltip("Longest press in seconds that still counts as a tap.")]
        [Range(0.1f, 1f)] [SerializeField] private float _tapMaxDuration = 0.35f;

        [Tooltip("Finger distance change (0.06 = 6%) that starts pinch zoom.")]
        [Range(0.01f, 0.3f)] [SerializeField] private float _pinchThreshold = 0.06f;

        [Tooltip("Two-finger twist in degrees that starts rotation.")]
        [Range(2f, 45f)] [SerializeField] private float _rotateThresholdDegrees = 10f;

        [Header("Mouse")]
        [Tooltip("Zoom factor per mouse wheel notch.")]
        [Range(1.01f, 2f)] [SerializeField] private float _wheelZoomPerNotch = 1.15f;

        [Tooltip("Rotation degrees per pixel of right-button horizontal drag.")]
        [Range(0.05f, 2f)] [SerializeField] private float _rotateDegreesPerPixel = 0.25f;

        [Header("Development")]
        [Tooltip("Log one line per finished gesture (editor and development builds only).")]
        [SerializeField] private bool _logGestures = true;

        private readonly GestureRecognizer _recognizer = new GestureRecognizer();
        private readonly List<InputCommand> _commands = new List<InputCommand>();
        private readonly List<InputCommand> _discarded = new List<InputCommand>();
        private readonly List<PointerSample> _pointers = new List<PointerSample>();
        private readonly HashSet<string> _blockers = new HashSet<string>();
        private bool _initialized;
        private bool _enabledEnhancedTouch;
        private Func<Vector2, bool> _uiHitTest;

        /// <summary>The running input system, or null before start / after shutdown.</summary>
        public static GameInput Current { get; private set; }

        /// <summary>Commands produced this frame (cleared at the start of every frame).</summary>
        public IReadOnlyList<InputCommand> Commands => _commands;

        /// <summary>False while any blocker is active.</summary>
        public bool IsEnabled => _blockers.Count == 0;

        /// <summary>Fingers (or the left mouse button) down this frame. Used e.g. to stop a camera glide when the screen is touched.</summary>
        public int ActivePointerCount => _pointers.Count;

        public string SystemName => "GameInput";

        public int InitOrder => SystemInitOrder.Input;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Current = null;
        }

        public void Initialize()
        {
            if (!EnhancedTouch.EnhancedTouchSupport.enabled)
            {
                EnhancedTouch.EnhancedTouchSupport.Enable();
                _enabledEnhancedTouch = true;
            }
            ApplySettings();
            _recognizer.GestureFinished += OnGestureFinished;
            Current = this;
            _initialized = true;
        }

        public void Shutdown()
        {
            _recognizer.GestureFinished -= OnGestureFinished;
            if (_enabledEnhancedTouch)
            {
                EnhancedTouch.EnhancedTouchSupport.Disable();
                _enabledEnhancedTouch = false;
            }
            if (Current == this)
            {
                Current = null;
            }
            _commands.Clear();
            _initialized = false;
        }

        /// <summary>Pauses input for a reason (e.g. "popup.recruit"). Returns false for empty or already active reasons.</summary>
        public bool AddBlocker(string reason)
        {
            if (string.IsNullOrWhiteSpace(reason) || !_blockers.Add(reason))
            {
                return false;
            }
            if (_blockers.Count == 1)
            {
                _recognizer.Cancel();
                _commands.Clear();
                GameLog.Info(LogCategory, "Input paused: " + reason + ".", this);
            }
            return true;
        }

        /// <summary>Removes a blocker. Input resumes when none are left. Returns false if the reason was not active.</summary>
        public bool RemoveBlocker(string reason)
        {
            if (reason == null || !_blockers.Remove(reason))
            {
                return false;
            }
            if (_blockers.Count == 0)
            {
                GameLog.Info(LogCategory, "Input resumed.", this);
            }
            return true;
        }

        /// <summary>Sets the "is this screen point over UI?" check (provided by the UI module).</summary>
        public void SetUiHitTest(Func<Vector2, bool> hitTest)
        {
            _uiHitTest = hitTest;
            _recognizer.IsOverUi = hitTest;
        }

        /// <summary>Removes the UI check, only if it is still the given one (an old scene may unload after a new one registered).</summary>
        public void ClearUiHitTest(Func<Vector2, bool> hitTest)
        {
            if (_uiHitTest == hitTest)
            {
                SetUiHitTest(null);
            }
        }

        /// <summary>
        /// Sets the "can this screen point be grabbed?" check (STEP 092, e.g. by the building preview): a one-finger drag starting there
        /// gives <see cref="InputCommandType.Drag"/> instead of Pan. Null = nothing can be grabbed.
        /// </summary>
        public void SetGrabTest(Func<Vector2, bool> canGrab) => _recognizer.CanGrab = canGrab;

        /// <summary>Removes the grab check, only if it is still the given one.</summary>
        public void ClearGrabTest(Func<Vector2, bool> canGrab)
        {
            if (_recognizer.CanGrab == canGrab)
            {
                _recognizer.CanGrab = null;
            }
        }

        /// <summary>When the current (or last) finger gesture began (unscaled time, seconds).</summary>
        public float GestureStartTime => _recognizer.GestureStartTime;

        /// <summary>True when a grab check is registered.</summary>
        public bool HasGrabTest => _recognizer.CanGrab != null;

        /// <summary>True when a UI check is registered.</summary>
        public bool HasUiHitTest => _uiHitTest != null;

        /// <summary>True if this check is the one currently used.</summary>
        public bool UsesUiHitTest(Func<Vector2, bool> hitTest) => _uiHitTest == hitTest;

        private void Update()
        {
            if (!_initialized)
            {
                return;
            }

            _commands.Clear();
            ReadPointers();
            float time = Time.unscaledTime; // input keeps working while the game is paused
            Mouse mouse = Mouse.current;

            // While blocked, still track fingers (so a held finger is not mistaken for a new one later) but drop the output.
            List<InputCommand> output = IsEnabled ? _commands : _discarded;
            if (!IsEnabled)
            {
                _recognizer.Cancel();
            }

            _recognizer.UpdatePointers(_pointers, time, output);
            if (mouse != null)
            {
                _recognizer.SecondaryDrag(mouse.rightButton.isPressed, mouse.position.ReadValue(), output);
                if (IsEnabled)
                {
                    // Scroll is normalized to about 1 per wheel notch (InputSettings.scrollDeltaBehavior = UniformAcrossAllPlatforms).
                    _recognizer.MouseWheel(mouse.scroll.ReadValue().y, mouse.position.ReadValue(), output);
                }
            }
            _discarded.Clear();
        }

        private void ReadPointers()
        {
            _pointers.Clear();
            foreach (EnhancedTouch.Touch touch in EnhancedTouch.Touch.activeTouches)
            {
                UnityEngine.InputSystem.TouchPhase phase = touch.phase;
                if (phase != UnityEngine.InputSystem.TouchPhase.Ended && phase != UnityEngine.InputSystem.TouchPhase.Canceled)
                {
                    _pointers.Add(new PointerSample(touch.touchId, touch.screenPosition));
                }
            }

            // Mouse acts as one finger only when no real touch is active.
            Mouse mouse = Mouse.current;
            if (_pointers.Count == 0 && mouse != null && mouse.leftButton.isPressed)
            {
                _pointers.Add(new PointerSample(GestureRecognizer.MousePointerId, mouse.position.ReadValue()));
            }
        }

        private void ApplySettings()
        {
            float dpi = Screen.dpi > 0f ? Screen.dpi : 160f; // some devices report 0
            _recognizer.DragThresholdPixels = Mathf.Max(8f, _dragThresholdMm / 25.4f * dpi);
            _recognizer.TapMaxDuration = _tapMaxDuration;
            _recognizer.PinchThreshold = _pinchThreshold;
            _recognizer.RotateThresholdDegrees = _rotateThresholdDegrees;
            _recognizer.WheelZoomPerNotch = _wheelZoomPerNotch;
            _recognizer.RotateDegreesPerPixel = _rotateDegreesPerPixel;
        }

        private void OnGestureFinished(string summary)
        {
            if (_logGestures)
            {
                GameLog.Info(LogCategory, summary, this);
            }
        }
    }
}
