namespace GoldMineFrontier.Workers
{
    /// <summary>Result of assigning a miner to an ore vein (STEP 064). Anything but Success changes nothing.</summary>
    public enum AssignResult
    {
        Success = 0,

        /// <summary>No hired worker with that id.</summary>
        UnknownWorker = 1,

        /// <summary>No ore vein with that id.</summary>
        UnknownVein = 2,

        /// <summary>The miner already has a vein (this one or another) — cancel that first. Never on two at once.</summary>
        AlreadyAssigned = 3,

        /// <summary>Every work spot of the vein is taken (the card's max workers).</summary>
        VeinFull = 4,

        /// <summary>The vein has no ore left.</summary>
        VeinDepleted = 5,

        /// <summary>The miner is owed wages and is not given work (developer decision).</summary>
        Unpaid = 6,

        /// <summary>The miner is busy (wrapping up, resting); try again when it is idle or walking.</summary>
        Busy = 7,
    }
}
