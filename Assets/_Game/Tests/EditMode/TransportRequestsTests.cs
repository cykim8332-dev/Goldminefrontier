using System.Collections.Generic;
using GoldMineFrontier.Core;
using GoldMineFrontier.Economy;
using GoldMineFrontier.Logistics;
using GoldMineFrontier.UI;
using NUnit.Framework;

namespace GoldMineFrontier.Tests.EditMode
{
    /// <summary>
    /// STEP 076: transport requests (developer decisions: ore storage → crusher, made automatically, one truck load each, three priorities
    /// with the oldest first inside a priority, a small list in the crusher window). A request only describes the job — no stock moves.
    /// (운송 요청: 만들기·거부, 처리 순서, 취소, 우선순위, 자동 생성, 저장, 예전 저장 파일의 투입구, 글자)
    /// </summary>
    public class TransportRequestsTests
    {
        private const long Ton = 1_000;
        private const long Load = 10 * Ton;

        private EventBus _bus;
        private Inventory _inventory;
        private TransportRequests _requests;
        private TransportPlanner _planner;
        private GameId _ore;
        private GameId _hopper;
        private GameId _fuel;
        private long _next;
        private int _afterLoad;
        private readonly List<TransportRequestChangedEvent> _events = new List<TransportRequestChangedEvent>();

        [SetUp]
        public void SetUp()
        {
            _next = 0;
            _afterLoad = 0;
            _events.Clear();
            _bus = new EventBus();
            _bus.Subscribe<TransportRequestChangedEvent>(e => _events.Add(e));
            _inventory = new Inventory(_bus, new[]
            {
                new StorageSetup("Ore").Holds(ResourceType.RawOre, 200 * Ton).Holds(ResourceType.CrushedOre, 200 * Ton),
                new StorageSetup("Crusher").Holds(ResourceType.RawOre, 20 * Ton),
                new StorageSetup("Fuel").Holds(ResourceType.Fuel, 2_000_000, 500_000),
            }, () => Next(EntityKind.Storage));
            _ore = _inventory.StorageIds[0];
            _hopper = _inventory.StorageIds[1];
            _fuel = _inventory.StorageIds[2];
            _requests = NewRequests();
            _planner = new TransportPlanner(_requests, _inventory, () => _ore, () => _hopper, () => Load, 3, _bus);
        }

        [TearDown]
        public void TearDown()
        {
            _planner?.Dispose();
        }

        private TransportRequests NewRequests() =>
            new TransportRequests(_bus, _inventory, () => Next(EntityKind.TransportRequest), () => _afterLoad++);

        private GameId Next(EntityKind kind) => new GameId(kind, ++_next);

        private GameId Create(TransportPriority priority = TransportPriority.Normal, long minute = 0)
        {
            Assert.AreEqual(TransportResult.Success, _requests.TryCreate(_ore, _hopper, ResourceType.RawOre, Load, priority, minute, out GameId id));
            return id;
        }

        private void AddOre(long kg) =>
            Assert.AreEqual(InventoryResult.Success, _inventory.TryAdd(Next(EntityKind.Transaction), _ore, ResourceType.RawOre, kg, "test.ore"));

