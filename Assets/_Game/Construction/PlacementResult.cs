namespace GoldMineFrontier.Construction
{
    /// <summary>Why a building can or cannot be placed (STEP 093), in the order the checks run. (설치 검사 결과)</summary>
    public enum PlacementResult
    {
        /// <summary>Every rule is met.</summary>
        Ok = 0,
        /// <summary>A cell of the building is outside the mine.</summary>
        OutOfBounds = 1,
        /// <summary>A cell of the building is taken (a building, vein, work spot, road, parking, loading spot or the test space).</summary>
        Blocked = 2,
        /// <summary>The cell in front of the entrance is outside the mine or cannot be walked on.</summary>
        EntranceBlocked = 3,
        /// <summary>There is no way from the entrance to the truck road.</summary>
        NoRoadAccess = 4,
        /// <summary>The building would cut the way from another building's entrance to the road (a way that existed before).</summary>
        BlocksEntrance = 5,
        /// <summary>The building costs more than the money there is.</summary>
        NotEnoughMoney = 6,
        /// <summary>No card, or the construction system is not running.</summary>
        NotReady = 7,

        /// <summary>A miner or a machine stands on one of the cells (STEP 095). Cell = the first cell of the building.</summary>
        Occupied = 8,
    }
}
