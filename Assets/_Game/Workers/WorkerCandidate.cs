using GoldMineFrontier.Core;
using GoldMineFrontier.Data;

namespace GoldMineFrontier.Workers
{
    /// <summary>
    /// A hiring candidate (STEP 055): who could be hired, before hiring. Read-only.
    /// Daily salary is calculated from the stats (STEP 053 rules), hire cost comes from the type card.
    /// Hiring it (STEP 057) adds a worker with these values and a new Worker id.
    /// (채용 후보: Candidate ID·이름·유형·능력치·하루 급여·채용비. 읽기 전용)
    /// </summary>
    public sealed class WorkerCandidate
    {
        public WorkerCandidate(GameId id, string name, WorkerTypeDefinition type, WorkerStats stats, long dailySalary, long hireCost)
        {
            Id = id;
            Name = name;
            Type = type;
            Stats = stats;
            DailySalary = dailySalary;
            HireCost = hireCost;
        }

        /// <summary>Candidate id (EntityKind.Candidate).</summary>
        public GameId Id { get; }

        public string Name { get; }

        public WorkerTypeDefinition Type { get; }

        public WorkerStats Stats { get; }

        /// <summary>Salary per game day if hired, dollars.</summary>
        public long DailySalary { get; }

        /// <summary>One-time cost to hire, dollars.</summary>
        public long HireCost { get; }

        /// <summary>
        /// True when every value could be used to add a worker: Candidate id, valid name, a type card, stats 0..100 and money in range.
        /// </summary>
        public bool IsValid => Id.IsValid && Id.Kind == EntityKind.Candidate && WorkerRoster.IsValidName(Name) && Type != null
            && Stats.IsValid && Money.IsValidAmount(DailySalary) && Money.IsValidAmount(HireCost);

        public override string ToString() => "Candidate " + Id + " " + Name + " (" + (Type != null ? Type.DisplayName : "no type") + ", " + Stats
            + ", $" + DailySalary + "/day, hire $" + HireCost + ")";
    }
}
