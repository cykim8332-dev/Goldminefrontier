namespace GoldMineFrontier.Vehicles
{
    /// <summary>
    /// What one game minute of work at a reserved spot came to (STEP 079): still working, finished (the truck may drive on), or blocked —
    /// it cannot go on now (the crusher hopper is full) and waits at the spot, trying again every minute.
    /// (자리에서 1분 일한 결과: 일하는 중 / 끝남 / 막혀서 기다림)
    /// </summary>
    public enum SpotWork
    {
        Working = 0,
        Finished = 1,
        Blocked = 2,
    }
}
