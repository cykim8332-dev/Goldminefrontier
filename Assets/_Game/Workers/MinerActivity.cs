namespace GoldMineFrontier.Workers
{
    /// <summary>
    /// What a hired miner is doing (STEP 063). A miner is in exactly one at a time (numbers fixed; new ones go at the end).
    /// (광부가 지금 하는 일: 언제나 하나만)
    /// </summary>
    public enum MinerActivity
    {
        /// <summary>Standing by, ready for a job.</summary>
        Idle = 0,

        /// <summary>Walking somewhere (to a vein, a vehicle or a rest spot).</summary>
        Moving = 1,

        /// <summary>Working at an ore vein (work state).</summary>
        Mining = 2,

        /// <summary>Driving a vehicle or machine (work state, STEP 072~).</summary>
        Driving = 3,

        /// <summary>Resting to lose fatigue (STEP 066).</summary>
        Resting = 4,

        /// <summary>Wrapping up mining or driving for a few game minutes, then Idle (developer decision).</summary>
        Finishing = 5,
    }
}
