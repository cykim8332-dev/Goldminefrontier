using System;
using System.Collections.Generic;
using UnityEngine;

namespace GoldMineFrontier.UI
{
    /// <summary>
    /// Reuses effect objects instead of making and destroying them while the game runs (STEP 124-A: no hitches on the phone). Makes copies of
    /// a prefab up to <see cref="Max"/>; a free copy is reused first, and when all are busy the oldest one is taken again.
    /// (효과 풀: 미리 만든 것을 다시 씀, 최대 개수까지만, 모두 바쁘면 가장 오래된 것)
    /// </summary>
    public sealed class EffectPool<T> where T : Component
    {
        private readonly T _prefab;
        private readonly Transform _parent;
        private readonly Func<T, bool> _isBusy;
        private readonly List<T> _items = new List<T>();
        private int _oldest;

        public EffectPool(T prefab, Transform parent, int max, Func<T, bool> isBusy)
        {
            _prefab = prefab != null ? prefab : throw new ArgumentNullException(nameof(prefab));
            _parent = parent;
            Max = Mathf.Max(1, max);
            _isBusy = isBusy ?? throw new ArgumentNullException(nameof(isBusy));
        }

        /// <summary>Most copies this pool makes.</summary>
        public int Max { get; }

        /// <summary>Copies made so far.</summary>
        public int Count => _items.Count;

        /// <summary>Copies made in total (never goes down; for tests that check nothing new is made).</summary>
        public int Created { get; private set; }

        public IReadOnlyList<T> Items => _items;

        /// <summary>Makes copies now, up to <paramref name="count"/> (and <see cref="Max"/>).</summary>
        public void Prewarm(int count)
        {
            while (_items.Count < Mathf.Min(count, Max))
            {
                Make();
            }
        }

        /// <summary>A copy to use: a free one, else a new one while under <see cref="Max"/>, else the oldest.</summary>
        public T Get()
        {
            foreach (T item in _items)
            {
                if (item != null && !_isBusy(item))
                {
                    return item;
                }
            }
            if (_items.Count < Max)
            {
                return Make();
            }
            T reused = _items[_oldest];
            _oldest = (_oldest + 1) % _items.Count;
            return reused;
        }

        private T Make()
        {
            T item = UnityEngine.Object.Instantiate(_prefab, _parent);
            item.name = _prefab.name + " " + (_items.Count + 1);
            _items.Add(item);
            Created++;
            return item;
        }
    }
}
