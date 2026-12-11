namespace GoldMineFrontier.Vehicles
{
    /// <summary>Result of <see cref="EquipmentPurchase.TryBuy"/> (STEP 070). Anything but Success changed nothing. (장비 구매 결과)</summary>
    public enum BuyResult
    {
        Success = 0,
        UnknownModel = 1,
        LimitReached = 2,
        NoParkingSpot = 3,
        InsufficientFunds = 4,
        PaymentFailed = 5,
        RegisterFailed = 6,
        Busy = 7,
    }
}
