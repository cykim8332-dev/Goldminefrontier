namespace GoldMineFrontier.Mining
{
    /// <summary>
    /// Outcome of a request to change an ore vein (STEP 046). Anything but Success leaves the vein unchanged.
    /// (광맥 변경 요청 결과: Success가 아니면 아무것도 바뀌지 않음)
    /// </summary>
    public enum VeinResult
    {
        Success = 0,
        UnknownVein = 1,
        InvalidAmount = 2,
        Depleted = 3,
        Stopped = 4,
        WorkersFull = 5,
        InvalidWorker = 6,
        WorkerAlreadyAssigned = 7,
        WorkerNotAssigned = 8,

        /// <summary>STEP 050: the id for the mined ore batch is not a valid OreBatch id.</summary>
        InvalidBatch = 9,

        /// <summary>STEP 071: the id is not a valid Equipment id.</summary>
        InvalidEquipment = 10,

        /// <summary>STEP 071: the vein already has its excavator.</summary>
        EquipmentFull = 11,

        /// <summary>STEP 071: that machine already works a vein.</summary>
        EquipmentAlreadyAssigned = 12,

        /// <summary>STEP 071: that machine is not on this vein.</summary>
        EquipmentNotAssigned = 13,
    }
}
