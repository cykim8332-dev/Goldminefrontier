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
    /// back while it carries stolen gold.
    /// (광산의 도둑 모습: 짙은 회색 옷·빨간 두건, 위치 등록, 다치면 느려짐, 잡히면 누움, 훔친 금 자루)
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(CharacterMover))]
    public sealed class ThiefView : MonoBehaviour
    {
        [Tooltip("Shown while the thief carries stolen gold (STEP 104).")]
        [SerializeField] private GameObject _goldSack;

        private CharacterMover _mover;
        private CombatPositions _positions;
        private LyingBody _lying;
        private float _speed;

        public GameId UnitId { get; private set; }

        public CharacterMover Mover => _mover != null ? _mover : (_mover = GetComponent<CharacterMover>());

        public bool IsLyingDown => _lying != null && _lying.IsLying;

        public bool IsWounded { get; private set; }

        /// <summary>True while the gold sack is shown (STEP 104).</summary>
        public bool IsCarryingGold => _goldSack != null && _goldSack.activeSelf;

        public GameObject GoldSack => _goldSack;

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

        public void SetLyingDown(bool lying)
        {
            (_lying ?? (_lying = new LyingBody(transform))).Set(lying);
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
