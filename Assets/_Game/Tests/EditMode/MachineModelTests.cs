using System.Linq;
using GoldMineFrontier.Processing;
using GoldMineFrontier.Vehicles;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace GoldMineFrontier.Tests.EditMode
{
    /// <summary>
    /// STEP 118: the bought machine models (developer decision) arrive as ART_GUIDE.md asks and sit in their prefabs: size, moving parts
    /// at their hinges, close and far versions within the triangle budget, no colliders in the models (the prefabs keep theirs), and the
    /// dig and pour timings. (장비 모델: 크기·움직이는 부품·삼각형 수·프리팹 연결·굴착/쏟기 시간표)
    /// </summary>
    public class MachineModelTests
    {
        private const string Models = "Assets/_Game/Art/Models/";
        private const string Prefabs = "Assets/_Game/Prefabs/";

        private static GameObject Load(string path)
        {
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Assert.IsNotNull(go, path);
            return go;
        }

        private static Transform Part(GameObject root, string name)
        {
            Transform part = root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == name);
            Assert.IsNotNull(part, root.name + " has " + name);
            return part;
        }

        private static Bounds Close(GameObject model)
        {
            Renderer[] close = model.GetComponentsInChildren<Renderer>(true).Where(r => r.name.EndsWith("_LOD0")).ToArray();
            Assert.Greater(close.Length, 0, model.name + " close version");
            Bounds b = close[0].bounds;
            foreach (Renderer r in close)
            {
                b.Encapsulate(r.bounds);
            }
            return b;
        }

        private static int Triangles(GameObject model, string suffix) =>
            model.GetComponentsInChildren<MeshFilter>(true).Where(f => f.name.EndsWith(suffix)).Sum(f => f.sharedMesh.triangles.Length / 3);

        [TestCase("Vehicles/DumpTruck.fbx", 3.25f, 5.4f, 3.0f, 15000)]
        [TestCase("Vehicles/Excavator.fbx", 2.7f, 7.2f, 3.7f, 15000)]
        [TestCase("Processing/Crusher.fbx", 6.01f, 6.01f, 5.01f, 17000)] // a CAD model of thin plates: ART_GUIDE 4 allows it more
        [TestCase("Processing/GoldPlant.fbx", 8.01f, 6.01f, 4.0f, 15000)]
        public void Model_FitsItsPlace_StandsOnTheGround_AndKeepsTheBudget(string file, float width, float length, float height, int closeBudget)
        {
            GameObject model = Load(Models + file);
            Bounds b = Close(model);
            Assert.LessOrEqual(b.size.x, width, "width");
            Assert.LessOrEqual(b.size.z, length, "length");
            Assert.LessOrEqual(b.size.y, height, "height");
            Assert.AreEqual(0f, b.min.y, 0.05f, "on the ground");
            Assert.AreEqual(0f, b.center.x, 0.2f, "pivot in the middle across (the excavator's cab sits a little to one side)");
            int close = Triangles(model, "_LOD0"), far = Triangles(model, "_LOD1");
            Assert.LessOrEqual(close, closeBudget, "close version within the machine budget");
            Assert.LessOrEqual(far, 4800, "far version within the budget");
            Assert.Less(far, close, "the far version is lighter");
            Assert.AreEqual(1, model.GetComponentsInChildren<LODGroup>(true).Length, "one close/far switch for the whole model");
            Assert.AreEqual(0, model.GetComponentsInChildren<Collider>(true).Length, "no colliders in the model");
        }

        [Test]
        public void Truck_HasItsWheels_Bed_AndLoad_AtTheirHinges()
        {
            GameObject truck = Load(Models + "Vehicles/DumpTruck.fbx");
            foreach (string wheel in new[] { "WheelFL", "WheelFR", "WheelRL", "WheelRR" })
            {
                Transform w = Part(truck, wheel);
                Bounds b = Part(truck, wheel + "_LOD0").GetComponent<MeshFilter>().sharedMesh.bounds;
                Assert.Less(Vector3.Distance(Vector3.zero, new Vector3(0f, b.center.y, b.center.z)), 0.05f, wheel + " turns round its axle");
                Assert.AreEqual(b.size.y / 2f, w.localPosition.y, 0.05f, wheel + " touches the ground");
            }
            Transform bed = Part(truck, "Bed");
            Assert.Less(bed.localPosition.z, 0f, "the bed hinge is at the back");
            Assert.AreSame(bed, Part(truck, "Load").parent, "the ore heap rides in the bed");
        }

        [Test]
        public void Excavator_ArmHangsFromTheTurningBody()
        {
            GameObject ex = Load(Models + "Vehicles/Excavator.fbx");
            Transform upper = Part(ex, "Upper"), boom = Part(ex, "Boom"), stick = Part(ex, "Stick"), bucket = Part(ex, "Bucket");
            Assert.AreSame(upper, boom.parent);
            Assert.AreSame(boom, stick.parent);
            Assert.AreSame(stick, bucket.parent);
            Assert.Greater(stick.position.z, boom.position.z, "the arm reaches forward (+Z)");
            Bounds tracks = Part(ex, "Tracks_LOD0").GetComponent<Renderer>().bounds;
            Assert.AreEqual(0f, tracks.center.x, 0.05f, "the machine stands centred on its tracks");
            Assert.AreEqual(0f, tracks.center.z, 0.05f);
        }

        [Test]
        public void Prefabs_CarryTheModels_KeepTheirColliders_AndLinkTheMovingParts()
        {
            GameObject truck = Load(Prefabs + "Vehicles/DumpTruck.prefab");
            Assert.IsNotNull(truck.GetComponentInChildren<EquipmentMotion>(true), "the truck model moves its parts");
            Assert.AreEqual(new Vector3(2.6f, 3f, 7f), truck.GetComponent<BoxCollider>().size, "tap box unchanged");
            GameObject ex = Load(Prefabs + "Vehicles/Excavator.prefab");
            Assert.IsNotNull(ex.GetComponentInChildren<EquipmentMotion>(true), "the excavator model moves its parts");
            Assert.AreEqual(new Vector3(3f, 3.2f, 5f), ex.GetComponent<BoxCollider>().size, "tap box unchanged");
            foreach (GameObject vehicle in new[] { truck, ex })
            {
                Transform holder = vehicle.transform.Find("Model");
                Assert.AreEqual(1, holder.childCount, vehicle.name + ": only the bought model, no temporary shapes");
                Assert.AreEqual(Vector3.one, holder.localScale);
            }

            GameObject crusher = Load(Prefabs + "Processing/Crusher.prefab");
            Assert.AreEqual("Flywheels", crusher.GetComponent<CrusherView>().Rotor.name, "the flywheels turn while crushing");
            Transform body = crusher.transform.Find("Body");
            Assert.IsFalse(body.GetComponent<MeshRenderer>().enabled, "the temporary body is not drawn");
            Assert.IsNotNull(body.GetComponent<BoxCollider>(), "but still takes the taps");

            GameObject plant = Load(Prefabs + "Processing/GoldPlant.prefab");
            var view = plant.GetComponent<GoldPlantView>();
            Assert.AreEqual("Furnace", view.Furnace.name, "the furnace tilts to pour");
            Assert.AreEqual("Molten", view.Molten.name, "the molten metal glows while processing");
            Assert.IsFalse(plant.transform.Find("Body").GetComponent<MeshRenderer>().enabled);
            Assert.IsNotNull(plant.transform.Find("Body").GetComponent<BoxCollider>());
        }

        [Test]
        public void Dig_StartsAndEndsAtRest_SwingsToEmpty_AndRepeats()
        {
            var pose = new float[4];
            EquipmentMotion.DigPose(0f, pose);
            CollectionAssert.AreEqual(new[] { 0f, 0f, 0f, 0f }, pose, "at rest");
            EquipmentMotion.DigPose(4.5f, pose);
            Assert.AreEqual(70f, pose[0], 0.01f, "swung round to empty");
            EquipmentMotion.DigPose(5.5f, pose);
            Assert.Less(pose[3], 0f, "the bucket opens");
            EquipmentMotion.DigPose(EquipmentMotion.DigCycleSeconds - 0.01f, pose);
            Assert.AreEqual(0f, pose[0], 0.01f, "back before the next dig");
            var again = new float[4];
            EquipmentMotion.DigPose(EquipmentMotion.DigCycleSeconds + 1.5f, again);
            EquipmentMotion.DigPose(1.5f, pose);
            CollectionAssert.AreEqual(pose, again, "the dig repeats");
        }

        [Test]
        public void Pour_TiltsHoldsAndRocksBack()
        {
            Assert.AreEqual(0f, GoldPlantView.PourAmount(0f), 0.001f);
            Assert.AreEqual(1f, GoldPlantView.PourAmount(3f), 0.001f, "fully over while pouring");
            Assert.AreEqual(0f, GoldPlantView.PourAmount(7f), 0.001f, "level while the next batch melts");
            Assert.AreEqual(GoldPlantView.PourAmount(3f), GoldPlantView.PourAmount(3f + GoldPlantView.PourCycleSeconds), 0.001f, "repeats");
        }
    }
}
