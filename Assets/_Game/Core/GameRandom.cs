using System;

namespace GoldMineFrontier.Core
{
    /// <summary>
    /// Repeatable random numbers for game rules (STEP 055): the same seed always gives the same numbers on every device
    /// (SplitMix64, whole-number math only). The whole state is one number (<see cref="State"/>), so it can be saved and
    /// continued exactly (recruitment market, STEP 056). Not for security. Use one instance per purpose.
    /// (같은 시드 = 같은 숫자. 상태가 숫자 하나라 저장·이어 쓰기 가능)
    /// </summary>
    public sealed class GameRandom
    {
        private ulong _state;

        public GameRandom(ulong seed)
        {
            _state = seed;
        }

        /// <summary>Everything needed to continue this sequence (save it, then <c>new GameRandom(state)</c>).</summary>
        public ulong State => _state;

        /// <summary>Next 64-bit number.</summary>
        public ulong NextULong()
        {
            unchecked
            {
                _state += 0x9E3779B97F4A7C15UL;
                ulong z = _state;
                z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
                z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
                return z ^ (z >> 31);
            }
        }

        /// <summary>A whole number from <paramref name="min"/> to <paramref name="max"/>, both included, every value equally likely.</summary>
        public int Range(int min, int max)
        {
            if (max < min)
            {
                throw new ArgumentException("Range max " + max + " is below min " + min + ".");
            }
            ulong span = (ulong)((long)max - min) + 1;
            // Reject the top part that would make some values more likely (unbiased).
            ulong limit = ulong.MaxValue - (ulong.MaxValue % span + 1) % span;
            ulong value;
            do
            {
                value = NextULong();
            }
            while (value > limit);
            return (int)(min + (long)(value % span));
        }

        /// <summary>
        /// Picks an index with chances in proportion to <paramref name="weights"/> (0 = never). Throws when no weight is positive
        /// or any is negative.
        /// </summary>
        public int PickWeighted(System.Collections.Generic.IReadOnlyList<int> weights)
        {
            if (weights == null || weights.Count == 0)
            {
                throw new ArgumentException("No weights to pick from.");
            }
            long total = 0;
            foreach (int w in weights)
            {
                if (w < 0)
                {
                    throw new ArgumentException("Weights cannot be negative.");
                }
                total += w;
            }
            if (total <= 0 || total > int.MaxValue)
            {
                throw new ArgumentException("Weights must add up to 1.." + int.MaxValue + ", got " + total + ".");
            }
            int roll = Range(0, (int)total - 1);
            for (int i = 0; i < weights.Count; i++)
            {
                roll -= weights[i];
                if (roll < 0)
                {
                    return i;
                }
            }
            throw new InvalidOperationException("Weighted pick fell through.");
        }
    }
}
