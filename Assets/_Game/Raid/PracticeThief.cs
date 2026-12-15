using GoldMineFrontier.Combat;
using GoldMineFrontier.Core;
using UnityEngine;

namespace GoldMineFrontier.Raid
{
    /// <summary>
    /// A practice thief for checking the guards (STEP 101 — developer decision: a development-only "Dev" button puts one at the
    /// edge of the guard zone). It does not walk; it fights back against any guard in its reach (thief card: 60 health, 6 attack,
    /// every 1.2 s, through <see cref="CombatResolver"/>). Once caught it lies down and disappears after
    /// <see cref="VanishSeconds"/>; its combat character is taken out with it. The real thieves come in STEP 102.
    /// (개발용 연습 도둑: 제자리에 서서 가까운 경비원에게 반격, 잡히면 누웠다가 3초 뒤 사라짐)
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PracticeThief : MonoBehaviour
    {
        /// <summary>Game seconds a caught practice thief stays lying before it disappears.</summary>
        public const float VanishSeconds = 3f;

        private CombatPositions _positions;
        private LyingBody _lying;
        private float _downSeconds;
        private long _attackKey;

        public GameId UnitId { get; private set; }

        public bool IsLyingDown => _lying != null && _lying.IsLying;

        /// <summary>Attacks it landed (for tests).</summary>
        public int AttacksLanded { get; private set; }

        /// <summary>Links the body to its combat character and registers where it stands.</summary>
        public void Bind(GameId unitId)
        {
            UnitId = unitId;
            name = "PracticeThief " + unitId.Value;
            _positions = CombatSystem.Current != null ? CombatSystem.Current.Positions : null;
            _positions?.Register(unitId, transform);
        }

        private void Update()
        {
            CombatSystem combat = CombatSystem.Current;
            if (combat == null || combat.Roster == null || !combat.Roster.TryGet(UnitId, out CombatUnit me))
            {
                Destroy(gameObject); // its combat character is gone (new game)
                return;
            }
            if (me.IsDown)
            {
                (_lying ?? (_lying = new LyingBody(transform))).Set(true);
                _downSeconds += Time.deltaTime;
                if (_downSeconds >= VanishSeconds)
                {
                    gameObject.SetActive(false);
                    Destroy(gameObject);
                }
                return;
            }
            FightBack(combat, me);
        }

        // Attacks the nearest guard in reach (the combat system says when the next attack is ready).
        private void FightBack(CombatSystem combat, CombatUnit me)
        {
            CombatUnit nearest = null;
            float best = float.MaxValue;
            Vector3 here = transform.position;
            Vector3 nearestPosition = here;
            foreach (CombatUnit unit in combat.Roster.All)
            {
                if (!me.IsEnemyOf(unit) || unit.IsDown || !combat.Positions.TryGet(unit.Id, out Vector3 there))
                {
                    continue;
                }
                float d = CombatPositions.FlatDistance(here, there);
                if (d < best)
                {
                    best = d;
                    nearest = unit;
                    nearestPosition = there;
                }
            }
            if (nearest == null || combat.Resolver.CanAttack(me.Id, nearest.Id, best) != AttackResult.Success)
            {
                return;
            }
            Vector3 look = nearestPosition - here;
            look.y = 0f;
            if (look.sqrMagnitude > 0.0001f)
            {
                transform.rotation = Quaternion.LookRotation(look);
            }
            _attackKey = System.Math.Max(_attackKey + 1, me.LastAttackKey + 1);
            if (combat.Resolver.TryAttack(me.Id, nearest.Id, best, _attackKey, out _) == AttackResult.Success)
            {
                AttacksLanded++;
            }
        }

        private void OnDestroy()
        {
            _positions?.Unregister(UnitId, transform);
            _positions = null;
            CombatSystem combat = CombatSystem.Current;
            if (combat != null && combat.Roster != null)
            {
                combat.Roster.Remove(UnitId); // never a thief without a body
            }
        }
    }
}
