using System;
using System.Collections.Generic;
using GoldMineFrontier.Core;

namespace GoldMineFrontier.Combat
{
    /// <summary>
    /// The only place that decides attacks (STEP 099 — developer decisions: every attack hits for the card's fixed damage, the
    /// first attack comes at once when in reach, then one per attack interval; a down guard gets up after its recovery time).
    /// Keeps a combat clock in game-speed seconds (<see cref="Advance"/>: nothing moves while paused, 2x speed attacks twice as
    /// often). An attack is refused for a missing, same-side, down or out-of-reach character, before the interval has passed,
    /// or when its key is not larger than the attacker's last one (the same attack is never applied twice). The hit that takes
    /// health to 0 puts the target down and publishes <see cref="CombatUnitDownEvent"/> once. <see cref="OnGameMinute"/> stands
    /// up characters whose recovery time has passed (<see cref="CombatUnitRecoveredEvent"/>); thieves stay caught.
    /// STEP 101: <see cref="TryHeal"/> for a guard resting at the post, and the last hit is remembered on the target.
    /// (전투 판정의 유일한 곳: 공격 거리·주기·피해·제압·중복 방지·회복)
    /// </summary>
    public sealed class CombatResolver
    {
        /// <summary>Allowance on the reach check for rounding of positions, in metres.</summary>
        public const float RangeTolerance = 0.001f;

        /// <summary>Allowance on the attack interval for rounding of the clock (1.2 s is not exact in floats), in seconds.</summary>
        public const double TimeTolerance = 0.00001;

        private readonly CombatRoster _roster;
        private readonly EventBus _events;
        private readonly Func<long> _nowMinutes;

        public CombatResolver(CombatRoster roster, EventBus events, Func<long> nowMinutes)
        {
            _roster = roster ?? throw new ArgumentNullException(nameof(roster));
            _events = events;
            _nowMinutes = nowMinutes ?? throw new ArgumentNullException(nameof(nowMinutes));
        }

        /// <summary>Combat clock in game-speed seconds since the start (or the last new game).</summary>
        public double Now { get; private set; }

        /// <summary>Moves the combat clock by game-speed seconds (0 or less, or not a number, does nothing).</summary>
        public void Advance(float gameSeconds)
        {
            if (gameSeconds > 0f && !float.IsInfinity(gameSeconds))
            {
                Now += gameSeconds;
            }
        }

        /// <summary>
        /// What would happen if <paramref name="attackerId"/> attacked <paramref name="targetId"/> standing
        /// <paramref name="distanceMeters"/> apart now (no key check, changes nothing).
        /// </summary>
        public AttackResult CanAttack(GameId attackerId, GameId targetId, float distanceMeters)
        {
            return Check(attackerId, targetId, distanceMeters, out _, out _);
        }

        /// <summary>
        /// One attack with a key from the caller (any number above the attacker's last key, e.g. a running count). On success the
        /// target loses the attacker's damage (health never below 0), the attacker waits one interval, and
        /// <paramref name="damage"/> is the health actually taken.
        /// </summary>
        public AttackResult TryAttack(GameId attackerId, GameId targetId, float distanceMeters, long attackKey, out int damage)
        {
            damage = 0;
            AttackResult check = Check(attackerId, targetId, distanceMeters, out CombatUnit attacker, out CombatUnit target);
            if (check != AttackResult.Success)
            {
                return check;
            }
            if (attackKey <= 0)
            {
                return AttackResult.Invalid;
            }
            if (attackKey <= attacker.LastAttackKey)
            {
                return AttackResult.Duplicate;
            }
            attacker.LastAttackKey = attackKey;
            attacker.NextAttackTime = Now + attacker.Card.AttackIntervalSeconds;
            int before = target.Health;
            int after = target.SetHealth(before - attacker.Card.AttackDamage);
            damage = before - after;
            target.LastHitBy = attacker.Id;
            target.LastHitTime = Now;
            if (after == 0)
            {
                long minute = _nowMinutes();
                target.DownSinceMinute = minute;
                _events?.Publish(new CombatUnitDownEvent(target.Id, target.Faction, attacker.Id, target.IsCaught, minute));
            }
            return AttackResult.Success;
        }

        /// <summary>
        /// Stands up every down character that recovers and has been down for its recovery time: health set to its recovered
        /// health, state Idle, one event each. Returns how many got up.
        /// </summary>
        public int OnGameMinute(long totalMinutes)
        {
            List<CombatUnit> up = null;
            foreach (CombatUnit unit in _roster.All)
            {
                if (unit.IsDown && unit.Card.RecoversWhenDown && totalMinutes - unit.DownSinceMinute >= unit.Card.RecoveryGameMinutes)
                {
                    (up ?? (up = new List<CombatUnit>())).Add(unit);
                }
            }
            if (up == null)
            {
                return 0;
            }
            foreach (CombatUnit unit in up)
            {
                unit.SetHealth(unit.Card.RecoveredHealth);
                unit.TrySetState(CombatState.Idle);
                unit.NextAttackTime = Now;
                _events?.Publish(new CombatUnitRecoveredEvent(unit.Id, unit.Health));
            }
            return up.Count;
        }

        /// <summary>
        /// Heals a character that is not down by <paramref name="amount"/>, never above <paramref name="upTo"/> (and never above its
        /// full health) — STEP 101: a guard resting at the post. Returns the health actually added (0 when refused or already there).
        /// </summary>
        public int TryHeal(GameId unitId, int amount, int upTo)
        {
            if (amount <= 0 || !_roster.TryGet(unitId, out CombatUnit unit) || unit.IsDown)
            {
                return 0;
            }
            int cap = Math.Min(unit.MaxHealth, upTo);
            if (unit.Health >= cap)
            {
                return 0;
            }
            int before = unit.Health;
            return unit.SetHealth(Math.Min(cap, before + amount)) - before;
        }

        /// <summary>A new game restarts the combat clock.</summary>
        public void ResetToNewGame()
        {
            Now = 0;
        }

        private AttackResult Check(GameId attackerId, GameId targetId, float distanceMeters, out CombatUnit attacker, out CombatUnit target)
        {
            target = null;
            if (!_roster.TryGet(attackerId, out attacker) || !_roster.TryGet(targetId, out target))
            {
                return AttackResult.NotFound;
            }
            if (!attacker.IsEnemyOf(target))
            {
                return AttackResult.NotEnemy;
            }
            if (attacker.IsDown)
            {
                return AttackResult.AttackerDown;
            }
            if (target.IsDown)
            {
                return AttackResult.TargetDown;
            }
            if (float.IsNaN(distanceMeters) || distanceMeters < 0f)
            {
                return AttackResult.Invalid;
            }
            if (distanceMeters > attacker.Card.AttackRange + RangeTolerance)
            {
                return AttackResult.OutOfRange;
            }
            if (Now + TimeTolerance < attacker.NextAttackTime)
            {
                return AttackResult.NotReady;
            }
            return AttackResult.Success;
        }
    }
}
