using System;
using System.Collections.Generic;
using GoldMineFrontier.Core;

namespace GoldMineFrontier.Logistics
{
    /// <summary>
    /// Work spot reservations and lines (STEP 077, developer decisions: one loading and one unloading spot, later trucks line up in order).
    /// The only place that hands out spots. A spot has at most one holder; when it is free only the first truck in line may take it (no
    /// cutting in); a truck that is not first stays in line. <see cref="Release"/> frees everything a truck holds and takes it out of every
    /// line. Not saved: after loading every truck is parked, so every spot starts free.
    /// (작업 자리 예약과 대기 줄: 한 자리 한 대, 자리가 비면 줄 맨 앞만, 풀면 모든 줄에서 빠짐)
    /// </summary>
    public sealed class SpotReservations
    {
        private const string LogCategory = "Logistics";

        private readonly Dictionary<string, GameId> _holders = new Dictionary<string, GameId>(StringComparer.Ordinal);
        private readonly Dictionary<string, List<GameId>> _lines = new Dictionary<string, List<GameId>>(StringComparer.Ordinal);

        /// <summary>The truck holding the spot, or None.</summary>
        public GameId HolderOf(string spotKey) =>
            spotKey != null && _holders.TryGetValue(spotKey, out GameId holder) ? holder : GameId.None;

        /// <summary>Trucks waiting for the spot, first in line first.</summary>
        public IReadOnlyList<GameId> LineOf(string spotKey) =>
            spotKey != null && _lines.TryGetValue(spotKey, out List<GameId> line) ? line : (IReadOnlyList<GameId>)Array.Empty<GameId>();

        /// <summary>Place of the truck in the spot's line (1 = next), or 0 when it is not in that line.</summary>
        public int PlaceOf(string spotKey, GameId truckId)
        {
            int index = spotKey != null && _lines.TryGetValue(spotKey, out List<GameId> line) ? line.IndexOf(truckId) : -1;
            return index + 1;
        }

        /// <summary>Spots the truck holds.</summary>
        public List<string> HeldBy(GameId truckId)
        {
            var held = new List<string>();
            foreach (KeyValuePair<string, GameId> pair in _holders)
            {
                if (pair.Value == truckId)
                {
                    held.Add(pair.Key);
                }
            }
            return held;
        }

        /// <summary>
        /// Asks for the spot: Reserved when it is this truck's (asking again is fine) or free with nobody waiting before it; otherwise the
        /// truck joins the end of the line (once) and gets its place.
        /// </summary>
        public ReservationResult TryReserve(string spotKey, GameId truckId, out int place)
        {
            place = 0;
            if (string.IsNullOrEmpty(spotKey) || !truckId.IsValid)
            {
                return ReservationResult.Invalid;
            }
            GameId holder = HolderOf(spotKey);
            if (holder == truckId)
            {
                return ReservationResult.Reserved;
            }
            if (!_lines.TryGetValue(spotKey, out List<GameId> line))
            {
                line = new List<GameId>();
                _lines[spotKey] = line;
            }
            if (!holder.IsValid && (line.Count == 0 || line[0] == truckId))
            {
                line.Remove(truckId);
                _holders[spotKey] = truckId;
                GameLog.Info(LogCategory, truckId + " reserved " + spotKey + ".");
                return ReservationResult.Reserved;
            }
            if (!line.Contains(truckId))
            {
                line.Add(truckId);
                GameLog.Info(LogCategory, truckId + " waits for " + spotKey + " (place " + line.Count + ").");
            }
            place = line.IndexOf(truckId) + 1;
            return ReservationResult.Queued;
        }

        /// <summary>Frees every spot the truck holds and takes it out of every line. True when something changed.</summary>
        public bool Release(GameId truckId)
        {
            bool changed = false;
            foreach (string key in HeldBy(truckId))
            {
                _holders.Remove(key);
                GameLog.Info(LogCategory, truckId + " freed " + key + ".");
                changed = true;
            }
            foreach (List<GameId> line in _lines.Values)
            {
                changed |= line.Remove(truckId);
            }
            return changed;
        }

        /// <summary>Frees every spot and empties every line (new game).</summary>
        public void Clear()
        {
            _holders.Clear();
            _lines.Clear();
        }
    }
}
