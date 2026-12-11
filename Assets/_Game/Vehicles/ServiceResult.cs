namespace GoldMineFrontier.Vehicles
{
    /// <summary>
    /// Answer of a fuel or repair request (STEP 075: refuel, repair, buy fuel). Anything but Success changed nothing.
    /// (연료 보충·수리·연료 구매 요청의 결과)
    /// </summary>
    public enum ServiceResult
    {
        Success = 0,
        UnknownEquipment = 1,
        /// <summary>The machine is driving or working — refuel when it stands still.</summary>
        NotStopped = 2,
        /// <summary>The machine's tank (or the fuel tank building when buying) has no room.</summary>
        TankFull = 3,
        /// <summary>The fuel tank building is empty (or missing).</summary>
        NoFuelInStock = 4,
        /// <summary>Nothing to repair.</summary>
        NotDamaged = 5,
        InsufficientFunds = 6,
        PaymentFailed = 7,
        /// <summary>The stock or durability change failed after the checks (any payment was refunded).</summary>
        Failed = 8,
        /// <summary>Asked again from inside another request's events.</summary>
        Busy = 9,
    }
}
