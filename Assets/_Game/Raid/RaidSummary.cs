namespace GoldMineFrontier.Raid
{
    /// <summary>
    /// How a raid went (STEP 106, the battle result window): how many thieves, caught and got away, and the gold they stole, the gold
    /// recovered (with what still waits for room) and the gold lost, milligrams. (습격 결과)
    /// </summary>
    public readonly struct RaidSummary
    {
        public RaidSummary(int day, RaidSide side, int thieves, int caught, int escaped, long stolen, long recovered, long lost)
        {
            Day = day;
            Side = side;
            Thieves = thieves;
            Caught = caught;
            Escaped = escaped;
            Stolen = stolen;
            Recovered = recovered;
            Lost = lost;
        }

        public int Day { get; }

        public RaidSide Side { get; }

        public int Thieves { get; }

        public int Caught { get; }

        public int Escaped { get; }

        public long Stolen { get; }

        public long Recovered { get; }

        public long Lost { get; }
    }
}
