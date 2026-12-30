using System.Collections.Generic;
using GoldMineFrontier.Core;
using GoldMineFrontier.Workers;

namespace GoldMineFrontier.UI
{
    /// <summary>
    /// Orders the crew list (STEP 122): best miner, highest wage or most tired first; workers that are equal keep the order they were
    /// hired in. Only the list on screen changes, never the roster.
    /// (Crew 목록 순서: 채굴력·급여·피로도가 큰 순서, 같으면 고용한 순서. 화면 목록만 바뀜)
    /// </summary>
    public static class CrewSort
    {
        /// <summary>Fills <paramref name="result"/> with the hired workers in the chosen order.</summary>
        public static void Order(WorkerRoster roster, WorkerRules rules, CrewSortKey key, List<GameId> result)
        {
            result.Clear();
            if (roster == null)
            {
                return;
            }
            IReadOnlyList<GameId> ids = roster.WorkerIds;
            var entries = new List<(long Value, int Index, GameId Id)>(ids.Count);
            for (int i = 0; i < ids.Count; i++)
            {
                long value = roster.TryGet(ids[i], out WorkerState worker) ? ValueOf(worker, rules, key) : long.MinValue;
                entries.Add((value, i, ids[i]));
            }
            if (key != CrewSortKey.Hired)
            {
                entries.Sort((a, b) => a.Value != b.Value ? b.Value.CompareTo(a.Value) : a.Index.CompareTo(b.Index));
            }
            foreach ((long _, int _, GameId id) in entries)
            {
                result.Add(id);
            }
        }

        /// <summary>The number a worker is sorted by (bigger comes first).</summary>
        public static long ValueOf(WorkerState worker, WorkerRules rules, CrewSortKey key)
        {
            switch (key)
            {
                case CrewSortKey.Mining: return WorkerAbility.MiningEfficiency(rules, worker.Stats);
                case CrewSortKey.Wage: return worker.DailySalary;
                case CrewSortKey.Fatigue: return worker.Fatigue;
                default: return 0;
            }
        }
    }
}
