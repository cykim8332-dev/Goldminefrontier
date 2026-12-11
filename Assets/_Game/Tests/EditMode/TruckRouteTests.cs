using System.Collections.Generic;
using GoldMineFrontier.Core;
using GoldMineFrontier.Data;
using GoldMineFrontier.Economy;
using GoldMineFrontier.UI;
using GoldMineFrontier.Vehicles;
using GoldMineFrontier.Workers;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace GoldMineFrontier.Tests.EditMode
{
    /// <summary>
    /// STEP 074: fixed truck routes (developer decisions: fixed points with path finding between them, a Test Drive button, the
    /// operator rule as for excavators) — route progress in order to the end, two retries at a point then give up, off-route
    /// distance (more than 6 m from the leg), test drives only for trucks with a route and not broken, start/stop/complete/fail,
    /// and the texts.
    /// (고정 트럭 경로: 지점 순서·끝, 지점마다 두 번 다시 시도, 6 m 이탈, 시험 주행 시작·중지·완료·실패, 글자)
    /// </summary>
    public class TruckRouteTests
    {
        private const string EquipmentFolder = "Assets/_Game/Data/Configs/Equipment/";

        [Test]
        public void RouteProgress_GoesThroughThePointsInOrder_AndRetriesTwicePerPoint()
        {
            var route = new RouteProgress(4);
            Assert.AreEqual(0, route.Index);
            Assert.IsFalse(route.IsFinished);
            Assert.IsTrue(route.TryRetry());
            Assert.IsTrue(route.TryRetry());
            Assert.IsFalse(route.TryRetry(), "developer decision: two retries, then give up");
            Assert.AreEqual(2, route.Retries);
            route.Advance();
            Assert.AreEqual(1, route.Index);
            Assert.AreEqual(0, route.Retries, "a new point starts with no retries");
            route.Advance();
            route.Advance();
            route.Advance();
            Assert.IsTrue(route.IsFinished);
            Assert.AreEqual(4, route.Index);
            route.Advance();
            Assert.AreEqual(4, route.Index, "stays finished");
            Assert.IsFalse(route.TryRetry());
            Assert.Throws<System.ArgumentOutOfRangeException>(() => new RouteProgress(0));
        }

        [Test]
        public void RouteMath_DistanceFromTheLeg_AndOffRouteAfterSixMetres()
        {
            var a = new Vector3(0f, 0f, 0f);
            var b = new Vector3(10f, 0f, 0f);
            Assert.AreEqual(3f, RouteMath.FlatDistanceToSegment(a, b, new Vector3(5f, 7f, 3f)), 0.001f, "height is ignored");
            Assert.AreEqual(5f, RouteMath.FlatDistanceToSegment(a, b, new Vector3(-3f, 0f, 4f)), 0.001f, "before the start: distance to the start");
            Assert.AreEqual(2f, RouteMath.FlatDistanceToSegment(a, b, new Vector3(12f, 0f, 0f)), 0.001f, "past the end");
            Assert.AreEqual(5f, RouteMath.FlatDistanceToSegment(a, a, new Vector3(3f, 0f, 4f)), 0.001f, "a zero-length leg");
            Assert.IsFalse(RouteMath.IsOffRoute(a, b, new Vector3(5f, 0f, 6f)), "6 m is still on the route");
            Assert.IsTrue(RouteMath.IsOffRoute(a, b, new Vector3(5f, 0f, 6.1f)));
        }

        [Test]
        public void TestDrives_OnlyTrucks_WithARoute_StartStopCompleteFail()
        {
            var errors = new List<string>();
            EquipmentModels models = EquipmentModels.TryCreate(new[]
            {
                AssetDatabase.LoadAssetAtPath<EquipmentDefinition>(EquipmentFolder + "Equipment_ExcavatorBasic.asset"),
                AssetDatabase.LoadAssetAtPath<EquipmentDefinition>(EquipmentFolder + "Equipment_DumpTruckBasic.asset"),
            }, errors);
            Assert.IsNotNull(models, string.Join(" ", errors));
            long next = 0;
            var bus = new EventBus();
            var inventory = new Inventory(bus, new[] { new StorageSetup("Ore storage").Holds(ResourceType.RawOre, 200_000) }, () => new GameId(EntityKind.Storage, ++next));
            var fleet = new EquipmentFleet(bus, models, inventory, () => new GameId(EntityKind.Equipment, ++next));
            Assert.AreEqual(EquipmentResult.Success, fleet.TryAdd("equipment.dump_truck_basic", 4f, 9f, 0f, out GameId truck));
            Assert.AreEqual(EquipmentResult.Success, fleet.TryAdd("equipment.excavator_basic", 8f, 9f, 0f, out GameId ex));
            var drives = new TruckDrives(fleet);

            Assert.AreEqual(TestDriveResult.NoRoute, drives.TryStart(truck), "no route in the scene");
            int points = 4;
            drives.RoutePointCount = () => points;
            Assert.AreEqual(TestDriveResult.NotTruck, drives.TryStart(ex), "an excavator does not test drive");
            Assert.AreEqual(TestDriveResult.UnknownEquipment, drives.TryStart(new GameId(EntityKind.Equipment, 999)));
            Assert.IsFalse(drives.IsDriving(truck), "refusals change nothing");

            Assert.AreEqual(TestDriveResult.Success, drives.TryStart(truck));
            Assert.IsTrue(drives.IsDriving(truck));
            Assert.IsTrue(drives.TryGetProgress(truck, out RouteProgress route));
            Assert.AreEqual(4, route.PointCount);
            Assert.AreEqual(TestDriveResult.AlreadyDriving, drives.TryStart(truck));
            Assert.AreEqual(TestDriveResult.Success, drives.TryStop(truck));
            Assert.IsFalse(drives.IsDriving(truck));
            Assert.AreEqual(TestDriveResult.NotDriving, drives.TryStop(truck));

            Assert.AreEqual(TestDriveResult.Success, drives.TryStart(truck));
            drives.Complete(truck);
            Assert.IsFalse(drives.IsDriving(truck));
            Assert.IsNull(drives.LastProblem(truck));

            Assert.AreEqual(TestDriveResult.Success, drives.TryStart(truck));
            drives.Fail(truck, "cannot reach route point 2");
            Assert.IsFalse(drives.IsDriving(truck));
            Assert.AreEqual("cannot reach route point 2", drives.LastProblem(truck));
            Assert.AreEqual(TestDriveResult.Success, drives.TryStart(truck), "a new drive clears the problem");
            Assert.IsNull(drives.LastProblem(truck));

            drives.Reset();
            Assert.IsFalse(drives.IsDriving(truck));
            Assert.AreEqual(EquipmentResult.Success, fleet.TryChangeState(truck, EquipmentWorkState.Broken));
            Assert.AreEqual(TestDriveResult.Unavailable, drives.TryStart(truck), "a broken truck stays put");
        }

        [Test]
        public void Texts_DriveStatusAndProblems()
        {
            Assert.AreEqual("Test drive 1 / 4", EquipmentInfoFormat.DriveStatus(true, 0, 4));
            Assert.AreEqual("Test drive 4 / 4", EquipmentInfoFormat.DriveStatus(true, 4, 4), "finished shows the last point");
            Assert.AreEqual("Needs operator", EquipmentInfoFormat.DriveStatus(false, 1, 4));
            Assert.IsNull(EquipmentInfoFormat.DriveProblemText(TestDriveResult.Success));
            StringAssert.Contains("route", EquipmentInfoFormat.DriveProblemText(TestDriveResult.NoRoute));
            Assert.AreEqual("Test Drive", EquipmentInfoFormat.TestDrive);
            Assert.AreEqual("Stop", EquipmentInfoFormat.StopDrive);
        }
    }
}
