using GoldMineFrontier.Core;

namespace GoldMineFrontier.Logistics
{
    /// <summary>
    /// A transport request was made, cancelled or got a new priority, or automatic requests were switched (STEP 076).
    /// Published only by <see cref="TransportRequests"/> after the change. (운송 요청 변경 알림)
    /// </summary>
    public readonly struct TransportRequestChangedEvent : IGameEvent
    {
        public TransportRequestChangedEvent(GameId requestId, TransportChange change)
        {
            RequestId = requestId;
            Change = change;
        }

        /// <summary>The request (None for <see cref="TransportChange.AutoChanged"/>).</summary>
        public GameId RequestId { get; }

        public TransportChange Change { get; }

        public override string ToString() => "Transport request " + RequestId + " " + Change;
    }
}