        [Test]
        public void Create_MakesAWaitingRequest_AndRefusesBadOnes()
        {
            GameId id = Create(TransportPriority.Normal, 360);
            Assert.AreEqual(EntityKind.TransportRequest, id.Kind);
            Assert.AreEqual(1, _requests.Count);
            Assert.IsTrue(_requests.TryGet(id, out TransportRequest r));
            Assert.AreEqual(_ore, r.FromStorageId);
            Assert.AreEqual(_hopper, r.ToStorageId);
            Assert.AreEqual(ResourceType.RawOre, r.Resource);
            Assert.AreEqual(Load, r.Amount);
            Assert.AreEqual(TransportPriority.Normal, r.Priority);
            Assert.AreEqual(TransportRequestState.Waiting, r.State);
            Assert.AreEqual(360, r.CreatedMinute);
            Assert.AreEqual(1, _events.Count);
            Assert.AreEqual(TransportChange.Created, _events[0].Change);

            var unknown = new GameId(EntityKind.Storage, 999);
            Assert.AreEqual(TransportResult.UnknownStorage, _requests.TryCreate(unknown, _hopper, ResourceType.RawOre, Load, TransportPriority.Normal, 0, out _));
            Assert.AreEqual(TransportResult.SameStorage, _requests.TryCreate(_ore, _ore, ResourceType.RawOre, Load, TransportPriority.Normal, 0, out _));
            Assert.AreEqual(TransportResult.StorageCannotHold, _requests.TryCreate(_ore, _fuel, ResourceType.RawOre, Load, TransportPriority.Normal, 0, out _));
            Assert.AreEqual(TransportResult.StorageCannotHold, _requests.TryCreate(_ore, _hopper, ResourceType.CrushedOre, Load, TransportPriority.Normal, 0, out _));
            Assert.AreEqual(TransportResult.InvalidAmount, _requests.TryCreate(_ore, _hopper, ResourceType.RawOre, 0, TransportPriority.Normal, 0, out _));
            Assert.AreEqual(TransportResult.InvalidAmount, _requests.TryCreate(_ore, _hopper, ResourceType.RawOre, 21 * Ton, TransportPriority.Normal, 0, out _), "more than the hopper holds");
            Assert.AreEqual(TransportResult.InvalidPriority, _requests.TryCreate(_ore, _hopper, ResourceType.RawOre, Load, (TransportPriority)7, 0, out GameId none));
            Assert.AreEqual(GameId.None, none);
            Assert.AreEqual(1, _requests.Count, "refused requests change nothing");
            Assert.AreEqual(1, _events.Count);

            for (int i = 1; i < TransportRequests.MaxRequests; i++)
            {
                Create();
            }
            Assert.AreEqual(TransportResult.TooManyRequests, _requests.TryCreate(_ore, _hopper, ResourceType.RawOre, Load, TransportPriority.Normal, 0, out _));
            Assert.AreEqual(0, _inventory.GetAmount(_hopper, ResourceType.RawOre), "a request moves nothing");
        }

        [Test]
        public void Order_IsHigherPriorityFirst_ThenTheOldest()
        {
            GameId a = Create(TransportPriority.Normal);
            GameId b = Create(TransportPriority.Low);
            GameId c = Create(TransportPriority.High);
            GameId d = Create(TransportPriority.Normal);
            CollectionAssert.AreEqual(new[] { c, a, d, b }, Ids());
            Assert.AreEqual(c, _requests.Next.Id);

            Assert.AreEqual(TransportResult.Success, _requests.TrySetPriority(d, TransportPriority.High));
            CollectionAssert.AreEqual(new[] { c, d, a, b }, Ids(), "same priority: the older request first");
            Assert.AreEqual(TransportChange.PriorityChanged, _events[_events.Count - 1].Change);
            Assert.AreEqual(TransportResult.UnknownRequest, _requests.TrySetPriority(new GameId(EntityKind.TransportRequest, 999), TransportPriority.High));
            Assert.AreEqual(TransportResult.InvalidPriority, _requests.TrySetPriority(a, (TransportPriority)(-1)));

            Assert.AreEqual(TransportPriority.High, TransportRequests.NextPriority(TransportPriority.Normal));
            Assert.AreEqual(TransportPriority.Low, TransportRequests.NextPriority(TransportPriority.High));
            Assert.AreEqual(TransportPriority.Normal, TransportRequests.NextPriority(TransportPriority.Low));
        }

        [Test]
        public void Cancel_TakesTheRequestOut()
        {
            GameId a = Create();
            GameId b = Create();
            Assert.IsTrue(_requests.TryGet(a, out TransportRequest request));
            Assert.AreEqual(TransportResult.Success, _requests.TryCancel(a));
            Assert.AreEqual(TransportRequestState.Cancelled, request.State);
            CollectionAssert.AreEqual(new[] { b }, Ids());
            Assert.AreEqual(TransportChange.Cancelled, _events[_events.Count - 1].Change);
            Assert.AreEqual(TransportResult.UnknownRequest, _requests.TryCancel(a), "already cancelled");
            Assert.AreEqual(1, _requests.Count);
        }

