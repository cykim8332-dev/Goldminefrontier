namespace GoldMineFrontier.Construction
{
    /// <summary>
    /// Which way a building faces, in quarter turns clockwise seen from above (STEP 090). Saved as a number: never renumber.
    /// (건물 방향: 위에서 본 시계 방향 90° 단위)
    /// </summary>
    public enum BuildingRotation
    {
        Deg0 = 0,
        Deg90 = 1,
        Deg180 = 2,
        Deg270 = 3,
    }
}
