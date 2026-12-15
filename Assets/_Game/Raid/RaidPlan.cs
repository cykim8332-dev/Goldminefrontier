namespace GoldMineFrontier.Raid
{
    /// <summary>A raid decided for a day (STEP 106): when the thieves arrive (total game minutes), from which side and how many. (하루의 습격 계획)</summary>
    public readonly struct RaidPlan
    {
        public RaidPlan(int day, long arriveMinute, RaidSide side, int thieves, long warnMinute)
        {
            Day = day;
            ArriveMinute = arriveMinute;
            Side = side;
            Thieves = thieves;
            WarnMinute = warnMinute;
        }

        public int Day { get; }

        /// <summary>When the thieves come in, total game minutes.</summary>
        public long ArriveMinute { get; }

        /// <summary>When the warning shows, total game minutes.</summary>
        public long WarnMinute { get; }

        public RaidSide Side { get; }

        public int Thieves { get; }

        public override string ToString() => "day " + Day + ", " + Thieves + " thieves from the " + Side + " at minute " + ArriveMinute;
    }
}
