using System.Collections.Generic;
using GoldMineFrontier.Core;

namespace GoldMineFrontier.Vehicles
{
    /// <summary>
    /// Long jam detection (STEP 081, developer decisions): a vehicle that should drive but stays within <see cref="MoveStep"/> of the
    /// same place for <see cref="JamSeconds"/> (game-speed seconds: 20 s at 1x, quicker at 2x / 3x, nothing while paused) is jammed.
    /// The first time asks for <see cref="JamStep.Retry"/> (find the way again and squeeze past), another
    /// <see cref="JamSeconds"/> asks for <see cref="JamStep.GiveUp"/> (free the spot, give the request back, drive home).
    /// Driving on resets everything. Time spent working at a spot or standing in line is not counted (the caller says so).
    /// Pure data — the scene side measures the position and acts.
    /// (장시간 정체 감지: 0.5 m 안에서 20초 → 1단계 다시 시도, 20초 더 → 2단계 포기)
    /// </summary>
    public sealed class JamWatch
    {
        /// <summary>Developer decision: 20 s at 1x without really moving.</summary>
        public const float JamSeconds = 20f;

        /// <summary>Moving at least this far from where the count started resets it, meters.</summary>
        public const float MoveStep = 0.5f;

        private readonly Dictionary<GameId, Entry> _entries = new Dictionary<GameId, Entry>();

        /// <summary>
        /// One frame for <paramref name="id"/> at (<paramref name="x"/>, <paramref name="z"/>): <paramref name="deltaSeconds"/> game-speed
        /// seconds passed and <paramref name="counting"/> says whether it should be driving now (false forgets the count).
        /// </summary>
        public JamStep Tick(GameId id, float x, float z, float deltaSeconds, bool counting)
        {
            if (!counting)
            {
                _entries.Remove(id);
                return JamStep.None;
            }
            if (!_entries.TryGetValue(id, out Entry entry))
            {
                _entries[id] = new Entry { X = x, Z = z };
                return JamStep.None;
            }
            float dx = x - entry.X;
            float dz = z - entry.Z;
            if (dx * dx + dz * dz >= MoveStep * MoveStep)
            {
                entry.X = x;
                entry.Z = z;
                entry.Seconds = 0f;
                entry.Level = 0;
                return JamStep.None;
            }
            if (deltaSeconds > 0f)
            {
                entry.Seconds += deltaSeconds;
            }
            if (entry.Seconds < JamSeconds)
            {
                return JamStep.None;
            }
            entry.Seconds = 0f;
            if (entry.Level == 0)
            {
                entry.Level = 1;
                return JamStep.Retry;
            }
            _entries.Remove(id);
            return JamStep.GiveUp;
        }

        /// <summary>Seconds counted without moving (0 when not counted).</summary>
        public float SecondsStill(GameId id) => _entries.TryGetValue(id, out Entry entry) ? entry.Seconds : 0f;

        /// <summary>0 = no recovery yet, 1 = the first recovery step was asked for.</summary>
        public int LevelOf(GameId id) => _entries.TryGetValue(id, out Entry entry) ? entry.Level : 0;

        public void Forget(GameId id) => _entries.Remove(id);

        public void Clear() => _entries.Clear();

        private sealed class Entry
        {
            public float X;
            public float Z;
            public float Seconds;
            public int Level;
        }
    }
}
