namespace GoldMineFrontier.Logistics
{
    /// <summary>
    /// How soon a transport request should be served (STEP 076, developer decision: three levels; inside a level the oldest first).
    /// Stored in save files as numbers: never change them.
    /// (운송 요청 우선순위: 낮음·보통·높음)
    /// </summary>
    public enum TransportPriority
    {
        Low = 0,
        Normal = 1,
        High = 2,
    }
}
