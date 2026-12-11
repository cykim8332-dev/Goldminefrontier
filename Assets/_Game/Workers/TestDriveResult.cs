namespace GoldMineFrontier.Workers
{
    /// <summary>Answer of <see cref="TruckDrives.TryStart"/> / <see cref="TruckDrives.TryStop"/> (STEP 074).</summary>
    public enum TestDriveResult
    {
        Success = 0,
        UnknownEquipment = 1,
        NotTruck = 2,
        AlreadyDriving = 3,
        NoRoute = 4,
        Unavailable = 5, // broken or out of fuel
        NotDriving = 6,
    }
}
