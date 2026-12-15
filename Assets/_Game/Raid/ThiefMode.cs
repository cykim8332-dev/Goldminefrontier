namespace GoldMineFrontier.Raid
{
    /// <summary>What a thief is doing (STEP 102). Numbers may be saved later: only append at the end. (도둑이 지금 하는 일)</summary>
    public enum ThiefMode
    {
        Approaching = 0, // walking to a gold vault
        Stealing = 1,    // at the vault (the gold itself is taken from STEP 104)
        Fleeing = 2,     // running to the map edge
        Fighting = 3,    // hitting back at a guard that hit it
        Down = 4,        // caught (health 0)
        Escaped = 5,     // reached the edge: leaves the map
    }
}
