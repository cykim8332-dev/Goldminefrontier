using System;
using System.Collections.Generic;

namespace GoldMineFrontier.AI
{
    /// <summary>
    /// A general state machine (STEP 063; miners now, vehicles in STEP 080). It is always in exactly one state. Only changes listed
    /// with <see cref="Allow"/> happen through <see cref="TryChange"/>; anything else is refused and nothing changes.
    /// <see cref="Force"/> is the one way around the list (stop, firing, loading) and is for emergencies only.
    /// A change asked for while another change of the same machine is being announced is refused, so listeners can never
    /// leave it half-changed. The rules of each kind of unit (which changes are allowed and when) live in its own module.
    /// (범용 상태 머신: 언제나 상태 하나, 허용된 전환만, 알리는 도중의 전환은 거절. 규칙은 각 도메인이 정함)
    /// </summary>
    /// <typeparam name="TState">An enum of the states.</typeparam>
    public sealed class StateMachine<TState> where TState : struct, Enum
    {
        private static readonly EqualityComparer<TState> Same = EqualityComparer<TState>.Default;

        private readonly HashSet<(TState from, TState to)> _allowed = new HashSet<(TState, TState)>();
        private bool _changing;

        public StateMachine(TState initial)
        {
            Current = initial;
        }

        /// <summary>The one state the machine is in.</summary>
        public TState Current { get; private set; }

        /// <summary>The state before the last change.</summary>
        public TState Previous { get; private set; }

        /// <summary>True while a change is being announced (changes asked for now are refused).</summary>
        public bool IsChanging => _changing;

        /// <summary>After every change: (from, to, forced).</summary>
        public event Action<TState, TState, bool> Changed;

        /// <summary>Allows changing from <paramref name="from"/> to <paramref name="to"/> (a state never changes to itself).</summary>
        public StateMachine<TState> Allow(TState from, TState to)
        {
            if (Same.Equals(from, to))
            {
                throw new ArgumentException("A state cannot change to itself: " + from + ".");
            }
            _allowed.Add((from, to));
            return this;
        }

        /// <summary>Allows changing from <paramref name="from"/> to each of <paramref name="targets"/>.</summary>
        public StateMachine<TState> Allow(TState from, params TState[] targets)
        {
            foreach (TState to in targets)
            {
                Allow(from, to);
            }
            return this;
        }

        /// <summary>True when the change from <paramref name="from"/> to <paramref name="to"/> is in the list.</summary>
        public bool IsAllowed(TState from, TState to) => _allowed.Contains((from, to));

        /// <summary>True when <see cref="TryChange"/> to <paramref name="to"/> would succeed now.</summary>
        public bool CanChange(TState to) => !_changing && IsAllowed(Current, to);

        /// <summary>Changes to <paramref name="to"/> when allowed from the current state. Returns false (nothing changes) otherwise.</summary>
        public bool TryChange(TState to)
        {
            if (!CanChange(to))
            {
                return false;
            }
            Apply(to, false);
            return true;
        }

        /// <summary>
        /// Changes to <paramref name="to"/> whatever the current state (emergency stop, firing, loading). Returns false when
        /// already there or while another change is being announced.
        /// </summary>
        public bool Force(TState to)
        {
            if (_changing || Same.Equals(Current, to))
            {
                return false;
            }
            Apply(to, true);
            return true;
        }

        private void Apply(TState to, bool forced)
        {
            Previous = Current;
            Current = to;
            _changing = true;
            try
            {
                Changed?.Invoke(Previous, to, forced);
            }
            finally
            {
                _changing = false;
            }
        }
    }
}
