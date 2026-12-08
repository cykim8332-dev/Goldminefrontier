using GoldMineFrontier.Core;

namespace GoldMineFrontier.Workers
{
    /// <summary>
    /// A worker changed. Published only by <see cref="WorkerRoster"/> (STEP 052) after the change is final.
    /// (광부 변경 알림: 누가, 무슨 일, 지금 경험치·피로도)
    /// </summary>
    public readonly struct WorkerChangedEvent : IGameEvent
    {
        public WorkerChangedEvent(GameId workerId, WorkerChange change, long experience, int fatigue)
        {
            WorkerId = workerId;
            Change = change;
            Experience = experience;
            Fatigue = fatigue;
        }

        /// <summary>The worker that changed (EntityKind.Worker).</summary>
        public GameId WorkerId { get; }

        public WorkerChange Change { get; }

        /// <summary>Experience after the change.</summary>
        public long Experience { get; }

        /// <summary>Fatigue after the change.</summary>
        public int Fatigue { get; }

        public override string ToString() => "Worker " + WorkerId + " " + Change + " (XP " + Experience + ", fatigue " + Fatigue + ")";
    }
}
