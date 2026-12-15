namespace GoldMineFrontier.Workers
{
    /// <summary>Outcome of hiring or firing a guard (STEP 100). (경비원 고용·해고 결과)</summary>
    public enum GuardResult
    {
        Success = 0,
        Busy = 1,            // another hire or fire is still running
        Full = 2,            // all guard places are taken
        NotEnoughMoney = 3,
        PaymentFailed = 4,
        NotFound = 5,        // no such guard
        AddFailed = 6,       // the combat character could not be made (money paid back)
    }
}
