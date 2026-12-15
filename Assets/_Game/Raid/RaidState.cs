namespace GoldMineFrontier.Raid
{
    /// <summary>
    /// Where the raid of the day is (STEP 106): none, planned for later today, warning shown (an hour before), thieves coming in,
    /// thieves in the mine. (습격 진행 상태: 없음·예정·경고·등장 중·진행 중)
    /// </summary>
    public enum RaidState
    {
        Idle = 0,
        Planned = 1,
        Warning = 2,
        Arriving = 3,
        Active = 4,
    }
}
