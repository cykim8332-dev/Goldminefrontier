using System;
using GoldMineFrontier.Core;
using GoldMineFrontier.Data;

namespace GoldMineFrontier.Combat
{
    /// <summary>
    /// One combat character in play (STEP 098): its id (Guard#n or Thief#n), its card, side, current health (always 0 to the
    /// card's full health) and state. Health 0 means down; a down character stays down until it gets up with health
    /// (attacks and getting up are STEP 099 and later). Made only by <see cref="CombatRoster"/>.
    /// (전투 중인 캐릭터 하나: ID, 카드, 진영, 현재 체력, 전투 상태)
    /// </summary>
    public sealed class CombatUnit
    {
        internal CombatUnit(GameId id, CombatantDefinition card)
        {
            Id = id;
            Card = card ?? throw new ArgumentNullException(nameof(card));
            Health = card.MaxHealth;
            State = CombatState.Idle;
        }

        public GameId Id { get; }

        public CombatantDefinition Card { get; }

        public CombatFaction Faction => Card.Faction;

        public int Health { get; private set; }

        public int MaxHealth => Card.MaxHealth;

        public CombatState State { get; private set; }

        public bool IsDown => State == CombatState.Down;

        /// <summary>Down and never getting up (a caught thief, STEP 099).</summary>
        public bool IsCaught => IsDown && !Card.RecoversWhenDown;

        /// <summary>Combat-clock second from which it may attack again (STEP 099; 0 = ready at once).</summary>
        public double NextAttackTime { get; internal set; }

        /// <summary>Key of the last attack it landed (STEP 099; keys must grow, so an attack is never applied twice).</summary>
        public long LastAttackKey { get; internal set; }

        /// <summary>Game minute it went down (STEP 099; meaningful only while down).</summary>
        public long DownSinceMinute { get; internal set; }

        /// <summary>Who hit it last (STEP 101: a retreating guard fights back; None before the first hit).</summary>
        public GameId LastHitBy { get; internal set; }

        /// <summary>Combat-clock second of the last hit it took (STEP 101; negative before the first hit).</summary>
        public double LastHitTime { get; internal set; } = -1d;

        /// <summary>True when the other character is on the other side (never for itself or null).</summary>
        public bool IsEnemyOf(CombatUnit other) =>
            other != null && other != this && CombatSides.AreEnemies(Faction, other.Faction);

        /// <summary>
        /// Sets the health, kept between 0 and full. Reaching 0 puts the character down; health above 0 while down is allowed
        /// (getting up is a separate state change). Returns the health actually set.
        /// </summary>
        public int SetHealth(int health)
        {
            Health = Math.Max(0, Math.Min(MaxHealth, health));
            if (Health == 0)
            {
                State = CombatState.Down;
            }
            return Health;
        }

        /// <summary>
        /// Changes the state. Refused (false) for a character with 0 health unless the new state is Down — it cannot walk or
        /// fight without health. Setting the current state again is fine.
        /// </summary>
        public bool TrySetState(CombatState state)
        {
            if (state < CombatState.Idle || state > CombatState.Down) // STEP 130: same as Enum.IsDefined (0..4), without garbage
            {
                return false;
            }
            if (Health == 0 && state != CombatState.Down)
            {
                return false;
            }
            State = state;
            return true;
        }

        public override string ToString() => Id + " " + Card.DisplayName + " " + Health + "/" + MaxHealth + " " + State;
    }
}