        [Test]
        public void Planner_MakesOneTruckLoad_WhenThereIsOreAndRoom_UpToThree()
        {
            Assert.AreEqual(GameId.None, _planner.PassMinute(1), "no ore in the ore storage");
            AddOre(25 * Ton);
            GameId first = _planner.PassMinute(2);
            Assert.IsTrue(first.IsValid);
            Assert.IsTrue(_requests.TryGet(first, out TransportRequest r));
            Assert.AreEqual(Load, r.Amount, "one truck load");
            Assert.AreEqual(TransportPriority.Normal, r.Priority);
            Assert.AreEqual(2, r.CreatedMinute);
            Assert.IsTrue(_planner.PassMinute(3).IsValid);
            Assert.AreEqual(GameId.None, _planner.PassMinute(4), "the 20 t hopper is spoken for (and only 5 t of ore left)");
            Assert.AreEqual(2, _requests.Count);
            Assert.AreEqual(25 * Ton, _inventory.GetAmount(_ore, ResourceType.RawOre), "requests move nothing");

            // A bigger hopper: the planner stops at three waiting requests.
            var big = new Inventory(_bus, new[]
            {
                new StorageSetup("Ore").Holds(ResourceType.RawOre, 200 * Ton),
                new StorageSetup("Crusher").Holds(ResourceType.RawOre, 100 * Ton),
            }, () => Next(EntityKind.Storage));
            GameId ore = big.StorageIds[0];
            GameId hopper = big.StorageIds[1];
            big.TryAdd(Next(EntityKind.Transaction), ore, ResourceType.RawOre, 100 * Ton, "test.ore");
            var requests = new TransportRequests(null, big, () => Next(EntityKind.TransportRequest));
            var planner = new TransportPlanner(requests, big, () => ore, () => hopper, () => Load, 3, null);
            for (int m = 0; m < 10; m++)
            {
                planner.PassMinute(m);
            }
            Assert.AreEqual(3, requests.Count);

            requests.TryCancel(requests.Requests[0].Id);
            Assert.IsTrue(planner.PassMinute(11).IsValid, "a cancelled request is made again while Auto is on");
            requests.TryCancel(requests.Requests[0].Id);
            requests.SetAutoEnabled(false);
            Assert.AreEqual(GameId.None, planner.PassMinute(12), "Auto off");
            Assert.AreEqual(2, requests.Count);
        }

        [Test]
        public void Planner_RunsOnGameMinutes_AndAutoSwitchIsAnnounced()
        {
            AddOre(50 * Ton);
            _bus.Publish(new GameMinutePassedEvent(100));
            Assert.AreEqual(1, _requests.Count);
            _requests.SetAutoEnabled(false);
            Assert.IsFalse(_requests.IsAutoEnabled);
            Assert.AreEqual(TransportChange.AutoChanged, _events[_events.Count - 1].Change);
            _bus.Publish(new GameMinutePassedEvent(101));
            Assert.AreEqual(1, _requests.Count);
            _planner.Dispose();
            _requests.SetAutoEnabled(true);
            _bus.Publish(new GameMinutePassedEvent(102));
            Assert.AreEqual(1, _requests.Count, "disposed planner no longer listens");
        }

        [Test]
        public void Save_KeepsRequestsOrderAndAutoSwitch()
        {
            GameId a = Create(TransportPriority.Low, 10);
            GameId b = Create(TransportPriority.High, 20);
            GameId c = Create(TransportPriority.Normal, 30);
            _requests.TryCancel(c);
            _requests.SetAutoEnabled(false);
            string json = _requests.CaptureJson();

            TransportRequests loaded = NewRequests();
            Assert.IsTrue(loaded.TryValidateJson(json, 1, out string error), error);
            loaded.RestoreJson(json, 1);
            Assert.AreEqual(1, _afterLoad, "the hopper check runs after loading");
            Assert.IsFalse(loaded.IsAutoEnabled);
            CollectionAssert.AreEqual(new[] { b, a }, IdsOf(loaded));
            Assert.IsTrue(loaded.TryGet(a, out TransportRequest ra));
            Assert.AreEqual(10, ra.CreatedMinute);
            Assert.AreEqual(TransportPriority.Low, ra.Priority);

            // New requests after loading still come after the saved ones.
            Assert.AreEqual(TransportResult.Success, loaded.TryCreate(_ore, _hopper, ResourceType.RawOre, Load, TransportPriority.Low, 40, out GameId d));
            CollectionAssert.AreEqual(new[] { b, a, d }, IdsOf(loaded));

            Assert.IsFalse(loaded.TryValidateJson(json, 2, out _), "unknown version");
            Assert.IsFalse(loaded.TryValidateJson("", 1, out _));
            Assert.IsFalse(loaded.TryValidateJson(json.Replace("\"priority\":2", "\"priority\":9"), 1, out _), "bad priority");
            Assert.IsFalse(loaded.TryValidateJson(json.Replace("\"id\":" + a.Value, "\"id\":" + b.Value), 1, out _), "id used twice");
            Assert.IsFalse(loaded.TryValidateJson(json.Replace("\"amount\":10000", "\"amount\":0"), 1, out _), "no amount");

            loaded.ResetToNewGame();
            Assert.AreEqual(0, loaded.Count);
            Assert.IsTrue(loaded.IsAutoEnabled, "new game: Auto on");
            Assert.AreEqual(2, _afterLoad);
        }

