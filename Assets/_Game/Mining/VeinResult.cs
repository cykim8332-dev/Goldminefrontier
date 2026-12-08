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
    }
}
