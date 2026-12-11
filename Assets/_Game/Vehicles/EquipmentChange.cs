namespace GoldMineFrontier.Vehicles
{
    /// <summary>What changed on a piece of equipment (STEP 069). (장비 변화 종류)</summary>
    public enum EquipmentChange
    {
        Added = 0,
        StateChanged = 1,
        Moved = 2,
        DurabilityChanged = 3,
        OperatorChanged = 4,
        Upgraded = 5,
    }
}