        [Test]
        public void Load_DropsRequestsWhoseStoragesAreGone()
        {
            Create();
            string json = _requests.CaptureJson();
            var other = new Inventory(_bus, new[] { new StorageSetup("Ore").Holds(ResourceType.RawOre, 200 * Ton) }, () => Next(EntityKind.Storage));
            var loaded = new TransportRequests(_bus, other, () => Next(EntityKind.TransportRequest));
            Assert.IsTrue(loaded.TryValidateJson(json, 1, out string error), error);
            loaded.RestoreJson(json, 1);
            Assert.AreEqual(0, loaded.Count);
        }

        [Test]
        public void Storages_FindTheRoute_AndAnOldSaveGetsTheHopper()
        {
            var inventory = new Inventory(_bus, new[]
            {
                new StorageSetup("Vault").Holds(ResourceType.Gold, 5_000_000),
                new StorageSetup("Ore").Holds(ResourceType.RawOre, 200 * Ton).Holds(ResourceType.CrushedOre, 200 * Ton),
            }, () => Next(EntityKind.Storage));
            GameId ore = inventory.StorageIds[1];
            Assert.AreEqual(GameId.None, TransportStorages.FindHopper(inventory, "Crusher"), "a save from before STEP 076");
            GameId bed = GameId.None;
            inventory.TryCreateStorage(new StorageSetup("Truck").Holds(ResourceType.RawOre, 10 * Ton), out bed);

            var setup = new StorageSetup("Crusher").Holds(ResourceType.RawOre, 20 * Ton, 5 * Ton);
            GameId hopper = TransportStorages.EnsureHopper(inventory, setup);
            Assert.IsTrue(hopper.IsValid);
            Assert.AreEqual(20 * Ton, inventory.GetCapacity(hopper, ResourceType.RawOre));
            Assert.AreEqual(0, inventory.GetAmount(hopper, ResourceType.RawOre), "added empty");
            Assert.AreEqual(hopper, TransportStorages.EnsureHopper(inventory, setup), "only once");
            Assert.AreEqual(4, inventory.StorageCount);
            Assert.AreEqual(hopper, TransportStorages.FindHopper(inventory, "Crusher"));
            Assert.AreEqual(ore, TransportStorages.FindOreSource(inventory, hopper, id => id == bed));
            Assert.AreEqual(GameId.None, TransportStorages.FindHopper(inventory, ""));
        }

        [Test]
        public void CrusherTexts()
        {
            Assert.AreEqual("Hopper 0.00 / 20.00 t", CrusherFormat.HopperText(0, 20 * Ton));
            Assert.AreEqual("Hopper 12.50 / 20.00 t", CrusherFormat.HopperText(12_500, 20 * Ton));
            Assert.AreEqual("Auto requests: On", CrusherFormat.AutoText(true));
            Assert.AreEqual("Auto requests: Off", CrusherFormat.AutoText(false));
            Assert.AreEqual("Transport requests (2)", CrusherFormat.RequestsTitle(2));
            Assert.AreEqual("No transport requests", CrusherFormat.RequestsTitle(0));
            Assert.AreEqual("High", CrusherFormat.PriorityText(TransportPriority.High));
            Assert.AreEqual("Normal", CrusherFormat.PriorityText(TransportPriority.Normal));
            Assert.AreEqual("Low", CrusherFormat.PriorityText(TransportPriority.Low));
            Create();
            Assert.AreEqual("Raw ore 10.00 t · Ore Storage to Crusher", CrusherFormat.RequestText(_requests.Requests[0], _ore, _hopper));
            Assert.AreEqual("", CrusherFormat.RequestText(null, _ore, _hopper));
        }

        private List<GameId> Ids() => IdsOf(_requests);

        private static List<GameId> IdsOf(TransportRequests requests)
        {
            var ids = new List<GameId>();
            foreach (TransportRequest r in requests.Requests)
            {
                ids.Add(r.Id);
            }
            return ids;
        }
    }
}
