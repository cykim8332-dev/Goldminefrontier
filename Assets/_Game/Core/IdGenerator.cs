using System;
using System.Collections.Generic;

namespace GoldMineFrontier.Core
{
    /// <summary>
    /// Issues unique <see cref="GameId"/>s per kind: 1, 2, 3 ... Numbers are never reused,
    /// even after the entity is removed, so an old reference can never point to a new object.
    /// State can be saved and restored (STEP 027/107).
    /// (종류별로 1부터 번호를 발급. 삭제된 번호도 다시 쓰지 않는다)
    /// </summary>
    public sealed class IdGenerator : ISaveable
    {
        private readonly Dictionary<EntityKind, long> _lastIssued = new Dictionary<EntityKind, long>();

        // ---------- ISaveable (STEP 027) ----------

        public string SaveKey => "core.ids";

        public int SaveDataVersion => 1;

        public string CaptureJson() => UnityEngine.JsonUtility.ToJson(CaptureState());

        public bool TryValidateJson(string json, int version, out string error)
        {
            return TryParseSaveJson(json, out _, out error);
        }

        public void RestoreJson(string json, int version)
        {
            if (!TryParseSaveJson(json, out Dictionary<EntityKind, long> counters, out string error))
            {
                throw new InvalidOperationException("RestoreJson called with invalid data: " + error);
            }
            Apply(counters);
        }

        public void ResetToNewGame() => _lastIssued.Clear();

        private static bool TryParseSaveJson(string json, out Dictionary<EntityKind, long> counters, out string error)
        {
            counters = null;
            IdGeneratorSaveData data;
            try
            {
                data = string.IsNullOrWhiteSpace(json) ? null : UnityEngine.JsonUtility.FromJson<IdGeneratorSaveData>(json);
            }
            catch (ArgumentException ex)
            {
                error = "Id data is not valid JSON: " + ex.Message;
                return false;
            }
            return TryReadCounters(data, out counters, out error);
        }

        /// <summary>Returns a new id that has never been issued for this kind.</summary>
        public GameId Next(EntityKind kind)
        {
            if (kind == EntityKind.None)
            {
                throw new ArgumentException("Cannot issue an id for EntityKind.None.", nameof(kind));
            }

            long next = LastIssued(kind) + 1;
            _lastIssued[kind] = next;
            return new GameId(kind, next);
        }

        /// <summary>The highest number issued so far for this kind (0 if none).</summary>
        public long LastIssued(EntityKind kind)
        {
            return _lastIssued.TryGetValue(kind, out long value) ? value : 0;
        }

        /// <summary>
        /// Call for every id read from a save file. Raises the counter if needed so new ids
        /// can never collide with loaded ones, even if the saved counter was stale.
        /// </summary>
        public void EnsureIssued(GameId id)
        {
            if (!id.IsValid)
            {
                throw new ArgumentException("Cannot register an invalid id: " + id, nameof(id));
            }

            if (id.Value > LastIssued(id.Kind))
            {
                _lastIssued[id.Kind] = id.Value;
            }
        }

        /// <summary>Copies the counters for saving.</summary>
        public IdGeneratorSaveData CaptureState()
        {
            var state = new IdGeneratorSaveData();
            foreach (var pair in _lastIssued)
            {
                state.counters.Add(new IdGeneratorSaveData.Counter { kind = pair.Key, lastIssued = pair.Value });
            }
            return state;
        }

        /// <summary>
        /// Replaces the counters with saved ones. Rejects invalid data without changing anything.
        /// Returns false and a reason when the data is invalid.
        /// </summary>
        public bool TryRestoreState(IdGeneratorSaveData state, out string error)
        {
            if (!TryReadCounters(state, out Dictionary<EntityKind, long> restored, out error))
            {
                return false;
            }
            Apply(restored);
            return true;
        }

        private void Apply(Dictionary<EntityKind, long> restored)
        {
            _lastIssued.Clear();
            foreach (var pair in restored)
            {
                _lastIssued.Add(pair.Key, pair.Value);
            }
        }

        /// <summary>Checks saved counters without changing anything.</summary>
        private static bool TryReadCounters(IdGeneratorSaveData state, out Dictionary<EntityKind, long> restored, out string error)
        {
            restored = null;
            if (state == null || state.counters == null)
            {
                error = "Id state is missing.";
                return false;
            }

            var result = new Dictionary<EntityKind, long>();
            foreach (var counter in state.counters)
            {
                if (counter.kind == EntityKind.None || !Enum.IsDefined(typeof(EntityKind), counter.kind))
                {
                    error = "Unknown id kind in save data: " + (int)counter.kind;
                    return false;
                }
                if (counter.lastIssued < 0)
                {
                    error = "Negative id counter for " + counter.kind + ".";
                    return false;
                }
                if (result.ContainsKey(counter.kind))
                {
                    error = "Id counter for " + counter.kind + " appears twice.";
                    return false;
                }
                result.Add(counter.kind, counter.lastIssued);
            }

            restored = result;
            error = null;
            return true;
        }
    }
}
