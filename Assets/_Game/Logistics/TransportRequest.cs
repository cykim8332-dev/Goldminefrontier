using GoldMineFrontier.Core;

namespace GoldMineFrontier.Logistics
{
    /// <summary>
    /// One transport request (STEP 076): move <see cref="Amount"/> of <see cref="Resource"/> from one storage to another.
    /// Only <see cref="TransportRequests"/> makes and changes requests; everyone else reads them.
    /// (운송 요청 하나: 출발·도착 저장소, 자원, 수량, 우선순위, 상태, 만든 시각)
    /// </summary>
    public sealed class TransportRequest
    {
        internal TransportRequest(GameId id, GameId fromStorageId, GameId toStorageId, ResourceType resource, long amount,
            TransportPriority priority, long createdMinute, long order)
        {
            Id = id;
            FromStorageId = fromStorageId;
            ToStorageId = toStorageId;
            Resource = resource;
            Amount = amount;
            Priority = priority;
            CreatedMinute = createdMinute;
            Order = order;
            State = TransportRequestState.Waiting;
        }

        /// <summary>Request id (EntityKind.TransportRequest).</summary>
        public GameId Id { get; }

        public GameId FromStorageId { get; }

        public GameId ToStorageId { get; }

        public ResourceType Resource { get; }

        /// <summary>Amount to move in base units (kg of ore).</summary>
        public long Amount { get; }

        public TransportPriority Priority { get; internal set; }

        public TransportRequestState State { get; internal set; }

        /// <summary>STEP 080: the truck carrying it while <see cref="TransportRequestState.InProgress"/>, otherwise None.</summary>
        public GameId TruckId { get; internal set; }

        /// <summary>Game minute the request was made.</summary>
        public long CreatedMinute { get; }

        /// <summary>Creation number: inside one priority the lower number is served first.</summary>
        public long Order { get; }

        public override string ToString() =>
            "Transport " + Id + (TruckId.IsValid ? " by " + TruckId : "") + " " + Resource + " " + Amount + " " + FromStorageId + " -> " + ToStorageId + " (" + Priority + ", " + State + ")";
    }
}
