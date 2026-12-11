namespace GoldMineFrontier.Workers
{
    /// <summary>
    /// Outcome of putting a miner in a machine's driver seat or taking it out (STEP 072). Anything but Success changes nothing.
    /// (운전원 배정·하차 결과: Success가 아니면 아무것도 바뀌지 않음)
    /// </summary>
    public enum OperatorResult
    {
        Success = 0,
        UnknownEquipment = 1,
        UnknownWorker = 2,

        /// <summary>The miner is owed wages (developer decision STEP 060: no work for an unpaid miner).</summary>
        Unpaid = 3,

        /// <summary>The miner has a vein job (one job at a time).</summary>
        HasVeinJob = 4,

        /// <summary>The miner already drives another machine (one seat at a time).</summary>
        AlreadyDriving = 5,

        /// <summary>The miner is busy (resting, wrapping up) — only an Idle or walking miner can be picked.</summary>
        Busy = 6,

        /// <summary>The machine has no operator (nothing to take out).</summary>
        NotAssigned = 7,
    }
}
