namespace GoldMineFrontier.Construction
{
    /// <summary>The answer of upgrading a building (STEP 097, <see cref="BuildingUpgrades"/>). (건물 업그레이드 결과)</summary>
    public enum BuildingUpgradeResult
    {
        /// <summary>Paid, one level up, its effect applied.</summary>
        Success = 0,

        /// <summary>Another upgrade was still being processed; nothing changed.</summary>
        Busy = 1,

        /// <summary>The construction system is not running.</summary>
        NotReady = 2,

        /// <summary>No such building; nothing changed.</summary>
        NotFound = 3,

        /// <summary>A building built in the game: it does not work yet, so it cannot be upgraded (KI-030); nothing changed.</summary>
        NotWorking = 4,

        /// <summary>Its card has no (more) upgrade levels; nothing changed.</summary>
        MaxLevel = 5,

        /// <summary>Not enough money for the next level; nothing changed.</summary>
        NotEnoughMoney = 6,

        /// <summary>The wallet refused the payment; nothing changed.</summary>
        PaymentFailed = 7,

        /// <summary>Paid but the effect could not be applied; the level and the money were put back.</summary>
        ApplyFailed = 8,
    }
}
