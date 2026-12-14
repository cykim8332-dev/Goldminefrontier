namespace GoldMineFrontier.Construction
{
    /// <summary>The answer of moving or demolishing a building (STEP 096, <see cref="BuildingChanges"/>). (건물 이동·철거 결과)</summary>
    public enum BuildingChangeResult
    {
        /// <summary>Moved (or demolished and paid back).</summary>
        Success = 0,

        /// <summary>Another move or demolish was still being processed; nothing changed.</summary>
        Busy = 1,

        /// <summary>The construction system is not running.</summary>
        NotReady = 2,

        /// <summary>No such building (already demolished, e.g. a second tap); nothing changed.</summary>
        NotFound = 3,

        /// <summary>A building the mine starts with (developer decision: only buildings built in the game may change); nothing changed.</summary>
        StartingBuilding = 4,

        /// <summary>Something is still stored in it; nothing changed.</summary>
        HasStock = 5,

        /// <summary>The new spot failed the placement check (see the returned <see cref="PlacementCheck"/>); nothing changed.</summary>
        NotAllowed = 6,

        /// <summary>The wallet refused the refund; the building was put back as it was.</summary>
        RefundFailed = 7,

        /// <summary>The building object could not be moved or found; the building was put back as it was.</summary>
        ObjectFailed = 8,
    }
}
