namespace GoldMineFrontier.Workers
{
    /// <summary>Result of a worker roster request (STEP 052). Anything but Success changed nothing. (광부 명부 요청 결과)</summary>
    public enum WorkerResult
    {
        Success = 0,
        UnknownWorker = 1,
        InvalidName = 2,
        InvalidType = 3,
        InvalidStats = 4,
        InvalidSalary = 5,
        InvalidAmount = 6,
    }
}
