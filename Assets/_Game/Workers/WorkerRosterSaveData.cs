using System;
using System.Collections.Generic;

namespace GoldMineFrontier.Workers
{
    /// <summary>Saved worker roster (section "workers.roster"): workers in the order they were added. (광부 명부 저장 데이터)</summary>
    [Serializable]
    public sealed class WorkerRosterSaveData
    {
        public List<WorkerSaveData> workers = new List<WorkerSaveData>();
    }
}
