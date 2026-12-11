namespace GoldMineFrontier.Vehicles
{
    /// <summary>
    /// What a piece of equipment is doing (STEP 069, developer decision). Saved as numbers: only append new values.
    /// (장비 작업 상태: 주차·이동·작업·연료 없음·고장)
    /// </summary>
    public enum EquipmentWorkState
    {
        Parked = 0,
        Moving = 1,
        Working = 2,
        OutOfFuel = 3,
        Broken = 4,
    }
}
