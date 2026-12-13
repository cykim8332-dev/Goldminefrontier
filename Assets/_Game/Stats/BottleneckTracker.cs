using System;

namespace GoldMineFrontier.Stats
{
    /// <summary>
    /// Remembers the bottleneck of the last <see cref="WindowMinutes"/> game minutes (STEP 088) and picks the one that held production up
    /// the longest, if it did for at least <see cref="MinMinutes"/> of them (short waits, like one truck turning round, do not count).
    /// Not saved: after loading it fills again within an hour of game time.
    /// (최근 게임 60분 병목 기록: 가장 오래 막힌 단계)
    /// </summary>
    public sealed class BottleneckTracker
    {
        public const int WindowMinutes = 60;
        public const int MinMinutes = 10;

        private static readonly int KindCount = Enum.GetValues(typeof(Bottleneck)).Length;

        private readonly Bottleneck[] _minutes = new Bottleneck[WindowMinutes];
        private int _next;

        /// <summary>Minutes recorded so far (up to <see cref="WindowMinutes"/>).</summary>
        public int Count { get; private set; }

        /// <summary>The bottleneck of the latest minute (None before any).</summary>
        public Bottleneck Latest => Count == 0 ? Bottleneck.None : _minutes[(_next + WindowMinutes - 1) % WindowMinutes];

        public void Add(Bottleneck minute)
        {
            _minutes[_next] = minute;
            _next = (_next + 1) % WindowMinutes;
            if (Count < WindowMinutes)
            {
                Count++;
            }
        }

        public void Clear()
        {
            _next = 0;
            Count = 0;
        }

        /// <summary>Minutes in the window held up by <paramref name="kind"/>.</summary>
        public int MinutesOf(Bottleneck kind)
        {
            int n = 0;
            for (int i = 0; i < Count; i++)
            {
                if (_minutes[i] == kind)
                {
                    n++;
                }
            }
            return n;
        }

        /// <summary>
        /// The bottleneck that held production up the longest in the window (at least <see cref="MinMinutes"/>), else None.
        /// A tie goes to the earlier stage of the line (lower number).
        /// </summary>
        public Bottleneck Current(out int minutes)
        {
            var counts = new int[KindCount];
            for (int i = 0; i < Count; i++)
            {
                counts[(int)_minutes[i]]++;
            }
            Bottleneck best = Bottleneck.None;
            minutes = 0;
            for (int k = 1; k < KindCount; k++)
            {
                if (counts[k] > minutes)
                {
                    minutes = counts[k];
                    best = (Bottleneck)k;
                }
            }
            if (minutes < MinMinutes)
            {
                minutes = 0;
                return Bottleneck.None;
            }
            return best;
        }
    }
}
