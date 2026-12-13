namespace GoldMineFrontier.Construction
{
    /// <summary>
    /// What takes up a construction grid cell (STEP 091, developer decision: everything already in the mine, with its kind, so the
    /// build check (STEP 093) can say why a cell is taken). (격자 칸을 차지한 것의 종류)
    /// </summary>
    public enum CellUse
    {
        Free = 0,
        Building = 1,
        Vein = 2,
        VeinWork = 3,
        Road = 4,
        Parking = 5,
        TransportSpot = 6,
        TestSpace = 7,
        OutOfBounds = 8,
    }
}
