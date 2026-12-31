using GoldMineFrontier.AI;
using GoldMineFrontier.Core;
using GoldMineFrontier.Input;
using GoldMineFrontier.Workers;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GoldMineFrontier.UI
{
    /// <summary>
    /// The guard post window's Move command (STEP 103): the window closes, a banner says "Tap the ground for the guards" (Cancel),
    /// and the next tap on the ground sends every guard there — if guards can walk there from the post; otherwise the banner says
    /// "Can't go there" and waits for another tap. Selection rests while it waits. (이동 명령: 땅을 눌러 경비원이 갈 자리 고르기)
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class GuardMovePicker : MonoBehaviour
    {
        /// <summary>The touch that pressed Move is not taken as the tap on the ground (seconds after it began).</summary>
        public const float StartTouchSeconds = 0.15f;

        [Tooltip("Selection rests while waiting for the tap. Empty = the SelectionController in the scene.")]
        [SerializeField] private SelectionController _selection;

        [Tooltip("Guards must be able to walk from their places at this post to the tapped spot.")]
        [SerializeField] private GuardSpawner _spawner;

        [Tooltip("Empty = the main camera.")]
        [SerializeField] private Camera _camera;

        [SerializeField] private GameObject _banner;
        [SerializeField] private TMP_Text _hintText;
        [SerializeField] private Button _cancelButton;

        private float _beganAt = float.NegativeInfinity;

        public bool IsActive { get; private set; }

        public TMP_Text HintText => _hintText;

        public Button CancelButton => _cancelButton;

        private void Awake()
        {
            _cancelButton?.onClick.AddListener(Cancel);
            SetBanner(false);
        }

        private void OnDestroy()
        {
            _cancelButton?.onClick.RemoveListener(Cancel);
            if (IsActive && _selection != null)
            {
                _selection.IsPaused = false;
            }
        }

        /// <summary>Starts waiting for the tap (closes the guard post window). False without guards or a guard system.</summary>
        public bool Begin()
        {
            GuardSystem guards = GuardSystem.Current;
            if (guards == null || guards.Tactics == null || guards.Hiring == null || guards.Hiring.Count == 0)
            {
                return false;
            }
            if (_selection == null)
            {
                _selection = FindAnyObjectByType<SelectionController>();
            }
            if (_selection != null)
            {
                _selection.SetSelection(null);
                _selection.IsPaused = true;
            }
            IsActive = true;
            _beganAt = Time.unscaledTime;
            SetHint(GuardFormat.MovePickText);
            SetBanner(true);
            return true;
        }

        /// <summary>Stops waiting; the guards keep the command they had (the Cancel button).</summary>
        public void Cancel() => End();

        /// <summary>
        /// Sends every guard to <paramref name="ground"/> when they can walk there from the post (public for tests). False (and
        /// "Can't go there", still waiting) when they cannot.
        /// </summary>
        public bool TryPlace(Vector3 ground)
        {
            GuardSystem guards = GuardSystem.Current;
            if (!IsActive || guards == null || guards.Tactics == null)
            {
                return false;
            }
            if (!TryReachable(ground, out Vector3 spot))
            {
                SetHint(GuardFormat.CantGoText);
                return false;
            }
            guards.Tactics.SetCommand(GuardCommand.MoveTo(spot));
            GameLog.Info("Guards", "Guard orders: " + guards.Tactics.Command + ".", this);
            End();
            return true;
        }

        private void LateUpdate()
        {
            GameInput input = GameInput.Current;
            if (!IsActive || input == null || !input.IsEnabled || input.GestureStartTime <= _beganAt + StartTouchSeconds)
            {
                return;
            }
            foreach (InputCommand command in input.Commands)
            {
                if (command.Type == InputCommandType.Tap && TryGround(command.ScreenPosition, out Vector3 ground))
                {
                    TryPlace(ground);
                    return;
                }
            }
        }

        private bool TryReachable(Vector3 ground, out Vector3 spot)
        {
            spot = ground;
            NavMap map = NavMap.Current;
            if (map == null || !map.IsReady || _spawner == null)
            {
                return true; // no map to ask: the walk itself will say
            }
            return map.TrySnap(ground, out spot) && map.TrySnap(_spawner.PlacePosition(0), out Vector3 from) && map.HasFullPath(from, spot);
        }

        private bool TryGround(Vector2 screenPosition, out Vector3 ground)
        {
            ground = default;
            Camera cam = _camera != null ? _camera : Camera.main;
            return cam != null && QuarterViewMath.TryRayToGround(cam.ScreenPointToRay(screenPosition), 0f, out ground);
        }

        private void End()
        {
            if (!IsActive)
            {
                return;
            }
            IsActive = false;
            if (_selection != null)
            {
                _selection.IsPaused = false;
            }
            SetBanner(false);
        }

        private void SetBanner(bool shown)
        {
            if (_banner != null && _banner.activeSelf != shown)
            {
                _banner.SetActive(shown);
            }
        }

        private void SetHint(string text)
        {
            text = Loc.T(text); // STEP 126-B
            if (_hintText != null && _hintText.text != text)
            {
                _hintText.text = text;
            }
        }
    }
}
