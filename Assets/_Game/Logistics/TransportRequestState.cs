namespace GoldMineFrontier.Logistics
{
    /// <summary>
    /// Where a transport request stands (STEP 076; STEP 080: a truck takes it, delivers it, or gives it back). Only append.
    /// (운송 요청 상태: 대기·취소·진행 중·완료)
    /// </summary>
    public enum TransportRequestState
    {
        /// <summary>In the list, waiting for a truck.</summary>
        Waiting = 0,

        /// <summary>Cancelled and taken out of the list.</summary>
        Cancelled = 1,

        /// <summary>STEP 080: in the list, taken by a truck (<see cref="TransportRequest.TruckId"/>). Saved as waiting.</summary>
        InProgress = 2,

        /// <summary>STEP 080: delivered and taken out of the list.</summary>
        Completed = 3,
    }
}
