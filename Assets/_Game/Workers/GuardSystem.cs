using System;
using System.Collections.Generic;
using GoldMineFrontier.Combat;
using GoldMineFrontier.Core;
using GoldMineFrontier.Data;
using GoldMineFrontier.Economy;
using UnityEngine;

namespace GoldMineFrontier.Workers
{
    /// <summary>
    /// Guard employment system (STEP 100). Put it on a child of GameBootstrap; it starts after the workers
    /// (InitOrder DependentDomains + 10), so at midnight the miners are paid first, then the guards, then the daily costs.
    /// Checks the Inspector numbers (developer decisions: $800 to hire, $180 a day since STEP 133, at most 4, zone 15 m around the guard post)
    /// and offers <see cref="Hiring"/> (hire and fire, the guard list) and <see cref="Payroll"/> (guard wages). Guards are
    /// combat characters of the combat system's guard card. Not saved yet (STEP 107).
    /// STEP 101: <see cref="Tactics"/> decides what each guard does (patrol, chase, fight, retreat).
    /// (경비원 고용 시스템: 고용·해고·급여·행동 판단. 자정에 광부 급여 다음에 경비원 급여)
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class GuardSystem : MonoBehaviour, IGameSystem
    {
        private const string LogCategory = "Workers";

        [Tooltip("Names for new guards (the same English names as the miners).")]
        [SerializeField] private WorkerNamesDefinition _names;

        [Tooltip("Hiring fee per guard ($).")]
        [Min(0)] [SerializeField] private long _hireCost = 800;

        [Tooltip("Daily wage per guard ($), paid at midnight after the miners.")]
        [Min(0)] [SerializeField] private long _dailyWage = 180;

        [Tooltip("Most guards at once (one place each in front of the guard post).")]
        [Range(1, GuardRules.MaxGuardsLimit)] [SerializeField] private int _maxGuards = 4;

        [Tooltip("Radius of the guard zone around the guard post, metres.")]
        [Min(0)] [SerializeField] private float _zoneRadius = 15f;

        [Header("Behaviour (STEP 101)")]
        [Tooltip("A thief this close to a guard is seen, metres.")]
        [Min(0.5f)] [SerializeField] private float _spotRadius = 10f;

        [Tooltip("How far beyond the zone edge guards still chase, metres.")]
        [Min(0)] [SerializeField] private float _chaseMargin = 5f;

        [Tooltip("At this health or less a guard walks back to the post to rest.")]
        [Min(0)] [SerializeField] private int _retreatHealth = 30;

        [Tooltip("A resting guard goes back on patrol at this health (1 health per game minute).")]
        [Min(1)] [SerializeField] private int _resumeHealth = 70;

        private EventBus _events;
        private GameRandom _random;

        /// <summary>The running guard system (set after start, cleared at shutdown).</summary>
        public static GuardSystem Current { get; private set; }

        /// <summary>The names guards get; also tells whether a guard's name is a woman's (STEP 115: which model the guard has).</summary>
        public WorkerNamesDefinition Names => _names;

        public GuardRules Rules { get; private set; }

        /// <summary>Hiring and firing guards, the guard list (valid after start; the only place guards are hired or fired).</summary>
        public GuardHiring Hiring { get; private set; }

        /// <summary>Guard wages (valid after start).</summary>
        public GuardPayroll Payroll { get; private set; }

        /// <summary>The guards' decisions: patrol, chase, fight, retreat (STEP 101, valid after start).</summary>
        public GuardTactics Tactics { get; private set; }

        /// <summary>The guards' part of the save file (STEP 107).</summary>
        public GuardSaveSection SaveSection { get; private set; }

        public string SystemName => "Guards";

        public int InitOrder => SystemInitOrder.DependentDomains + 10;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Current = null;
        }

