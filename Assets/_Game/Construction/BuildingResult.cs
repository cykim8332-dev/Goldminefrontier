namespace GoldMineFrontier.Construction
{
    /// <summary>Answer of the building list (STEP 090). (건물 목록 요청 결과)</summary>
    public enum BuildingResult
    {
        Success = 0,
        InvalidId = 1,
        DuplicateId = 2,
        UnknownCard = 3,
        InvalidRotation = 4,
        InvalidLevel = 5,
        InvalidCell = 6,
        NotFound = 7,
    }
}
