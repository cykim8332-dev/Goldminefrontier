using System;

namespace GoldMineFrontier.Save
{
    /// <summary>
    /// One system's saved state: its SaveKey, the section layout version, and its JSON text.
    /// (시스템 하나의 저장 구역)
    /// </summary>
    [Serializable]
    public sealed class SaveSectionData
    {
        public string key;
        public int version;
        public string json;
    }
}
