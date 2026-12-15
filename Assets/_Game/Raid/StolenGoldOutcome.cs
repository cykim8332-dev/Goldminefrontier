namespace GoldMineFrontier.Raid
{
    /// <summary>
    /// How one theft ended (STEP 105): still carried, back in the vault, waiting for room in the vault, or lost for good.
    /// A theft ends in exactly one of Recovered (Returning while the vault is full) or Lost. (도난 결과: 들고 있음·회수·회수 대기·손실)
    /// </summary>
    public enum StolenGoldOutcome
    {
        Carried = 0,
        Recovered = 1,
        Returning = 2,
        Lost = 3,
    }
}
