namespace GoldMineFrontier.Construction
{
    /// <summary>The answer of building a building (STEP 094, <see cref="BuildingConstruction.TryBuild"/>). (건설 결과)</summary>
    public enum BuildResult
    {
        /// <summary>Paid, on the list, standing in the mine, cells taken.</summary>
        Success = 0,

        /// <summary>Another build was still being processed (a second tap from inside the first); nothing changed.</summary>
        Busy = 1,

        /// <summary>The placement check refused it (see the returned <see cref="PlacementCheck"/>); nothing changed.</summary>
        NotAllowed = 2,

        /// <summary>The wallet refused the payment; nothing changed.</summary>
        PaymentFailed = 3,

        /// <summary>Paid but the building list refused it; the money was paid back.</summary>
        RegisterFailed = 4,

        /// <summary>Paid and listed but the building object could not be made; taken off the list and the money paid back.</summary>
        SpawnFailed = 5,

        /// <summary>The construction system is not running.</summary>
        NotReady = 6,
    }
}
