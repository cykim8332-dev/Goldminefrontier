using GoldMineFrontier.Core;
using UnityEngine;

namespace GoldMineFrontier.Raid
{
    /// <summary>
    /// Shows the vault door of the model (STEP 113, developer decision): it stands open while <see cref="RaidTarget.DoorBroken"/> and swings
    /// shut after the repair. Only looks at the raid target; nothing in the game depends on it. A vault without a raid target (newly built,
    /// KI-030) keeps its door shut. (금고 문 모습: 부서지면 열리고 수리하면 닫힘 — 보여 주기만 함)
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class VaultDoorView : MonoBehaviour, IBuildingLook
    {
        [Tooltip("The turning point of the door in the model.")]
        [SerializeField] private Transform _hinge;

        [Tooltip("How far the broken door stands open, in degrees.")]
        [SerializeField] private float _openAngle = 105f;

        [Tooltip("Real seconds the door takes to open or close.")]
        [Min(0f)] [SerializeField] private float _swingSeconds = 0.8f;

        private RaidTarget _target;
        private float _angle;

        /// <summary>How far the door is open now, in degrees.</summary>
        public float Angle => _angle;

        public float OpenAngle => _openAngle;

        public Transform Hinge => _hinge;

        private float WantedAngle => _target != null && _target.DoorBroken ? _openAngle : 0f;

        /// <summary>Puts the door at once where it belongs (a building that just appeared does not swing its door).</summary>
        public void Snap() => Turn(WantedAngle);

        private void OnEnable()
        {
            _target = GetComponentInParent<RaidTarget>();
            Snap();
        }

        private void Update()
        {
            float wanted = WantedAngle;
            if (!Mathf.Approximately(_angle, wanted))
            {
                // Real time: a repair bought while the game is paused still closes the door.
                float step = _swingSeconds > 0f ? Mathf.Abs(_openAngle) / _swingSeconds * Time.unscaledDeltaTime : Mathf.Abs(_openAngle);
                Turn(Mathf.MoveTowards(_angle, wanted, step));
            }
        }

        private void Turn(float angle)
        {
            _angle = angle;
            if (_hinge != null)
            {
                _hinge.localRotation = Quaternion.Euler(0f, angle, 0f);
            }
        }
    }
}
