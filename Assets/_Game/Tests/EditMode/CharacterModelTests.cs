using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace GoldMineFrontier.Tests.EditMode
{
    /// <summary>
    /// STEP 112: a character made from the developer's picture arrives in Unity as ART_GUIDE.md asks — height, direction, skeleton,
    /// far version, material and textures. Add the next characters to <see cref="Characters"/>.
    /// (AI로 만든 캐릭터가 Unity에 규격대로 들어왔는지)
    /// </summary>
    public class CharacterModelTests
    {
        private const string Folder = "Assets/_Game/Art/Models/Characters/";
        private static readonly string[] Characters = { "RookieMiner" };

        private static GameObject Load(string name)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(Folder + name + ".fbx");
            Assert.IsNotNull(model, name);
            return model;
        }

        private static SkinnedMeshRenderer Skin(GameObject model, string part)
        {
            SkinnedMeshRenderer skin = model.GetComponentsInChildren<SkinnedMeshRenderer>(true).FirstOrDefault(r => r.name == part);
            Assert.IsNotNull(skin, part);
            return skin;
        }

        private static Vector3 Bone(GameObject model, string bone)
        {
            Transform t = model.GetComponentsInChildren<Transform>(true).FirstOrDefault(b => b.name == "mixamorig:" + bone);
            Assert.IsNotNull(t, bone);
            return t.position;
        }

        [TestCaseSource(nameof(Characters))]
        public void StandsOnTheGround_AtHumanHeight(string name)
        {
            foreach (string part in new[] { name + "_LOD0", name + "_LOD1" })
            {
                SkinnedMeshRenderer skin = Skin(Load(name), part);
                Bounds b = skin.sharedMesh.bounds;
                Assert.Less(Quaternion.Angle(Quaternion.identity, skin.transform.rotation), 0.01f, part + " rotation");
                Assert.Less(Vector3.Distance(Vector3.one, skin.transform.lossyScale), 0.001f, part + " scale");
                Assert.That(b.size.y, Is.InRange(1.55f, 2.0f), part + " height");
                Assert.AreEqual(0f, b.min.y, 0.02f, part + " feet on the ground");
                Assert.AreEqual(0f, b.center.x, 0.05f, part + " pivot in the middle");
                Assert.AreEqual(0f, b.center.z, 0.05f, part + " pivot in the middle");
            }
        }

        [TestCaseSource(nameof(Characters))]
        public void LooksAlongPlusZ_WithLeftAndRightNotSwapped(string name)
        {
            GameObject model = Load(name);
            Assert.Greater(Bone(model, "LeftToeBase").z, Bone(model, "LeftFoot").z + 0.03f, "toes point to +Z");
            Assert.Less(Bone(model, "LeftHand").x, -0.1f, "left hand on the left");
            Assert.Greater(Bone(model, "RightHand").x, 0.1f, "right hand on the right");
        }

        [TestCaseSource(nameof(Characters))]
        public void EveryPoint_FollowsTheSkeleton(string name)
        {
            foreach (string part in new[] { name + "_LOD0", name + "_LOD1" })
            {
                SkinnedMeshRenderer skin = Skin(Load(name), part);
                Assert.That(skin.bones.Length, Is.InRange(15, 55), part + " bones");
                Assert.IsTrue(skin.bones.All(b => b != null), part + " missing bone");
                Assert.AreEqual(skin.bones.Length, skin.sharedMesh.bindposes.Length, part);
                foreach (BoneWeight w in skin.sharedMesh.boneWeights)
                {
                    Assert.AreEqual(1f, w.weight0 + w.weight1 + w.weight2 + w.weight3, 0.01f, part + " weights");
                }
            }
        }

        [TestCaseSource(nameof(Characters))]
        public void FarVersion_IsLighter_AndSwitchedByDistance(string name)
        {
            GameObject model = Load(name);
            var group = model.GetComponent<LODGroup>();
            Assert.IsNotNull(group, "distance switching");
            Assert.AreEqual(2, group.lodCount);
            Assert.That(Skin(model, name + "_LOD0").sharedMesh.GetIndexCount(0) / 3, Is.InRange(5000, 8000), "ART_GUIDE budget");
            Assert.LessOrEqual(Skin(model, name + "_LOD1").sharedMesh.GetIndexCount(0) / 3, 2400, "ART_GUIDE budget");
        }

        [TestCaseSource(nameof(Characters))]
        public void OneMaterial_WithTexturesForThePhone(string name)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(Folder + "M_" + name + ".mat");
            Assert.IsNotNull(material);
            foreach (Renderer r in Load(name).GetComponentsInChildren<Renderer>(true))
            {
                Assert.AreEqual(1, r.sharedMaterials.Length, r.name);
                Assert.AreSame(material, r.sharedMaterial, r.name);
            }
            foreach (string property in new[] { "_BaseMap", "_BumpMap" })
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
