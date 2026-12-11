namespace GoldMineFrontier.Vehicles
{
    /// <summary>Answer of a route spot gate (STEP 077). (작업 자리 들어가기 답: 자리 없음·들어감·줄 서기)</summary>
    public enum SpotAccess
    {
        /// <summary>The route point is no work spot: drive on.</summary>
        NoSpot,

        /// <summary>The spot is reserved for this truck.</summary>
        Granted,

        /// <summary>The spot is taken: wait in line at the given place.</summary>
        Waiting,
    }
}
