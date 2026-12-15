using System;
using System.Collections.Generic;
using GoldMineFrontier.Core;
using GoldMineFrontier.Data;
using UnityEngine;

namespace GoldMineFrontier.Combat
{
    /// <summary>
    /// Combat system (STEP 098). Put it on a child of GameBootstrap; it starts with the domains (InitOrder Domains + 30).
    /// Checks the guard and thief cards set in the Inspector at game start (a missing or invalid card, or a card on the wrong
    /// side, stops the game with an error) and keeps every combat character in <see cref="Roster"/>. STEP 099: attacks through
    /// <see cref="Resolver"/>, whose clock follows the game speed each frame and which stands down guards up every game minute.
    /// Hiring guards is STEP 100, thieves STEP 102.
    /// (전투 시스템: 게임 시작 때 경비원·도둑 카드를 검사하고 전투 명단을 제공)
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CombatSystem : MonoBehaviour, IGameSystem
    {
        private const string LogCategory = "Combat";

        [Tooltip("The guard card (ally side).")]
        [SerializeField] private CombatantDefinition _guard;

        [Tooltip("The thief card (enemy side).")]
        [SerializeField] private CombatantDefinition _thief;

        /// <summary>The running combat system (set after start, cleared at shutdown).</summary>
        public static CombatSystem Current { get; private set; }

        /// <summary>The checked guard card (valid after start).</summary>
        public CombatantDefinition Guard => _guard;

        /// <summary>The checked thief card (valid after start).</summary>
        public CombatantDefinition Thief => _thief;

        /// <summary>Every combat character in play (valid after start).</summary>
        public CombatRoster Roster { get; private set; }

        /// <summary>Attacks, damage, going down and getting up (STEP 099, valid after start; the only place that decides attacks).</summary>
        public CombatResolver Resolver { get; private set; }

        /// <summary>Where every combat character stands (STEP 101, valid after start).</summary>
        public CombatPositions Positions { get; private set; }

        private EventBus _events;

        public string SystemName => "Combat";

        public int InitOrder => SystemInitOrder.Domains + 30;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Current = null;
        }

        /// <summary>Problems with a card for the given side (empty when fine).</summary>
        public static List<string> CheckCard(CombatantDefinition card, CombatFaction side, string label)
        {
            var errors = new List<string>();
            if (card == null)
            {
                errors.Add("No " + label + " card.");
                return errors;
            }
            List<string> cardErrors = card.Validate();
            if (cardErrors.Count > 0)
            {
                errors.Add(label + " card " + card.name + ": " + string.Join(" ", cardErrors));
            }
            else if (card.Faction != side)
            {
                errors.Add(label + " card " + card.name + " must be on the " + side + " side (is " + card.Faction + ").");
            }
            return errors;
        }

        public void Initialize()
        {
            GameBootstrap bootstrap = GameBootstrap.Instance;
            if (bootstrap == null)
            {
                throw new InvalidOperationException("CombatSystem needs the running GameBootstrap (ids).");
            }
            var errors = new List<string>();
            errors.AddRange(CheckCard(_guard, CombatFaction.Ally, "Guard"));
            errors.AddRange(CheckCard(_thief, CombatFaction.Enemy, "Thief"));
            if (errors.Count > 0)
            {
                throw new InvalidOperationException("Combat setup is invalid: " + string.Join(" ", errors));
            }
            Roster = new CombatRoster(bootstrap.Ids.Next);
            Resolver = new CombatResolver(Roster, bootstrap.Events, NowMinutes);
            Positions = new CombatPositions();
            _events = bootstrap.Events;
            _events.Subscribe<GameMinutePassedEvent>(OnMinute);
            Current = this;
            GameLog.Info(LogCategory, "Combat ready: " + _guard.DisplayName + " (health " + _guard.MaxHealth + ", attack " + _guard.AttackDamage
                + ") vs " + _thief.DisplayName + " (health " + _thief.MaxHealth + ", attack " + _thief.AttackDamage + ").", this);
        }

        public void Shutdown()
        {
            if (Current == this)
            {
                Current = null;
            }
            _events?.Unsubscribe<GameMinutePassedEvent>(OnMinute);
            _events = null;
            Resolver = null;
            Roster = null;
            Positions = null;
        }

        /// <summary>A new game: no combat characters and the combat clock back at 0.</summary>
        public void ResetToNewGame()
        {
            Roster?.ResetToNewGame();
            Resolver?.ResetToNewGame();
            Positions?.Clear();
        }

        private void Update()
        {
            GameTimeSystem time = GameTimeSystem.Current;
            if (Resolver != null && time != null)
            {
                Resolver.Advance(time.SimulationDeltaTime);
            }
        }

        private void OnMinute(GameMinutePassedEvent e)
        {
            Resolver?.OnGameMinute(e.TotalMinutes);
        }

        private static long NowMinutes()
        {
            GameTimeSystem time = GameTimeSystem.Current;
            return time != null && time.Clock != null ? time.Clock.TotalMinutes : 0;
        }
    }
}
