using GoldMineFrontier.Core;

namespace GoldMineFrontier.Workers
{
    /// <summary>
    /// A worker was dismissed (STEP 059): sent once, after its jobs were released and it left the roster.
    /// (광부 해고 완료: 작업 해제·명부에서 제거 후 한 번)
    /// </summary>
    public readonly struct WorkerDismissedEvent : IGameEvent
    {
        public WorkerDismissedEvent(GameId workerId, string name, int releasedLinks)
        {
            WorkerId = workerId;
            Name = name;
            ReleasedLinks = releasedLinks;
        }

        /// <summary>The dismissed worker's id (never used again).</summary>
        public GameId WorkerId { get; }

        public string Name { get; }

        /// <summary>How many job or equipment places were let go.</summary>
        public int ReleasedLinks { get; }

        public override string ToString() => "Dismissed " + WorkerId + " " + Name + " (" + ReleasedLinks + " link(s) released)";
    }
}
