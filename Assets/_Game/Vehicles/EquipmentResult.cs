namespace GoldMineFrontier.Vehicles
{
    /// <summary>Result of a request to <see cref="EquipmentFleet"/> (STEP 069). Anything but Success changed nothing. (장비 요청 결과)</summary>
    public enum EquipmentResult
    {
        Success = 0,
        UnknownEquipment = 1,
        UnknownModel = 2,
        NotAllowed = 3,
        InvalidValue = 4,
        InvalidId = 5,
        StorageFailed = 6,
        FleetFull = 7,
    }
}
