using GoldMineFrontier.Core;

namespace GoldMineFrontier.Workers
{
    /// <summary>
    /// Something outside the roster that can point at a worker by id: a vein place (now), an equipment driver seat (STEP 072).
    /// Dismissing a worker asks every link holder to let go first, so no job or reference is left behind (STEP 059).
    /// (광부 ID를 들고 있는 곳: 광맥 자리, 나중에 장비 운전석. 해고 전에 모두 풀어 줌)
    /// </summary>
    public interface IWorkerLinks
    {
        /// <summary>Short name for logs, e.g. "veins".</summary>
        string LinkName { get; }

        /// <summary>How many places still point at this worker (0 = none).</summary>
        int CountLinks(GameId workerId);

        /// <summary>Lets go of every place pointing at this worker. Returns how many were released.</summary>
        int ReleaseLinks(GameId workerId);

        /// <summary>What the worker is doing here for the detail view, e.g. "Mining Test Vein A", or null when nothing.</summary>
        string DescribeJob(GameId workerId);
    }
}
