namespace GoldMineFrontier.Save
{
    /// <summary>How writing the save file went (STEP 108). Anything but Success leaves the last good file as it was. (저장 결과)</summary>
    public enum SaveWriteResult
    {
        Success = 0,
        NoData = 1,        // nothing to save (the game could not make the save text)
        WriteFailed = 2,   // the new text could not be written to the temporary file
        VerifyFailed = 3,  // the temporary file does not read back as the same good save
        ReplaceFailed = 4, // the temporary file could not take the place of the save file
        Busy = 5,          // a save is going on already
    }
}
