using System.Collections.Generic;
using GoldMineFrontier.Core;
using GoldMineFrontier.Data;
using GoldMineFrontier.Economy;
using GoldMineFrontier.UI;
using GoldMineFrontier.Vehicles;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace GoldMineFrontier.Tests.EditMode
{
    /// <summary>
    /// STEP 073: the dump truck basics — the equipment window's texts, a truck's load read from its own storage, the top bar's ore
    /// total leaving out truck beds and machine tanks (developer decision, KI-022), and both machine prefabs at the standard size,
    /// selectable and left out of the walkable map.
    /// (덤프트럭 기본: 장비 창 글자, 트럭 짐, 위쪽 바 광석 합에서 트럭 짐칸 제외, Prefab 크기·선택·길찾기 제외)
    /// </summary>
    public class EquipmentInfoTests
    {
        private const string EquipmentFolder = "Assets/_Game/Data/Configs/Equipment/";

        [Test]
        public void Texts_KindStateFuelLoadWorkDurability()
        {
            Assert.AreEqual("Dump truck", EquipmentInfoFormat.KindText(EquipmentCategory.DumpTruck));
            Assert.AreEqual("Excavator", EquipmentInfoFormat.KindText(EquipmentCategory.Excavator));
            Assert.AreEqual("Parked", EquipmentInfoFormat.StateText(EquipmentWorkState.Parked));
            Assert.AreEqual("Out of fuel", EquipmentInfoFormat.StateText(EquipmentWorkState.OutOfFuel));
            Assert.AreEqual("160.0 / 160.0 L", EquipmentInfoFormat.FuelText(160_000, 160_000));
            Assert.AreEqual("0.00 / 10.00 t", EquipmentInfoFormat.LoadText(0, 10_000));
            Assert.AreEqual("None", EquipmentInfoFormat.WorkText(null));
            Assert.AreEqual("Test Vein B", EquipmentInfoFormat.WorkText("Test Vein B"));
            Assert.AreEqual("97 / 100", EquipmentInfoFormat.DurabilityText(97, 100));
        }

        [Test]
        public void TruckLoad_IsItsOwnStorage_AndTheTopBarTotalLeavesMachinesOut()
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
            var inventory = new Inventory(bus, new[] { new StorageSetup("Ore storage").Holds(ResourceType.RawOre, 200_000) },
                () => new GameId(EntityKind.Storage, ++next));
            GameId store = inventory.StorageIds[0];
            var fleet = new EquipmentFleet(bus, models, inventory, () => new GameId(EntityKind.Equipment, ++next));
            Assert.AreEqual(EquipmentResult.Success, fleet.TryAdd("equipment.dump_truck_basic", 4f, 9f, 0f, out GameId truck));
            Assert.AreEqual(EquipmentResult.Success, fleet.TryAdd("equipment.excavator_basic", 8f, 9f, 0f, out GameId ex));
            Assert.IsTrue(fleet.TryGet(truck, out EquipmentState t));
            Assert.IsTrue(fleet.TryGet(ex, out EquipmentState e));

            Assert.AreEqual(0, fleet.LoadKilograms(truck));
            Assert.AreEqual(10_000, fleet.LoadCapacityKilograms(truck), "a 10 t bed");
            Assert.AreEqual(0, fleet.LoadCapacityKilograms(ex), "an excavator carries nothing");
            Assert.IsTrue(fleet.IsMachineStorage(t.TankStorageId));
            Assert.IsTrue(fleet.IsMachineStorage(e.TankStorageId));
            Assert.IsFalse(fleet.IsMachineStorage(store));
            Assert.IsFalse(fleet.IsMachineStorage(GameId.None));

            Assert.AreEqual(210_000, inventory.TotalCapacity(ResourceType.RawOre), "all storages: the truck bed counts (old top bar)");
            Assert.AreEqual(200_000, inventory.TotalCapacity(ResourceType.RawOre, fleet.IsMachineStorage), "top bar: ore storages only");
            Assert.AreEqual(InventoryResult.Success, inventory.TryAdd(new GameId(EntityKind.Transaction, ++next), store, ResourceType.RawOre, 5_000, "test"));
            Assert.AreEqual(InventoryResult.Success, inventory.TryAdd(new GameId(EntityKind.Transaction, ++next), t.TankStorageId, ResourceType.RawOre, 3_000, "test"));
            Assert.AreEqual(3_000, fleet.LoadKilograms(truck));
            Assert.AreEqual(8_000, inventory.TotalAmount(ResourceType.RawOre));
            Assert.AreEqual(5_000, inventory.TotalAmount(ResourceType.RawOre, fleet.IsMachineStorage), "ore on a truck is not in the top bar");
            Assert.AreEqual(8_000, inventory.TotalAmount(ResourceType.RawOre, null), "no filter = everything");
        }

        [Test]
        public void MachinePrefabs_StandardSize_Selectable_AndLeftOutOfTheWalkableMap()
        {
            Check("Assets/_Game/Prefabs/Vehicles/DumpTruck.prefab", WorldScale.DumpTruckSize);
            Check("Assets/_Game/Prefabs/Vehicles/Excavator.prefab", WorldScale.ExcavatorSize);
            var truck = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Vehicles/DumpTruck.prefab").GetComponent<UnityEngine.AI.NavMeshAgent>();
            var excavator = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Vehicles/Excavator.prefab").GetComponent<UnityEngine.AI.NavMeshAgent>();
            Assert.Greater(truck.angularSpeed, excavator.angularSpeed, "a truck turns faster than an excavator");
        }

        private static void Check(string path, Vector3 size)
        {
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Assert.IsNotNull(go, path);
            Assert.IsNotNull(go.GetComponent<SelectableObject>(), path + " can be selected");
            Assert.IsNotNull(go.GetComponent<EquipmentView>());
            var box = go.GetComponent<BoxCollider>();
            Assert.IsNotNull(box, path + " has a tap collider");
            Assert.AreEqual(SelectableObject.Layer, go.layer, "on the Selectable layer");
            Assert.AreEqual(size.x, box.size.x, 0.01f);
            Assert.AreEqual(size.z, box.size.z, 0.01f);
            Component modifier = go.GetComponent("NavMeshModifier"); // Unity.AI.Navigation is not referenced by the test assembly
            Assert.IsNotNull(modifier, path + " has a NavMeshModifier");
            Assert.IsTrue(new SerializedObject(modifier).FindProperty("m_IgnoreFromBuild").boolValue, "a parked machine does not cut a hole in the walkable map");

            Bounds bounds = default;
            bool first = true;
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>())
            {
                if (first) { bounds = r.bounds; first = false; }
                else bounds.Encapsulate(r.bounds);
            }
            // STEP 118: the drawn model is the bought one (its size: MachineModelTests); it stays inside a 4 m lane and under 4 m high
            Assert.LessOrEqual(bounds.size.x, 3.3f, path + " width fits a 4 m lane");
            Assert.LessOrEqual(bounds.max.y, 4f, path + " height");
            Assert.AreEqual(0f, bounds.min.y, 0.05f, path + " stands on the ground");
        }
    }
}
