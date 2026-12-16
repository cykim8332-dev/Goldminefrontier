using System.Linq;
using GoldMineFrontier.Data;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace GoldMineFrontier.Tests.EditMode
{
    /// <summary>
    /// STEP 112: the first real model arrives in Unity as ART_GUIDE.md asks — size, direction, pivot, door hinge, far version,
    /// texture coordinates and textures. (첫 실제 모델(금 창고)이 Unity에 규격대로 들어왔는지)
    /// </summary>
    public class GoldVaultModelTests
    {
        private const string Folder = "Assets/_Game/Art/Models/Buildings/";

        private GameObject _model;

        [SetUp]
        public void SetUp()
        {
            _model = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + "GoldVault.fbx");
            Assert.IsNotNull(_model, "gold vault model");
        }

        private Transform Part(string name)
        {
            Transform part = _model.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == name);
            Assert.IsNotNull(part, name);
            return part;
        }

        [Test]
        public void FitsItsBuildingCells_AndStandsOnTheGround()
        {
            var card = AssetDatabase.LoadAssetAtPath<BuildingDefinition>("Assets/_Game/Data/Configs/Buildings/Building_GoldVaultBasic.asset");
            Assert.IsNotNull(card, "gold vault card");
            float width = card.FootprintCells.x * Core.WorldScale.CellSize;
            float length = card.FootprintCells.y * Core.WorldScale.CellSize;

            Bounds b = Part("GoldVault_LOD0").GetComponent<Renderer>().bounds;
            b.Encapsulate(Part("GoldVault_Door_LOD0").GetComponent<Renderer>().bounds);
            Assert.That(b.size.x, Is.InRange(width * 0.8f, width + 0.01f));
            Assert.That(b.size.z, Is.InRange(length * 0.8f, length + 0.01f));
            Assert.AreEqual(0f, b.min.y, 0.01f, "bottom at ground height");
            Assert.AreEqual(0f, b.center.x, 0.05f, "pivot in the middle");
            Assert.AreEqual(0f, b.center.z, 0.05f, "pivot in the middle");
        }

        [Test]
        public void EveryPart_HasNoRotation_AndScaleOne()
        {
            foreach (Transform t in _model.GetComponentsInChildren<Transform>(true))
            {
                Assert.Less(Quaternion.Angle(Quaternion.identity, t.localRotation), 0.01f, t.name + " rotation");
                Assert.Less(Vector3.Distance(Vector3.one, t.localScale), 0.001f, t.name + " scale");
            }
        }

        [Test]
        public void Door_IsOnTheFront_AndHangsOnItsHinge()
        {
            Transform pivot = Part("DoorPivot");
            Bounds door = Part("GoldVault_Door_LOD0").GetComponent<Renderer>().bounds;
            Assert.Greater(door.center.z, 1.5f, "front is +Z");
            Assert.AreEqual(0f, door.center.x, 0.15f, "door in the middle of the front");
            Assert.AreEqual(door.max.x, pivot.position.x, 0.1f, "turning point at the door's edge");
            Assert.IsTrue(Part("GoldVault_Door_LOD0").IsChildOf(pivot) && Part("GoldVault_Door_LOD1").IsChildOf(pivot));
        }

        [Test]
        public void FarVersion_IsLighter_AndSwitchedByDistance()
        {
            var group = _model.GetComponent<LODGroup>();
            Assert.IsNotNull(group, "distance switching");
            LOD[] lods = group.GetLODs();
            Assert.AreEqual(2, lods.Length);
            Assert.That(Triangles(lods[0]), Is.InRange(5000, 10000), "ART_GUIDE budget");
            Assert.LessOrEqual(Triangles(lods[1]), 2400, "ART_GUIDE budget");
        }

        private static int Triangles(LOD lod)
        {
            return lod.renderers.Sum(r => (int)(r.GetComponent<MeshFilter>().sharedMesh.GetIndexCount(0) / 3));
        }

        [Test]
        public void TextureCoordinates_AreNotEmpty()
        {
            foreach (MeshFilter filter in _model.GetComponentsInChildren<MeshFilter>(true))
            {
                using (Mesh.MeshDataArray data = Mesh.AcquireReadOnlyMeshData(filter.sharedMesh))
                using (var uvs = new Unity.Collections.NativeArray<Vector2>(filter.sharedMesh.vertexCount, Unity.Collections.Allocator.Temp))
                {
                    data[0].GetUVs(0, uvs);
                    Assert.Greater(uvs.ToArray().Distinct().Count(), 50, filter.name);
                }
            }
        }

        [Test]
        public void OneSharedMaterial_WithTexturesForThePhone()
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(Folder + "M_BuildingTrim.mat");
            Assert.IsNotNull(material);
            foreach (Renderer r in _model.GetComponentsInChildren<Renderer>(true))
            {
                Assert.AreEqual(1, r.sharedMaterials.Length, r.name);
                Assert.AreSame(material, r.sharedMaterial, r.name);
            }
            foreach (string property in new[] { "_BaseMap", "_BumpMap", "_MetallicGlossMap" })
            {
                var texture = material.GetTexture(property) as Texture2D;
                Assert.IsNotNull(texture, property);
                Assert.LessOrEqual(texture.width, 1024, property);
                var importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(texture));
                Assert.AreEqual(property == "_BaseMap", importer.sRGBTexture, property + " colour space");
                Assert.AreEqual(property == "_BumpMap" ? TextureImporterType.NormalMap : TextureImporterType.Default, importer.textureType, property);
                Assert.IsTrue(importer.GetPlatformTextureSettings("Android").overridden, property + " Android compression");
            }
        }
    }
}
