namespace GoldMineFrontier.Logistics
{
    /// <summary>
    /// Where a transport request stands (STEP 076). Trucks taking requests come in STEP 080. Stored in save files: only append.
    /// (운송 요청 상태: 대기·취소)
    /// </summary>
    public enum TransportRequestState
    {
        /// <summary>In the list, waiting for a truck.</summary>
        Waiting = 0,

        /// <summary>Cancelled and taken out of the list.</summary>
        Cancelled = 1,
    }
}
