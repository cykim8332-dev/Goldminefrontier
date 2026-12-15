using System.Collections.Generic;
using UnityEngine;

namespace GoldMineFrontier.Data
{
    /// <summary>
    /// Fixed combat numbers of one kind of combat character (STEP 098 — developer decisions): side, health, attack damage,
    /// attack reach, time between attacks and walking speed. Guards are stronger, thieves faster; both fight up close.
    /// At 0 health a character is down (no blood, no dying): a guard gets up again after <see cref="RecoveryGameMinutes"/>
    /// with <see cref="RecoveredHealthPercent"/> of its health, a thief is caught and taken away. Test values, balanced in STEP 106.
    /// (전투 캐릭터 설정: 진영, 체력, 공격력, 공격 거리, 공격 주기, 이동 속도, 쓰러진 뒤 회복)
    /// </summary>
    [CreateAssetMenu(menuName = "Gold Mine Frontier/Combatant Definition", fileName = "Combatant_New")]
    public sealed class CombatantDefinition : GameDefinition
    {
        /// <summary>Limits of the checks (STEP 098).</summary>
        public const int MaxHealthLimit = 10_000;
        public const float MinAttackRange = 0.5f;
        public const float MaxAttackRange = 20f;
        public const float MinAttackInterval = 0.1f;
        public const float MaxAttackInterval = 60f;
        public const float MaxMoveSpeed = 10f;
        public const int MaxRecoveryGameMinutes = 24 * 60;

        [SerializeField] private CombatFaction _faction = CombatFaction.Ally;

        [Header("Fighting")]
        [Tooltip("Health when fresh. At 0 the character is down.")]
        [Min(1)] [SerializeField] private int _maxHealth = 100;

        [Tooltip("Health taken from the target by one attack.")]
        [Min(1)] [SerializeField] private int _attackDamage = 10;

        [Tooltip("How close the target must be to attack, in metres (1.5 = right next to it).")]
        [Min(0)] [SerializeField] private float _attackRange = 1.5f;

        [Tooltip("Real seconds between two attacks (follows the game speed).")]
        [Min(0)] [SerializeField] private float _attackIntervalSeconds = 1f;

        [Tooltip("Walking speed in metres per (real) second.")]
        [Min(0)] [SerializeField] private float _moveSpeed = 2.5f;

        [Header("When down")]
        [Tooltip("On: gets up again after a while (guards). Off: caught and taken away (thieves).")]
        [SerializeField] private bool _recoversWhenDown = true;

        [Tooltip("Game minutes lying down before getting up (only when it recovers).")]
        [Min(0)] [SerializeField] private int _recoveryGameMinutes = 60;

        [Tooltip("Health on getting up, in percent of the full health (only when it recovers).")]
        [Range(0, 100)] [SerializeField] private int _recoveredHealthPercent = 50;

        public CombatFaction Faction => _faction;
        public int MaxHealth => _maxHealth;
        public int AttackDamage => _attackDamage;
        public float AttackRange => _attackRange;
        public float AttackIntervalSeconds => _attackIntervalSeconds;
        public float MoveSpeed => _moveSpeed;
        public bool RecoversWhenDown => _recoversWhenDown;
        public int RecoveryGameMinutes => _recoveryGameMinutes;
        public int RecoveredHealthPercent => _recoveredHealthPercent;

        /// <summary>Health on getting up (at least 1), or 0 for a character that does not recover.</summary>
        public int RecoveredHealth => _recoversWhenDown ? Mathf.Max(1, _maxHealth * _recoveredHealthPercent / 100) : 0;

        protected override void ValidateValues(List<string> errors)
        {
            DefinitionChecks.InRange(errors, "Faction", (int)_faction, (int)CombatFaction.Ally, (int)CombatFaction.Enemy);
            DefinitionChecks.InRange(errors, "Max health", _maxHealth, 1, MaxHealthLimit);
            DefinitionChecks.InRange(errors, "Attack damage", _attackDamage, 1, MaxHealthLimit);
            DefinitionChecks.InRange(errors, "Attack range (m)", _attackRange, MinAttackRange, MaxAttackRange);
            DefinitionChecks.InRange(errors, "Attack interval (s)", _attackIntervalSeconds, MinAttackInterval, MaxAttackInterval);
            DefinitionChecks.Positive(errors, "Move speed", _moveSpeed);
            DefinitionChecks.InRange(errors, "Move speed", _moveSpeed, 0, MaxMoveSpeed);
            if (_recoversWhenDown)
            {
                DefinitionChecks.InRange(errors, "Recovery time (game minutes)", _recoveryGameMinutes, 1, MaxRecoveryGameMinutes);
                DefinitionChecks.InRange(errors, "Recovered health (%)", _recoveredHealthPercent, 1, 100);
            }
        }
    }
}
