using System;
using System.Collections.Generic;

namespace GoldMineFrontier.Core
{
    /// <summary>
    /// Save data for <see cref="IdGenerator"/>: the last issued number per kind.
    /// Fields are public lowercase so Unity's JsonUtility can write them (save-data convention).
    /// (ID 발급기 저장용 데이터)
    /// </summary>
    [Serializable]
    public sealed class IdGeneratorSaveData
    {
        [Serializable]
        public struct Counter
        {
            public EntityKind kind;
            public long lastIssued;
        }

        public List<Counter> counters = new List<Counter>();
    }
}
