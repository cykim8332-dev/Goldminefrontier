using System.Collections.Generic;
using GoldMineFrontier.Core;
using GoldMineFrontier.Data;
using GoldMineFrontier.Economy;
using GoldMineFrontier.Logistics;
using GoldMineFrontier.UI;
using GoldMineFrontier.Vehicles;
using GoldMineFrontier.Workers;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace GoldMineFrontier.Tests.EditMode
{
    /// <summary>
    /// STEP 080: the auto haul state machine (developer decisions: an Auto haul switch per truck, waiting at its parking spot with nothing
    /// to do, a request cancelled before loading ends the trip but one cancelled after loading is still delivered, broken / out of fuel /
    /// operator out gives the request back to the list). The scene is replaced by moving the route progress by hand.
    /// (자동 운송: 요청 맡기·완료·되돌리기, 켜기/끄기와 저장, 허용 상태 변화, 한 바퀴 전체, 취소·고장·하차, 무작위 반복, 글자)
    /// </summary>
    public class TruckHaulingTests
    {
        private const string EquipmentFolder = "Assets/_Game/Data/Configs/Equipment/";
        private const long Ton = 1_000;
        private const int LoadPoint = 1;
        private const int UnloadPoint = 2;
        private const int RoutePoints = 4;

        private long _next;
        private EventBus _bus;
        private Inventory _inventory;
        private EquipmentFleet _fleet;
        private TransportRequests _requests;
        private TruckHauls _hauls;
        private TruckDrives _drives;
        private TruckHauling _hauling;
        private HashSet<GameId> _driven;
        private GameId _ore;
        private GameId _hopper;
        private GameId _truckA;
        private GameId _truckB;
        private GameId _excavator;

        // Route points: 0 exit, 1 loading spot, 2 unloading spot, 3 back (like the scene's test route).
        private sealed class FakeGate : IRouteSpotGate
        {
            public string SpotName(int pointIndex) => pointIndex == LoadPoint ? "Loading spot" : pointIndex == UnloadPoint ? "Unloading spot" : null;

            public SpotAccess TryEnter(GameId truckId, int pointIndex, out Vector3 waitAt, out int place)
            {
                waitAt = default;
                place = 0;
                return SpotName(pointIndex) != null ? SpotAccess.Granted : SpotAccess.NoSpot;
            }

            public void Leave(GameId truckId)
            {
            }

            public void Clear()
            {
            }

            public bool IsLoadingSpot(int pointIndex) => pointIndex == LoadPoint;

            public bool IsUnloadingSpot(int pointIndex) => pointIndex == UnloadPoint;

            public SpotWork WorkMinute(GameId truckId, int pointIndex) => SpotWork.Finished;
        }

        [SetUp]
        public void SetUp()
        {
            _next = 0;
            var errors = new List<string>();
            EquipmentModels models = EquipmentModels.TryCreate(new[]
            {
                AssetDatabase.LoadAssetAtPath<EquipmentDefinition>(EquipmentFolder + "Equipment_ExcavatorBasic.asset"),
                AssetDatabase.LoadAssetAtPath<EquipmentDefinition>(EquipmentFolder + "Equipment_DumpTruckBasic.asset"),
            }, errors);
            Assert.IsNotNull(models, string.Join(" ", errors));
            _bus = new EventBus();
            _inventory = new Inventory(_bus, new[]
            {
                new StorageSetup("Ore storage").Holds(ResourceType.RawOre, 200 * Ton),
                new StorageSetup("Hopper").Holds(ResourceType.RawOre, 20 * Ton),
            }, () => Next(EntityKind.Storage));
            _ore = _inventory.StorageIds[0];
            _hopper = _inventory.StorageIds[1];
            _fleet = new EquipmentFleet(_bus, models, _inventory, () => Next(EntityKind.Equipment));
            Assert.AreEqual(EquipmentResult.Success, _fleet.TryAdd("equipment.dump_truck_basic", 4f, 9f, 0f, out _truckA));
            Assert.AreEqual(EquipmentResult.Success, _fleet.TryAdd("equipment.dump_truck_basic", 8.5f, 9f, 0f, out _truckB));
            Assert.AreEqual(EquipmentResult.Success, _fleet.TryAdd("equipment.excavator_basic", 13f, 9f, 0f, out _excavator));
            _requests = new TransportRequests(_bus, _inventory, () => Next(EntityKind.TransportRequest));
            _hauls = new TruckHauls(_requests, IsTruck);
            var gate = new FakeGate();
            _drives = new TruckDrives(_fleet) { RoutePointCount = () => RoutePoints, SpotGateSource = () => gate };
            _driven = new HashSet<GameId> { _truckA, _truckB };
            _hauling = new TruckHauling(_fleet, _drives, id => _driven.Contains(id)) { DispatchSource = () => _hauls };
        }

        private GameId Next(EntityKind kind) => new GameId(kind, ++_next);

        private bool IsTruck(GameId id) => _fleet.TryGet(id, out EquipmentState e) && e.Model != null && e.Model.Category == EquipmentCategory.DumpTruck;

        private GameId NewRequest(TransportPriority priority = TransportPriority.Normal)
        {
            Assert.AreEqual(TransportResult.Success,
                _requests.TryCreate(_ore, _hopper, ResourceType.RawOre, 10 * Ton, priority, 0, out GameId id));
            return id;
        }

        private GameId TankOf(GameId truck)
        {
            Assert.IsTrue(_fleet.TryGet(truck, out EquipmentState e));
            return e.TankStorageId;
        }

        private void PutOre(GameId truck, long kilograms)
        {
            Assert.IsTrue(OreBatch.TryCreate(Next(EntityKind.OreBatch), kilograms, kilograms * 5, new GameId(EntityKind.OreVein, 1), out OreBatch batch));
            Assert.AreEqual(InventoryResult.Success,
                _inventory.TryAddOre(Next(EntityKind.Transaction), TankOf(truck), ResourceType.RawOre, batch, "test load"));
        }

        private void EmptyTruck(GameId truck)
        {
            long load = _fleet.LoadKilograms(truck);
            if (load > 0)
            {
                // Into the hopper, or back into the ore storage once the hopper is full (the random test unloads many times).
                GameId to = _inventory.GetFreeSpace(_hopper, ResourceType.RawOre) >= load ? _hopper : _ore;
                Assert.AreEqual(InventoryResult.Success,
                    _inventory.TryTransfer(Next(EntityKind.Transaction), TankOf(truck), to, ResourceType.RawOre, load, "test unload"));
            }
        }

        private RouteProgress Progress(GameId truck)
        {
            Assert.IsTrue(_drives.TryGetProgress(truck, out RouteProgress p), truck + " is on a drive");
            return p;
        }

        // Moves the drive to point index (what the scene would do driving the route).
        private void DriveTo(GameId truck, int index)
        {
            _drives.ClearSpotStatus(truck);
            RouteProgress p = Progress(truck);
            while (p.Index < index && !p.IsFinished)
            {
                p.Advance();
            }
        }

        [Test]
        public void Requests_TakeReleaseComplete_OneTruckPerRequest()
        {
            GameId first = NewRequest();
            GameId second = NewRequest();
            Assert.AreEqual(first, _requests.Next.Id);
            Assert.AreEqual(TransportResult.Success, _requests.TryTake(first, _truckA));
            Assert.IsTrue(_requests.TryGet(first, out TransportRequest r));
            Assert.AreEqual(TransportRequestState.InProgress, r.State);
            Assert.AreEqual(_truckA, r.TruckId);
            Assert.AreEqual(second, _requests.Next.Id, "a taken request is skipped");
            Assert.AreEqual(r, _requests.TakenBy(_truckA));
            Assert.AreEqual(TransportResult.UnknownRequest, _requests.TryTake(first, _truckB), "one truck per request");
            Assert.AreEqual(TransportResult.Failed, _requests.TryTake(second, _truckA), "one request per truck");
            Assert.AreEqual(2, _requests.Count, "taken requests stay in the list");

            Assert.AreEqual(TransportResult.Success, _requests.TryRelease(first));
            Assert.AreEqual(TransportRequestState.Waiting, r.State);
            Assert.IsFalse(r.TruckId.IsValid);
            Assert.AreEqual(first, _requests.Next.Id, "given back: first in line again");
            Assert.AreEqual(TransportResult.UnknownRequest, _requests.TryRelease(first), "only a taken request can be given back");
            Assert.AreEqual(TransportResult.UnknownRequest, _requests.TryComplete(first), "only a taken request can be delivered");

            Assert.AreEqual(TransportResult.Success, _requests.TryTake(first, _truckA));
            Assert.AreEqual(TransportResult.Success, _requests.TryComplete(first));
            Assert.AreEqual(TransportRequestState.Completed, r.State);
            Assert.AreEqual(1, _requests.Count);
            Assert.IsNull(_requests.TakenBy(_truckA));

            // A taken request saves as waiting (after loading every truck is parked).
            Assert.AreEqual(TransportResult.Success, _requests.TryTake(second, _truckB));
            string json = _requests.CaptureJson();
            var loaded = new TransportRequests(_bus, _inventory, () => Next(EntityKind.TransportRequest));
            loaded.RestoreJson(json, 1);
            Assert.AreEqual(TransportRequestState.Waiting, loaded.Next.State);
            Assert.AreEqual(second, loaded.Next.Id);
        }

        [Test]
        public void Hauls_AutoSwitch_OnlyTrucks_Jobs_AndSaving()
        {
            Assert.IsFalse(_hauls.IsAutoHaul(_truckA));
            Assert.IsTrue(_hauls.SetAutoHaul(_truckA, true));
            Assert.IsTrue(_hauls.IsAutoHaul(_truckA));
            Assert.IsFalse(_hauls.SetAutoHaul(_excavator, true), "an excavator does not haul");
            Assert.IsFalse(_hauls.SetAutoHaul(new GameId(EntityKind.Equipment, 999), true));
            Assert.IsFalse(_hauls.TryTakeJob(_truckA), "no request yet");

            GameId request = NewRequest();
            Assert.IsTrue(_hauls.TryTakeJob(_truckA));
            Assert.AreEqual(request, _hauls.JobOf(_truckA));
            Assert.IsFalse(_hauls.TryTakeJob(_truckA), "one job at a time");
            Assert.IsFalse(_hauls.TryTakeJob(_truckB), "the only request is taken");
            Assert.IsFalse(_hauls.IsJobCancelled(_truckA));
            Assert.AreEqual(TransportResult.Success, _requests.TryCancel(request));
            Assert.IsTrue(_hauls.IsJobCancelled(_truckA), "the truck notices the cancel");
            _hauls.CompleteJob(_truckA);
            Assert.IsFalse(_hauls.HasJob(_truckA), "a cancelled job is just forgotten");

            GameId again = NewRequest();
            Assert.IsTrue(_hauls.TryTakeJob(_truckB));
            _hauls.ReleaseJob(_truckB);
            Assert.IsTrue(_requests.TryGet(again, out TransportRequest r) && r.State == TransportRequestState.Waiting, "given back");
            Assert.IsTrue(_hauls.TryTakeJob(_truckB));
            _hauls.CompleteJob(_truckB);
            Assert.AreEqual(0, _requests.Count, "delivered");

            // Only the switches are saved.
            _hauls.SetAutoHaul(_truckB, true);
            _hauls.SetAutoHaul(_truckA, false);
            string json = _hauls.CaptureJson();
            var loaded = new TruckHauls(_requests, IsTruck);
            Assert.IsTrue(loaded.TryValidateJson(json, 1, out string error), error);
            loaded.RestoreJson(json, 1);
            Assert.IsTrue(loaded.IsAutoHaul(_truckB));
            Assert.IsFalse(loaded.IsAutoHaul(_truckA));
            Assert.IsFalse(loaded.TryValidateJson(json, 2, out _), "unknown version");
            Assert.IsFalse(loaded.TryValidateJson("{\"autoTrucks\":[3,3]}", 1, out _), "same truck twice");
            Assert.IsFalse(loaded.TryValidateJson("{\"autoTrucks\":[0]}", 1, out _), "invalid id");
            Assert.IsFalse(loaded.TryValidateJson("", 1, out _));
            loaded.ResetToNewGame();
            Assert.IsFalse(loaded.IsAutoHaul(_truckB), "new game: every switch off");
        }

        [Test]
        public void StateMachine_AllowsTheTripInOrder_AndCancelOnlyBeforeLoading()
        {
            Assert.IsTrue(TruckHauling.IsAllowed(HaulState.WaitingForWork, HaulState.ToLoading));
            Assert.IsTrue(TruckHauling.IsAllowed(HaulState.ToLoading, HaulState.Loading));
            Assert.IsTrue(TruckHauling.IsAllowed(HaulState.Loading, HaulState.ToUnloading));
            Assert.IsTrue(TruckHauling.IsAllowed(HaulState.ToUnloading, HaulState.Unloading));
            Assert.IsTrue(TruckHauling.IsAllowed(HaulState.Unloading, HaulState.Returning));
            Assert.IsTrue(TruckHauling.IsAllowed(HaulState.Returning, HaulState.WaitingForWork));
            Assert.IsTrue(TruckHauling.IsAllowed(HaulState.Returning, HaulState.ToLoading), "the next trip");
            Assert.IsTrue(TruckHauling.IsAllowed(HaulState.ToLoading, HaulState.Cancelled));
            Assert.IsTrue(TruckHauling.IsAllowed(HaulState.Loading, HaulState.Cancelled));
            Assert.IsTrue(TruckHauling.IsAllowed(HaulState.Unloading, HaulState.Broken), "a breakdown anywhere");
            Assert.IsTrue(TruckHauling.IsAllowed(HaulState.Broken, HaulState.ToUnloading), "repaired with ore aboard");
            Assert.IsFalse(TruckHauling.IsAllowed(HaulState.ToUnloading, HaulState.Cancelled), "loaded: it still delivers");
            Assert.IsFalse(TruckHauling.IsAllowed(HaulState.Unloading, HaulState.Cancelled));
            Assert.IsFalse(TruckHauling.IsAllowed(HaulState.WaitingForWork, HaulState.Loading), "it drives there first");
            Assert.IsFalse(TruckHauling.IsAllowed(HaulState.Unloading, HaulState.Loading), "no going back on the route");
            Assert.IsFalse(TruckHauling.IsAllowed(HaulState.Off, HaulState.Unloading));
        }

        [Test]
        public void FullTrip_TakesTheRequest_LoadsUnloadsReturns_AndRepeats()
        {
            GameId request = NewRequest();
            _hauling.Step();
            Assert.AreEqual(HaulState.Off, _hauling.StateOf(_truckA), "switch off: nothing happens");
            Assert.IsFalse(_drives.IsDriving(_truckA));

            Assert.IsTrue(_hauling.TrySetAuto(_truckA, true));
            Assert.IsFalse(_hauling.TrySetAuto(_excavator, true));
            _hauling.Step();
            Assert.AreEqual(HaulState.ToLoading, _hauling.StateOf(_truckA));
            Assert.IsTrue(_hauling.IsOnTrip(_truckA));
            Assert.AreEqual(_truckA, _requests.TakenBy(_truckA).TruckId);
            Assert.AreEqual(request, _hauls.JobOf(_truckA));
            Assert.AreEqual(0, Progress(_truckA).Index, "starts at the route's first point");

            DriveTo(_truckA, LoadPoint);
            _drives.SetAtSpot(_truckA, "Loading spot", true, false);
            _hauling.Step();
            Assert.AreEqual(HaulState.Loading, _hauling.StateOf(_truckA));
            PutOre(_truckA, 10 * Ton);

            DriveTo(_truckA, UnloadPoint);
            _hauling.Step();
            Assert.AreEqual(HaulState.ToUnloading, _hauling.StateOf(_truckA));
            _drives.SetAtSpot(_truckA, "Unloading spot", false, true);
            _hauling.Step();
            Assert.AreEqual(HaulState.Unloading, _hauling.StateOf(_truckA));
            EmptyTruck(_truckA);
            Assert.AreEqual(1, _requests.Count, "delivered only when the truck leaves the unloading spot");

            DriveTo(_truckA, UnloadPoint + 1);
            _hauling.Step();
            Assert.AreEqual(HaulState.Returning, _hauling.StateOf(_truckA));
            Assert.AreEqual(0, _requests.Count, "the request is delivered");
            Assert.IsFalse(_hauls.HasJob(_truckA));

            _drives.Complete(_truckA); // the route is done; the truck is parked at home (the scene drives it there)
            _hauling.Step();
            Assert.AreEqual(HaulState.WaitingForWork, _hauling.StateOf(_truckA), "nothing to do: it waits");
            Assert.IsFalse(_drives.IsDriving(_truckA));

            NewRequest();
            _hauling.Step();
            Assert.AreEqual(HaulState.ToLoading, _hauling.StateOf(_truckA), "a new request: off again (repeats by itself)");
            Assert.AreEqual(HaulState.Off, _hauling.StateOf(_truckB), "the other truck is not on auto haul");
        }

        [Test]
        public void NoOperator_Waits_AndSwitchingOffLetsTheTripFinish()
        {
            NewRequest();
            _hauling.TrySetAuto(_truckA, true);
            _driven.Remove(_truckA);
            _hauling.Step();
            Assert.AreEqual(HaulState.WaitingForWork, _hauling.StateOf(_truckA), "waits for its operator");
            Assert.IsFalse(_hauls.HasJob(_truckA), "takes no request without an operator");

            _driven.Add(_truckA);
            _hauling.Step();
            Assert.AreEqual(HaulState.ToLoading, _hauling.StateOf(_truckA));
            Assert.IsTrue(_hauling.TrySetAuto(_truckA, false));
            _hauling.Step();
            Assert.IsTrue(_hauling.IsOnTrip(_truckA), "switched off: the trip goes on");
            DriveTo(_truckA, UnloadPoint + 1);
            _hauling.Step();
            Assert.AreEqual(0, _requests.Count, "and is delivered");
            _drives.Complete(_truckA);
            NewRequest();
            _hauling.Step();
            Assert.AreEqual(HaulState.Off, _hauling.StateOf(_truckA), "but no new trip starts");
            Assert.IsFalse(_drives.IsDriving(_truckA));
        }

        [Test]
        public void Cancel_BeforeLoading_EndsTheTrip_AfterLoading_StillDelivers()
        {
            GameId first = NewRequest();
            _hauling.TrySetAuto(_truckA, true);
            _hauling.Step();
            Assert.AreEqual(TransportResult.Success, _requests.TryCancel(first));
            _hauling.Step();
            Assert.AreEqual(HaulState.Cancelled, _hauling.StateOf(_truckA), "cancelled before loading");
            Assert.IsFalse(_drives.IsDriving(_truckA), "the trip ends (the scene drives it home)");
            Assert.IsFalse(_hauls.HasJob(_truckA));

            GameId second = NewRequest();
            _hauling.Step();
            Assert.AreEqual(HaulState.ToLoading, _hauling.StateOf(_truckA), "takes the next request");
            DriveTo(_truckA, LoadPoint);
            _drives.SetAtSpot(_truckA, "Loading spot", true, false);
            PutOre(_truckA, 3 * Ton);
            Assert.AreEqual(TransportResult.Success, _requests.TryCancel(second));
            _hauling.Step();
            Assert.IsTrue(_hauling.IsOnTrip(_truckA), "already loaded: it goes on");
            DriveTo(_truckA, UnloadPoint);
            _hauling.Step();
            Assert.AreEqual(HaulState.ToUnloading, _hauling.StateOf(_truckA));
            EmptyTruck(_truckA);
            DriveTo(_truckA, UnloadPoint + 1);
            _hauling.Step();
            Assert.AreEqual(HaulState.Returning, _hauling.StateOf(_truckA));
            Assert.IsFalse(_hauls.HasJob(_truckA), "the cancelled job is forgotten");
            Assert.AreEqual(0, _requests.Count);
        }

        [Test]
        public void Breakdown_GivesTheRequestBack_AndARepairedTruckDeliversItsOreFirst()
        {
            GameId request = NewRequest();
            _hauling.TrySetAuto(_truckA, true);
            _hauling.TrySetAuto(_truckB, true);
            _driven.Remove(_truckB);
            _hauling.Step();
            DriveTo(_truckA, UnloadPoint);
            PutOre(_truckA, 10 * Ton);
            Assert.AreEqual(EquipmentResult.Success, _fleet.TryChangeState(_truckA, EquipmentWorkState.Broken));
            _hauling.Step();
            Assert.AreEqual(HaulState.Broken, _hauling.StateOf(_truckA));
            Assert.IsFalse(_drives.IsDriving(_truckA), "it stops where it is");
            Assert.IsTrue(_requests.TryGet(request, out TransportRequest r));
            Assert.AreEqual(TransportRequestState.Waiting, r.State, "the request waits in the list again");
            Assert.AreEqual(10 * Ton, _fleet.LoadKilograms(_truckA), "the ore stays in the truck");

            _driven.Add(_truckB);
            _hauling.Step();
            Assert.AreEqual(_truckB, r.TruckId, "another truck can take it");

            Assert.AreEqual(EquipmentResult.Success, _fleet.TryChangeState(_truckA, EquipmentWorkState.Parked)); // repaired
            _hauling.Step();
            Assert.AreEqual(HaulState.ToUnloading, _hauling.StateOf(_truckA), "drives the ore it carries to the unloading spot first");
            Assert.AreEqual(UnloadPoint, Progress(_truckA).Index);
            Assert.IsFalse(_hauls.HasJob(_truckA), "without a request");

            // Out of fuel and operator out work the same way for truck B.
            Assert.AreEqual(EquipmentResult.Success, _fleet.TryChangeState(_truckB, EquipmentWorkState.OutOfFuel));
            _hauling.Step();
            Assert.AreEqual(HaulState.OutOfFuel, _hauling.StateOf(_truckB));
            Assert.AreEqual(TransportRequestState.Waiting, r.State);
            Assert.AreEqual(EquipmentResult.Success, _fleet.TryChangeState(_truckB, EquipmentWorkState.Parked));
            _hauling.Step();
            Assert.AreEqual(_truckB, r.TruckId);
            _driven.Remove(_truckB);
            _hauling.Step();
            Assert.AreEqual(TransportRequestState.Waiting, r.State, "operator out: given back");
            Assert.IsFalse(_drives.IsDriving(_truckB));
            Assert.AreEqual(HaulState.WaitingForWork, _hauling.StateOf(_truckB));
        }

        [Test]
        public void RandomSteps_RequestsAndTrucksStayConsistent()
        {
            var random = new System.Random(80);
            _hauling.TrySetAuto(_truckA, true);
            _hauling.TrySetAuto(_truckB, true);
            GameId[] trucks = { _truckA, _truckB };
            int delivered = 0;
            for (int step = 0; step < 5000; step++)
            {
                GameId truck = trucks[random.Next(2)];
                switch (random.Next(9))
                {
                    case 0:
                        if (_requests.Count < 5)
                        {
                            NewRequest((TransportPriority)random.Next(3));
                        }
                        break;
                    case 1:
                        if (_requests.Count > 0)
                        {
                            _requests.TryCancel(_requests.Requests[random.Next(_requests.Count)].Id);
                        }
                        break;
                    case 2:
                    case 3:
                        if (_drives.TryGetProgress(truck, out RouteProgress p))
                        {
                            if (p.Index == LoadPoint && _fleet.LoadKilograms(truck) == 0 && random.Next(2) == 0)
                            {
                                PutOre(truck, (1 + random.Next(10)) * Ton);
                            }
                            if (p.Index == UnloadPoint)
                            {
                                EmptyTruck(truck);
                            }
                            p.Advance();
                            if (p.IsFinished)
                            {
                                _drives.Complete(truck);
                            }
                        }
                        break;
                    case 4:
                        _fleet.TryGet(truck, out EquipmentState t);
                        _fleet.TryChangeState(truck, t.WorkState == EquipmentWorkState.Parked ? EquipmentWorkState.Broken : EquipmentWorkState.Parked);
                        break;
                    case 5:
                        if (!_driven.Remove(truck))
                        {
                            _driven.Add(truck);
                        }
                        break;
                    case 6:
                        _hauling.TrySetAuto(truck, !_hauling.IsAuto(truck));
                        break;
                }
                int before = _requests.Count;
                _hauling.Step();
                if (_requests.Count < before)
                {
                    delivered++;
                }

                var carriers = new HashSet<GameId>();
                foreach (TransportRequest r in _requests.Requests)
                {
                    if (r.State == TransportRequestState.InProgress)
                    {
                        Assert.IsTrue(carriers.Add(r.TruckId), "step " + step + ": one request per truck");
                        Assert.AreEqual(r.Id, _hauls.JobOf(r.TruckId), "step " + step + ": the truck knows its request");
                        Assert.IsTrue(_hauling.IsOnTrip(r.TruckId), "step " + step + ": a taken request has a truck on a trip");
                    }
                    else
                    {
                        Assert.AreEqual(TransportRequestState.Waiting, r.State);
                        Assert.IsFalse(r.TruckId.IsValid);
                    }
                }
                foreach (GameId tr in trucks)
                {
                    Assert.GreaterOrEqual(_fleet.LoadKilograms(tr), 0);
                    if (_hauling.IsOnTrip(tr))
                    {
                        Assert.IsTrue(_drives.IsDriving(tr));
                    }
                }
            }
            Assert.Greater(delivered, 5, "requests were delivered along the way");
        }

        [Test]
        public void Texts()
        {
            Assert.AreEqual("Auto haul: On", EquipmentInfoFormat.AutoHaulText(true));
            Assert.AreEqual("Auto haul: Off", EquipmentInfoFormat.AutoHaulText(false));
            Assert.AreEqual("Waiting for work", EquipmentInfoFormat.HaulText(HaulState.WaitingForWork));
            Assert.AreEqual("To Loading spot", EquipmentInfoFormat.HaulText(HaulState.ToLoading));
            Assert.AreEqual("To Unloading spot", EquipmentInfoFormat.HaulText(HaulState.ToUnloading));
            Assert.AreEqual("Returning", EquipmentInfoFormat.HaulText(HaulState.Returning));
            Assert.AreEqual("Job cancelled, returning", EquipmentInfoFormat.HaulText(HaulState.Cancelled));
            Assert.IsNull(EquipmentInfoFormat.HaulText(HaulState.Off));
            Assert.IsNull(EquipmentInfoFormat.HaulText(HaulState.Loading), "the window shows Loading x / 10.00 t");
            GameId request = NewRequest();
            Assert.IsTrue(_requests.TryGet(request, out TransportRequest r));
            Assert.AreEqual("Raw ore 10.00 t · In progress · Basic Dump Truck", CrusherFormat.InProgressText(r, "Basic Dump Truck"));
        }
    }
}
