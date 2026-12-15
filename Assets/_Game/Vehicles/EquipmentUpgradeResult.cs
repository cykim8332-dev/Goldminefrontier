namespace GoldMineFrontier.Vehicles
{
    /// <summary>The answer of upgrading a machine (STEP 097, <see cref="EquipmentUpgrades"/>). (장비 업그레이드 결과)</summary>
    public enum EquipmentUpgradeResult
    {
        /// <summary>Paid, one level up, its effect applied.</summary>
        Success = 0,

        /// <summary>Another upgrade was still being processed; nothing changed.</summary>
        Busy = 1,

        /// <summary>No such machine; nothing changed.</summary>
        NotFound = 2,

        /// <summary>Already at the top level; nothing changed.</summary>
        MaxLevel = 3,

        /// <summary>Not enough money for the next level; nothing changed.</summary>
        NotEnoughMoney = 4,

        /// <summary>The wallet refused the payment; nothing changed.</summary>
        PaymentFailed = 5,

        /// <summary>Paid but the level or its effect could not be applied; everything and the money were put back.</summary>
        ApplyFailed = 6,
    }
}
