namespace GoldMineFrontier.Logistics
{
    /// <summary>Answer of a transport request command (STEP 076). Anything but Success changed nothing. (운송 요청 명령 결과)</summary>
    public enum TransportResult
    {
        Success,
        UnknownRequest,
        UnknownStorage,
        SameStorage,
        StorageCannotHold,
        InvalidAmount,
        InvalidPriority,
        TooManyRequests,
        Failed,
    }
}
