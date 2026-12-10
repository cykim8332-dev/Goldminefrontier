namespace GoldMineFrontier.Workers
{
    /// <summary>Result of asking a miner to change what it is doing (STEP 063). Anything but Success changes nothing.</summary>
    public enum MinerActivityResult
    {
        Success = 0,

        /// <summary>No hired worker with that id.</summary>
        UnknownWorker = 1,

        /// <summary>That change is not allowed from what the miner is doing now (for example Mining → Driving).</summary>
        NotAllowed = 2,

        /// <summary>The miner is owed wages and will not start work (STEP 060 developer decision).</summary>
        Unpaid = 3,

        /// <summary>Asked while this miner's previous change is still being announced; ask again afterwards.</summary>
        Busy = 4,
    }
}
