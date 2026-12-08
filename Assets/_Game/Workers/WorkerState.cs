using System;
using GoldMineFrontier.Core;
using GoldMineFrontier.Data;

namespace GoldMineFrontier.Workers
{
    /// <summary>
    /// One hired worker's data during play (STEP 052): id, name, type card, stats, daily salary, experience and fatigue.
    /// Every worker has its own copy, so changing one never touches another.
    /// Read it freely; change it only through <see cref="WorkerRoster"/>, which checks every request and publishes events.
    /// (고용된 광부 한 명의 데이터: ID·이름·유형 카드·능력치·하루 급여·경험치·피로도. 변경은 WorkerRoster를 통해서만)
    /// </summary>
    public sealed class WorkerState : EntityState
    {
        internal WorkerState(GameId id, string name, WorkerTypeDefinition type, WorkerStats stats, long dailySalary,
            long experience, int fatigue)
            : base(id, type != null ? type.DefinitionId : null)
        {
            if (id.Kind != EntityKind.Worker)
            {
                throw new ArgumentException("A worker needs a Worker id, got " + id + ".", nameof(id));
            }
            Name = name;
            Type = type;
            Stats = stats;
            DailySalary = dailySalary;
            Experience = experience;
            Fatigue = fatigue;
        }

        /// <summary>Display name (1..<see cref="WorkerRoster.MaxNameLength"/> characters).</summary>
        public string Name { get; }

        /// <summary>The worker type card this worker was made from (read-only settings).</summary>
        public WorkerTypeDefinition Type { get; }

        public WorkerStats Stats { get; }

        /// <summary>Salary paid every game day, whole dollars (paid from STEP 060).</summary>
        public long DailySalary { get; }

        /// <summary>Experience points earned so far (never goes down; growth rules in STEP 067).</summary>
        public long Experience { get; private set; }

        /// <summary>Fatigue from <see cref="WorkerRoster.MinFatigue"/> (rested) to <see cref="WorkerRoster.MaxFatigue"/> (exhausted).</summary>
        public int Fatigue { get; private set; }

        internal void SetExperience(long experience) => Experience = experience;

        internal void SetFatigue(int fatigue) => Fatigue = fatigue;

        public override string ToString() => "Worker " + Id + " " + Name + " (" + Stats + ", $" + DailySalary + "/day, XP " + Experience + ", fatigue " + Fatigue + ")";
    }
}
