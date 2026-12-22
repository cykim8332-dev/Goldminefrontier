using GoldMineFrontier.AI;
using GoldMineFrontier.Combat;
using GoldMineFrontier.Core;
using UnityEngine;

namespace GoldMineFrontier.Raid
{
    /// <summary>
    /// A thief in the mine (STEP 102): the Thief prefab — dark grey clothes and a red bandana (temporary look). Linked to its combat
    /// character by <see cref="Bind"/>: registers where it stands, walks at the thief card's speed (slower while running away hurt),
    /// lies on the ground when caught. Its combat character is taken out when the body goes. STEP 104: a yellow gold sack on its
    /// back while it carries stolen gold. STEP 115: shows the thief model (dressed all in black) and hides the plain shapes, which
    /// stay only as the fallback look.
    /// (광산의 도둑 모습: 검은 옷의 도둑 모델, 위치 등록, 다치면 느려짐, 잡히면 누움, 훔친 금 자루)
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CharacterMover))]
    public sealed class ThiefView : MonoBehaviour
    {
        [Tooltip("Shown while the thief carries stolen gold (STEP 104).")]
        [SerializeField] private GameObject _goldSack;

        [Tooltip("The thief model (STEP 115); the plain shapes are shown when it is missing.")]
        [SerializeField] private GameObject _modelPrefab;

        [Tooltip("The plain shapes (body, bandana) shown only when there is no thief model.")]
        [SerializeField] private Renderer[] _plainParts = System.Array.Empty<Renderer>();

        private GameObject _model;

        private CharacterMover _mover;
        private CombatPositions _positions;
        private LyingBody _lying;
        private CharacterMotion _motion;
        private bool _lyingDown;
        private readonly CombatLook _look = new CombatLook(CharacterAction.ShootPistol);
        private float _speed;

        public GameId UnitId { get; private set; }

        public CharacterMover Mover => _mover != null ? _mover : (_mover = GetComponent<CharacterMover>());

        public bool IsLyingDown => _motion != null ? _lyingDown : _lying != null && _lying.IsLying;

        /// <summary>The model's animation (STEP 117), or null for the plain shapes.</summary>
        public CharacterMotion Motion => _motion;

        public bool IsWounded { get; private set; }

        /// <summary>True while the gold sack is shown (STEP 104).</summary>
        public bool IsCarryingGold => _goldSack != null && _goldSack.activeSelf;

        public GameObject GoldSack => _goldSack;

        /// <summary>The thief model shown, or null while the plain shapes are (STEP 115).</summary>
        public GameObject Model => _model;

        public System.Collections.Generic.IReadOnlyList<Renderer> PlainParts => _plainParts;

        private void Awake()
        {
            if (_modelPrefab != null)
            {
                _model = Instantiate(_modelPrefab, transform);
                _model.name = "Model";
                _motion = _model.GetComponent<CharacterMotion>();
            }
            foreach (Renderer part in _plainParts)
            {
                if (part != null)
                {
                    part.enabled = _model == null;
                }
            }
        }

        public void SetCarryingGold(bool carrying)
        {
            if (_goldSack != null && _goldSack.activeSelf != carrying)
            {
                _goldSack.SetActive(carrying);
            }
        }

        /// <summary>Game seconds it has been lying caught (the controller removes it after a while).</summary>
        public float DownSeconds { get; set; }

        /// <summary>Links the body to its combat character: id, position in the combat list, the card's walking speed.</summary>
        public void Bind(CombatUnit unit)
        {
            if (unit == null)
            {
                return;
            }
            UnitId = unit.Id;
            name = "Thief " + unit.Id.Value;
            _speed = unit.Card.MoveSpeed;
            Mover.SetSpeed(_speed);
            _positions = CombatSystem.Current != null ? CombatSystem.Current.Positions : null;
            _positions?.Register(unit.Id, transform);
        }

        /// <summary>Running away hurt walks at <paramref name="woundedSpeed"/>; otherwise at the card's speed.</summary>
        public void SetWounded(bool wounded, float woundedSpeed)
        {
            if (wounded == IsWounded)
            {
                return;
            }
            IsWounded = wounded;
            Mover.SetSpeed(wounded ? woundedSpeed : _speed);
        }

        /// <summary>Lays the body down (a model falls through its animation, STEP 117; the plain shapes are tilted) or stands it up.</summary>
        public void SetLyingDown(bool lying)
        {
            if (_motion != null)
            {
                _lyingDown = lying;
                if (lying || _motion.Action == CharacterAction.Down)
                {
                    _motion.SetAction(lying ? CharacterAction.Down : CharacterAction.Move); // called every frame: only a change
                }
                return;
            }
            (_lying ?? (_lying = new LyingBody(transform, _model != null ? LyingBody.ModelLift : LyingBody.Lift))).Set(lying);
        }

        // the look follows the combat data: lying, shooting its revolver, flinching when hurt (STEP 117)
        private void LateUpdate()
        {
            if (_motion == null)
            {
                return;
            }
            CombatSystem combat = CombatSystem.Current;
            CombatUnit unit = null;
            if (combat != null && combat.Roster != null && UnitId.IsValid)
            {
                combat.Roster.TryGet(UnitId, out unit);
            }
            _look.Show(_motion, unit, _lyingDown);
        }

        private void OnDestroy()
        {
            _positions?.Unregister(UnitId, transform);
            _positions = null;
            CombatSystem combat = CombatSystem.Current;
            if (combat != null && combat.Roster != null && UnitId.IsValid)
            {
                combat.Roster.Remove(UnitId); // never a thief without a body
            }
        }
    }
}
