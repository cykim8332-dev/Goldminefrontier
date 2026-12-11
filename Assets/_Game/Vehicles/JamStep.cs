namespace GoldMineFrontier.Vehicles
{
    /// <summary>What a long jam asks for (STEP 081): nothing yet, the first recovery step, or giving up the drive.</summary>
    public enum JamStep
    {
        None = 0,
        Retry = 1,
        GiveUp = 2,
    }
}
