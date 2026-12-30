using System;

namespace GoldMineFrontier.UI
{
    /// <summary>The tutorial's part of the save file (STEP 126-A): the steps done, one bit each, and whether the player closed it. (튜토리얼 저장 내용)</summary>
    [Serializable]
    public sealed class TutorialSaveData
    {
        public int done;
        public bool closed;
    }
}
