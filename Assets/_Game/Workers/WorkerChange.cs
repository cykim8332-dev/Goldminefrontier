namespace GoldMineFrontier.Workers
{
    /// <summary>What happened to a worker (STEP 052). (광부 변화 종류)</summary>
    public enum WorkerChange
    {
        /// <summary>Joined the roster.</summary>
        Added = 0,

        /// <summary>Left the roster; the id is never used again.</summary>
        Removed = 1,

        ExperienceGained = 2,

        FatigueChanged = 3,
    }
}
