namespace GoldMineFrontier.Raid
{
    /// <summary>Why the vault door could or could not be repaired (STEP 106). (창고 문 수리 결과)</summary>
    public enum VaultRepairResult
    {
        Success = 0,
        NotBroken = 1,
        NotEnoughMoney = 2,
        NoEconomy = 3,
    }
}
