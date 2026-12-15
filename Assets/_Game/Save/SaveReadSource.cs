namespace GoldMineFrontier.Save
{
    /// <summary>Which file a save was read from (STEP 108). (어느 파일에서 읽었나: 저장 파일 / 직전 백업)</summary>
    public enum SaveReadSource
    {
        None = 0,
        Main = 1,
        Backup = 2,
    }
}
