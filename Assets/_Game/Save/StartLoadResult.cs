namespace GoldMineFrontier.Save
{
    /// <summary>What happened to the save when the app started (STEP 109). (앱 시작 때 불러오기 결과)</summary>
    public enum StartLoadResult
    {
        NotYet = 0,
        Skipped = 1,     // loading on start is off (tests)
        NoSave = 2,      // no save yet: a new game
        Loaded = 3,      // the save file was loaded
        FromBackup = 4,  // the save file was broken, the backup was loaded
        Failed = 5,      // both were broken: a new game, the broken files kept aside
    }
}
