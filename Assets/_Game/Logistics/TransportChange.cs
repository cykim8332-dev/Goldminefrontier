namespace GoldMineFrontier.Logistics
{
    /// <summary>What happened to a transport request (STEP 076; STEP 080: taken, given back, delivered). (운송 요청 변화 종류)</summary>
    public enum TransportChange
    {
        Created,
        Cancelled,
        PriorityChanged,
        AutoChanged,
        Taken,
        Released,
        Completed,
    }
}
