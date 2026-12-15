using GoldMineFrontier.Core;

namespace GoldMineFrontier.Workers
{
    /// <summary>
    /// One hired guard (STEP 100): its id (the same Guard#n as its combat character), name, daily wage and its place in front of
    /// the guard post (0..max-1). Made only by <see cref="GuardHiring"/>. (고용된 경비원 한 명: ID·이름·하루 급여·초소 앞 자리)
    /// </summary>
    public sealed class GuardRecord
    {
        internal GuardRecord(GameId id, string name, long dailyWage, int place)
        {
            Id = id;
            Name = name;
            DailyWage = dailyWage;
            Place = place;
        }

        public GameId Id { get; }
        public string Name { get; }
        public long DailyWage { get; }

        /// <summary>Its place in front of the guard post (0 = first).</summary>
        public int Place { get; }

        public override string ToString() => Id + " " + Name;
    }
}