        public void Initialize()
        {
            GameBootstrap bootstrap = GameBootstrap.Instance;
            if (bootstrap == null)
            {
                throw new InvalidOperationException("GuardSystem needs the running GameBootstrap (events).");
            }
            var errors = new List<string>();
            var rules = new GuardRules(_hireCost, _dailyWage, _maxGuards, _zoneRadius);
            rules.IsValid(errors);
            GuardBehaviour d = GuardBehaviour.Default;
            var behaviour = new GuardBehaviour(_spotRadius, _chaseMargin, _retreatHealth, _resumeHealth, d.HealPerMinute,
                d.PatrolWaitMinMinutes, d.PatrolWaitMaxMinutes, d.IgnoreSeconds, d.DefendSeconds, d.RestDistance);
            behaviour.IsValid(errors);
            if (_names == null)
            {
                errors.Add("No guard names card.");
            }
            else if (_names.Validate().Count > 0)
            {
                errors.Add("Guard names " + _names.name + ": " + string.Join(" ", _names.Validate()));
            }
            if (CombatSystem.Current == null || CombatSystem.Current.Roster == null)
            {
                errors.Add("Guards need the running CombatSystem (guards are combat characters).");
            }
            if (EconomySystem.Current == null || EconomySystem.Current.Wallet == null)
            {
                errors.Add("Guards need the running EconomySystem (hiring and wages are paid from the wallet).");
            }
            if (errors.Count > 0)
            {
                throw new InvalidOperationException("Guard setup is invalid: " + string.Join(" ", errors));
            }
            Rules = rules;
            _random = new GameRandom(BitConverter.ToUInt64(Guid.NewGuid().ToByteArray(), 0));
            Wallet wallet = EconomySystem.Current.Wallet;
            Hiring = new GuardHiring(CombatSystem.Current.Roster, CombatSystem.Current.Guard, rules, wallet, EconomySystem.Current.NewTransactionId,
                NextName, bootstrap.Events);
            Payroll = new GuardPayroll(Hiring, wallet, EconomySystem.Current.NewTransactionId, CurrentDay);
            Tactics = new GuardTactics(behaviour, new GameRandom(_random.NextULong()));
            SaveSection = new GuardSaveSection(Hiring, Payroll, Tactics, CombatSystem.Current.Roster, CombatSystem.Current.Guard);
            bootstrap.Saves.Register(SaveSection); // STEP 107: part of the save file
            _events = bootstrap.Events;
            _events.Subscribe<GameDayStartedEvent>(OnDayStarted);
            Current = this;
            GameLog.Info(LogCategory, "Guards ready: $" + rules.HireCost + " to hire, $" + rules.DailyWage + " a day, up to " + rules.MaxGuards
                + ", zone " + rules.ZoneRadius + " m.", this);
        }

        public void Shutdown()
        {
            if (Current == this)
            {
                Current = null;
            }
            _events?.Unsubscribe<GameDayStartedEvent>(OnDayStarted);
            _events = null;
            Hiring = null;
            Payroll = null;
            Tactics = null;
        }

        /// <summary>A new game: no guards, nothing owed.</summary>
        public void ResetToNewGame()
        {
            Hiring?.ResetToNewGame();
            Payroll?.ResetToNewGame();
            Tactics?.ResetToNewGame();
        }

        private void OnDayStarted(GameDayStartedEvent e)
        {
            Payroll?.OnDayStarted(e.Day);
        }

        // A random English name not used by another guard or a miner (falls back to a numbered name).
        private string NextName()
        {
            WorkerRoster miners = WorkerSystem.Current != null ? WorkerSystem.Current.Roster : null;
            for (int i = 0; i < 50; i++)
            {
                string name = _names.FirstNames[_random.Range(0, _names.FirstNames.Count - 1)] + " "
                    + _names.LastNames[_random.Range(0, _names.LastNames.Count - 1)];
                if (!Hiring.HasGuardNamed(name) && (miners == null || !miners.HasWorkerNamed(name)))
                {
                    return name;
                }
            }
            return "Guard " + (Hiring.Count + 1);
        }

        private static int CurrentDay()
        {
            GameClock clock = GameTimeSystem.Current != null ? GameTimeSystem.Current.Clock : null;
            return clock != null ? clock.Day : 1;
        }
    }
}
