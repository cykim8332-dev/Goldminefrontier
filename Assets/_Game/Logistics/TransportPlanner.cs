using System;
using GoldMineFrontier.Core;
using GoldMineFrontier.Economy;

namespace GoldMineFrontier.Logistics
{
    /// <summary>
    /// Makes transport requests by itself (STEP 076, developer decision: automatic, one truck load each). Every game minute, while
    /// automatic requests are on, it makes at most one request from the ore storage to the crusher hopper when, counting the requests
    /// already waiting, the hopper still has room for a load and the ore storage still has a load of raw ore — up to
    /// <see cref="MaxWaiting"/> waiting requests on that route.
    /// (자동 운송 요청: 게임 1분마다, 쇄석기 빈 공간과 광석 저장소 광석이 트럭 한 대 분량 이상 남으면 요청 하나 — 최대 3개)
    /// </summary>
    public sealed class TransportPlanner : IDisposable
    {
        private readonly TransportRequests _requests;
        private readonly Inventory _inventory;
        private readonly Func<GameId> _source;
        private readonly Func<GameId> _destination;
        private readonly Func<long> _loadAmount;
        private readonly EventBus _events;

        public TransportPlanner(TransportRequests requests, Inventory inventory, Func<GameId> source, Func<GameId> destination,
            Func<long> loadAmount, int maxWaiting, EventBus events)
        {
            _requests = requests ?? throw new ArgumentNullException(nameof(requests));
            _inventory = inventory ?? throw new ArgumentNullException(nameof(inventory));
            _source = source ?? throw new ArgumentNullException(nameof(source));
            _destination = destination ?? throw new ArgumentNullException(nameof(destination));
            _loadAmount = loadAmount ?? throw new ArgumentNullException(nameof(loadAmount));
            MaxWaiting = Math.Max(0, maxWaiting);
            _events = events;
            _events?.Subscribe<GameMinutePassedEvent>(OnMinutePassed);
        }

        /// <summary>Most waiting requests the planner keeps on its route.</summary>
        public int MaxWaiting { get; }

        /// <summary>Raw ore one request asks for (one truck load), kg.</summary>
        public long LoadAmount => _loadAmount();

        public GameId SourceStorageId => _source();

        public GameId DestinationStorageId => _destination();

        public void Dispose()
        {
            _events?.Unsubscribe<GameMinutePassedEvent>(OnMinutePassed);
        }

        private void OnMinutePassed(GameMinutePassedEvent e) => PassMinute(e.TotalMinutes);

        /// <summary>One game minute (public for tests). Returns the request made, or None.</summary>
        public GameId PassMinute(long minute)
        {
            if (!_requests.IsAutoEnabled)
            {
                return GameId.None;
            }
            GameId from = _source();
            GameId to = _destination();
            long load = _loadAmount();
            const ResourceType type = ResourceType.RawOre;
            if (load <= 0 || !_inventory.Holds(from, type) || !_inventory.Holds(to, type) || from == to)
            {
                return GameId.None;
            }
            if (_requests.CountBetween(from, to) >= MaxWaiting)
            {
                return GameId.None;
            }
            long room = _inventory.GetFreeSpace(to, type) - _requests.WaitingAmountTo(to, type);
            long ore = _inventory.GetAmount(from, type) - _requests.WaitingAmountFrom(from, type);
            if (room < load || ore < load)
            {
                return GameId.None;
            }
            _requests.TryCreate(from, to, type, load, TransportPriority.Normal, minute, out GameId id);
            return id;
        }
    }
}
