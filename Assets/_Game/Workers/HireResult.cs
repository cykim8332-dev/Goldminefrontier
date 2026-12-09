namespace GoldMineFrontier.Workers
{
    /// <summary>
    /// Outcome of hiring a candidate (STEP 057). Anything but Success means nothing changed: no money taken, no worker added,
    /// the candidate still on the list. (채용 결과: Success 외에는 아무것도 바뀌지 않음)
    /// </summary>
    public enum HireResult
    {
        /// <summary>Hired: the hire cost was paid once, the worker was added and the candidate left the list.</summary>
        Success = 0,

        /// <summary>The candidate is not on the list (already hired — e.g. a second tap — or replaced by a new list).</summary>
        CandidateNotAvailable = 1,

        /// <summary>Already as many workers as allowed.</summary>
        RosterFull = 2,

        /// <summary>Not enough money for the hire cost. Normal in play; may be tried again later.</summary>
        InsufficientFunds = 3,

        /// <summary>The candidate's values cannot make a worker (a bug or broken data).</summary>
        InvalidCandidate = 4,

        /// <summary>A hire is already being processed (a hire started from inside another hire's events).</summary>
        Busy = 5,

        /// <summary>The wallet refused the payment for another reason (a bug in setup).</summary>
        PaymentFailed = 6,
    }
}
