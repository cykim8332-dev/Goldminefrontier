using System;
using System.Collections.Generic;
using GoldMineFrontier.Core;
using GoldMineFrontier.Input;
using UnityEngine;

namespace GoldMineFrontier.UI
{
    /// <summary>
    /// Picks the object under a tap (STEP 036). Reads only Tap commands from GameInput
    /// (taps that started on a UI button are already removed there). A ray from the camera through the tap point
    /// hits colliders on the "Selectable" layer only; ground, boundary and decoration are never selected.
    /// Small objects (a miner seen from far away) are also picked when the tap lands within a few millimeters of them.
    /// Tapping empty ground clears the selection. Only one object is selected at a time.
    /// (탭한 곳의 물체를 고른다: 선택 가능 레이어만, 작은 물체는 손가락 근처까지 허용, 빈 곳 탭 = 선택 해제)
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SelectionController : MonoBehaviour
    {
        private const string LogCategory = "Selection";
        private const float MaxRayDistance = 2000f;
        private const float FallbackDpi = 160f;

        [Tooltip("Camera the taps are measured from. Empty = the camera on this object, then Camera.main.")]
        [SerializeField] private Camera _camera;

        [Tooltip("How close (millimeters on the screen) a tap must land to a small object to still pick it.")]
        [Range(0f, 10f)] [SerializeField] private float _tapToleranceMm = 3f;

        [Tooltip("Log one line when the selection changes (editor and development builds only).")]
        [SerializeField] private bool _logSelection = true;

        private int _layerMask;

        /// <summary>The selected object, or null.</summary>
        public SelectableObject Current { get; private set; }

        /// <summary>While true taps select nothing (STEP 092: the building preview uses the taps).</summary>
        public bool IsPaused { get; set; }

        /// <summary>Raised after the selection changes (argument: the new selection or null). UI module only.</summary>
        public event Action<SelectableObject> SelectionChanged;

        /// <summary>Tap tolerance converted to pixels for this screen.</summary>
        public float TapTolerancePixels
        {
            get
            {
                float dpi = Screen.dpi > 0f ? Screen.dpi : FallbackDpi;
                return _tapToleranceMm / 25.4f * dpi;
            }
        }

        private void Awake()
        {
            EnsureRefs();
        }

        private void LateUpdate()
        {
            GameInput input = GameInput.Current;
            if (input == null)
            {
                return;
            }
            ProcessFrame(input.Commands, input.IsEnabled);
        }

        /// <summary>Applies one frame of input. Called every frame with GameInput's data; tests call it directly.</summary>
        public void ProcessFrame(IReadOnlyList<InputCommand> commands, bool inputEnabled)
        {
            if (Current == null && !ReferenceEquals(Current, null))
            {
                SetSelection(null); // the selected object was destroyed
            }
            else if (Current != null && !Current.isActiveAndEnabled)
            {
                SetSelection(null); // hidden or disabled
            }

            if (!inputEnabled || IsPaused)
            {
                return; // a popup is open (taps go to it, not to the map) or the building preview uses the taps
            }
            for (int nCommand = 0; nCommand < commands.Count; nCommand++)
            {
                InputCommand command = commands[nCommand];
                if (command.Type == InputCommandType.Tap)
                {
                    SetSelection(TryPick(command.ScreenPosition, out SelectableObject picked) ? picked : null);
                }
            }
        }

        /// <summary>Finds the selectable object under a screen point (exact hit first, then the nearest one within the tolerance).</summary>
        public bool TryPick(Vector2 screenPosition, out SelectableObject picked)
        {
            EnsureRefs();
            picked = null;
            if (_camera == null || _layerMask == 0)
            {
                return false;
            }

            Ray ray = _camera.ScreenPointToRay(screenPosition);
            if (Physics.Raycast(ray, out RaycastHit hit, MaxRayDistance, _layerMask, QueryTriggerInteraction.Ignore))
            {
                picked = hit.collider.GetComponentInParent<SelectableObject>();
                if (picked != null)
                {
                    return true;
                }
            }

            // Nothing exactly under the finger: allow a small margin so tiny objects can still be tapped.
            if (!QuarterViewMath.TryRayToGround(ray, 0f, out Vector3 ground))
            {
                return false;
            }
            float radius = PickRadius(Vector3.Distance(ray.origin, ground), _camera.fieldOfView, Screen.height, TapTolerancePixels);
            if (radius <= 0f)
            {
                return false;
            }
            RaycastHit[] hits = Physics.SphereCastAll(ray, radius, MaxRayDistance, _layerMask, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue;
            foreach (RaycastHit h in hits)
            {
                SelectableObject candidate = h.collider.GetComponentInParent<SelectableObject>();
                if (candidate == null)
                {
                    continue;
                }
                float offRay = DistanceFromRay(ray, h.collider);
                if (offRay < best)
                {
                    best = offRay;
                    picked = candidate;
                }
            }
            return picked != null;
        }

        /// <summary>Selects an object (null clears). Raises <see cref="SelectionChanged"/> only when it changes.</summary>
        public void SetSelection(SelectableObject target)
        {
            if (ReferenceEquals(target, Current))
            {
                return; // (a destroyed selection is not the same reference as null, so it still gets cleared)
            }
            Current = target;
            if (_logSelection)
            {
                GameLog.Info(LogCategory, target != null
                    ? "Selected " + target.Kind + " \"" + target.DisplayName + "\"" + (target.Id.IsValid ? " (" + target.Id + ")" : "") + "."
                    : "Selection cleared.", this);
            }
            SelectionChanged?.Invoke(target);
        }

        /// <summary>
        /// World radius that covers <paramref name="tolerancePixels"/> on screen at <paramref name="distance"/> meters
        /// for a perspective camera with the given vertical field of view.
        /// </summary>
        public static float PickRadius(float distance, float verticalFovDegrees, float screenHeightPixels, float tolerancePixels)
        {
            if (distance <= 0f || screenHeightPixels <= 0f || tolerancePixels <= 0f || verticalFovDegrees <= 0f)
            {
                return 0f;
            }
            float metersPerPixel = 2f * distance * Mathf.Tan(verticalFovDegrees * 0.5f * Mathf.Deg2Rad) / screenHeightPixels;
            return metersPerPixel * tolerancePixels;
        }

        /// <summary>
        /// How far the collider's surface is from the tap line (0 = the line touches it).
        /// Walks a few times between "point on the line nearest the collider" and "point on the collider nearest that".
        /// </summary>
        private static float DistanceFromRay(Ray ray, Collider collider)
        {
            Vector3 onCollider = collider.bounds.center;
            Vector3 onRay = ray.origin;
            for (int i = 0; i < 4; i++)
            {
                onRay = ray.origin + ray.direction * Mathf.Max(0f, Vector3.Dot(onCollider - ray.origin, ray.direction));
                onCollider = collider.ClosestPoint(onRay);
            }
            return Vector3.Distance(onRay, onCollider);
        }

        private void EnsureRefs()
        {
            if (_camera == null)
            {
                _camera = GetComponent<Camera>();
                if (_camera == null)
                {
                    _camera = Camera.main;
                }
            }
            if (_layerMask == 0)
            {
                int layer = SelectableObject.Layer;
                if (layer >= 0)
                {
                    _layerMask = 1 << layer;
                }
                else
                {
                    GameLog.Error(LogCategory, "Layer \"" + SelectableObject.LayerName + "\" is missing (Project Settings → Tags and Layers).", this);
                }
            }
        }
    }
}
