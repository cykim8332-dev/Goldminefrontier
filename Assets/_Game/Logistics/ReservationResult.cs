namespace GoldMineFrontier.Logistics
{
    /// <summary>Answer of a spot reservation (STEP 077). (자리 예약 결과)</summary>
    public enum ReservationResult
    {
        /// <summary>The spot is this truck's.</summary>
        Reserved,

        /// <summary>The spot is taken or others wait first: the truck is in line.</summary>
        Queued,

        /// <summary>No spot key or no valid truck: nothing changed.</summary>
        Invalid,
    }
}
