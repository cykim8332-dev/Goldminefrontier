using System;
using System.Collections.Generic;

namespace GoldMineFrontier.Core
{
    /// <summary>
    /// The live objects of one kind (e.g. all hired workers), looked up by id.
    /// Rejects null, invalid or wrong-kind ids, duplicates, and ids that were removed before (ids are never reused).
    /// Other systems keep only ids; after removal TryGet returns false, so stale references fail safely.
    /// Iteration is ordered by id number so results are repeatable (tests, saving).
    /// (한 종류의 현재 개체 목록. 중복·잘못된 종류·삭제된 번호 재등록을 막는다)
    /// </summary>
    public sealed class EntityRegistry<TState> where TState : EntityState
    {
        private readonly SortedDictionary<long, TState> _byNumber = new SortedDictionary<long, TState>();
        private readonly HashSet<long> _removed = new HashSet<long>();
        private readonly List<TState> _ordered = new List<TState>(); // STEP 130: the same objects in id order, for At()

        public EntityRegistry(EntityKind kind)
        {
            if (kind == EntityKind.None)
            {
                throw new ArgumentException("A registry needs a real entity kind.", nameof(kind));
            }
            Kind = kind;
        }

        /// <summary>The only kind of id this registry accepts.</summary>
        public EntityKind Kind { get; }

        public int Count => _byNumber.Count;

        /// <summary>Raised after an object is added. Subscribers must unsubscribe (rule 26).</summary>
        public event Action<TState> Added;

        /// <summary>Raised after an object is removed. Clear any reservations that point to it.</summary>
        public event Action<TState> Removed;

        /// <summary>Current objects in id order. STEP 130: the collection itself (not IEnumerable), so a foreach over it makes no
        /// garbage; it cannot be changed through it.</summary>
        public SortedDictionary<long, TState>.ValueCollection All => _byNumber.Values;

        /// <summary>The object at <paramref name="index"/> in id order (0..<see cref="Count"/>-1) — STEP 130: for the lookups done every
        /// frame; going through <see cref="All"/> makes a little garbage each time.</summary>
        public TState At(int index) => _ordered[index];

        public bool TryAdd(TState state, out string error)
        {
            if (state == null)
            {
                error = "Cannot add a null state.";
                return false;
            }
            if (state.Id.Kind != Kind)
            {
                error = "Registry for " + Kind + " cannot hold " + state.Id + ".";
                return false;
            }
            if (_byNumber.ContainsKey(state.Id.Value))
            {
                error = state.Id + " is already registered.";
                return false;
            }
            if (_removed.Contains(state.Id.Value))
            {
                error = state.Id + " was removed earlier; ids are never reused.";
                return false;
            }

            _byNumber.Add(state.Id.Value, state);
            int at = _ordered.Count;
            while (at > 0 && _ordered[at - 1].Id.Value > state.Id.Value)
            {
                at--; // ids usually come in rising order, so this is almost always the end
            }
            _ordered.Insert(at, state);
            error = null;
            Added?.Invoke(state);
            return true;
        }

        /// <summary>Removes the object. Returns false (and does nothing) if it is not registered.</summary>
        public bool Remove(GameId id)
        {
            if (id.Kind != Kind || !_byNumber.TryGetValue(id.Value, out TState state))
            {
                return false;
            }

            _byNumber.Remove(id.Value);
            _ordered.Remove(state);
            _removed.Add(id.Value);
            Removed?.Invoke(state);
            return true;
        }

        public bool TryGet(GameId id, out TState state)
        {
            if (id.Kind == Kind && _byNumber.TryGetValue(id.Value, out state))
            {
                return true;
            }
            state = null;
            return false;
        }

        public bool Contains(GameId id) => id.Kind == Kind && _byNumber.ContainsKey(id.Value);
    }
}
