using System;
using System.Collections.Generic;

namespace GoldMineFrontier.Save
{
    /// <summary>
    /// The whole save file. Each system's state is stored as its own JSON text in a section,
    /// so systems can change their layout independently (per-section versions).
    /// Public lowercase fields: save-data convention for Unity JsonUtility (DEVELOPMENT_RULES 2.1).
    /// (저장 파일 전체: 양식 버전, 게임 버전, 저장 시각, 시스템별 구역 목록)
    /// </summary>
    [Serializable]
    public sealed class SaveFileData
    {
        /// <summary>Layout version of this outer file structure (not of the sections).</summary>
        public int formatVersion;

        /// <summary>Application.version of the game that wrote the file (for diagnosis).</summary>
        public string gameVersion;

        /// <summary>UTC time of saving, ISO 8601 text.</summary>
        public string savedAtUtc;

        public List<SaveSectionData> sections = new List<SaveSectionData>();
    }
}
