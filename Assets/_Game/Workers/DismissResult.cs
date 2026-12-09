namespace GoldMineFrontier.Workers
{
    /// <summary>Result of dismissing a worker (STEP 059). Anything but Success changed nothing in the roster. (해고 결과)</summary>
    public enum DismissResult
    {
        Success = 0,

        /// <summary>No hired worker with this id (never hired, or already dismissed).</summary>
        UnknownWorker = 1,

        /// <summary>Asked from inside another dismissal's events.</summary>
        Busy = 2,

        /// <summary>A job or equipment place still points at the worker after releasing; the worker stays (should never happen).</summary>
        LinksRemain = 3,
    }
}
