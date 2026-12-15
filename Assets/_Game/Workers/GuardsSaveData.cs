using System;

namespace GoldMineFrontier.Workers
{
    /// <summary>
    /// The guards section of the save file (STEP 107, "workers.guards"): the hired guards, the last day whose wages were handled
    /// and the order in force (a spot for Move / Defend vault). (경비원 저장 구역: 명단·급여일·명령)
    /// </summary>
    [Serializable]
    public sealed class GuardsSaveData
    {
        public int paidThroughDay;
        public int command;
        public float commandX;
        public float commandY;
        public float commandZ;
        public GuardSaveData[] guards = new GuardSaveData[0];
    }
}
