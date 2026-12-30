using System.Linq;
using GoldMineFrontier.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace GoldMineFrontier.Tests.EditMode
{
    /// <summary>
    /// STEP 119-B: the surroundings models (ArtSource/Environment/environment.py) keep their triangle budget, carry no colliders and use the
    /// shared nature sheet or the slope materials; every environment texture is at most 1024 px and compressed with ASTC on Android.
    /// (주변 환경 모델: 삼각형 예산·충돌체 없음·재질, 환경 텍스처는 1024 이하·안드로이드 ASTC 압축)
    /// </summary>
    public class SurroundingsTests
    {
        private static readonly string[] Plants = { "SpruceA", "SpruceB", "SpruceC", "Birch", "RockA", "RockB", "RockC", "RockD", "Stump", "FallenLog" };

        private static GameObject Load(string name)
        {
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(SurroundingsSetup.ModelFolder + "/" + name + ".fbx");
            Assert.IsNotNull(go, name);
            return go;
        }

        private static int Triangles(GameObject model, string suffix) =>
            model.GetComponentsInChildren<MeshFilter>(true).Where(f => f.name.EndsWith(suffix)).Sum(f => f.sharedMesh.triangles.Length / 3);

        [Test]
        public void NatureModels_KeepBudget_AndHaveTwoLevelsOfDetail()
        {
            foreach (string name in Plants)
            {
                GameObject model = Load(name);
                int close = Triangles(model, "_LOD0");
                int far = Triangles(model, "_LOD1");
                Assert.Greater(close, 0, name + " close version");
                Assert.LessOrEqual(close, 600, name + " close triangles");
                Assert.Greater(far, 0, name + " far version");
                Assert.Less(far, close, name + " far version is lighter");
                Assert.IsNotNull(model.GetComponent<LODGroup>(), name + " switches to the far version");
            }
        }

        [Test]
        public void MountainsAndFence_KeepBudget()
        {
            Assert.LessOrEqual(Triangles(Load("Mountains"), ""), 9000, "mountain ring");
            Assert.LessOrEqual(Triangles(Load("Fence"), "_LOD0"), 6000, "one fence side");
        }

        [Test]
        public void EnvironmentModels_HaveNoColliders_AndUseSharedMaterials()
        {
            foreach (string path in AssetDatabase.FindAssets("t:Model", new[] { SurroundingsSetup.ModelFolder }).Select(AssetDatabase.GUIDToAssetPath))
            {
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                Assert.IsEmpty(model.GetComponentsInChildren<Collider>(true), path + " must not block taps or paths");
                string[] materials = model.GetComponentsInChildren<Renderer>(true).SelectMany(r => r.sharedMaterials).Select(m => m == null ? "none" : m.name).Distinct().ToArray();
                foreach (string m in materials)
                {
                    Assert.Contains(m, new[] { "M_Nature", "M_BuildingTrim", "M_SlopeRock", "M_SlopeSnow" }, path);
                }
            }
        }

        [Test]
        public void EnvironmentTextures_AreSmall_AndCompressedForAndroid()
        {
            string[] folders = { SurroundingsSetup.TextureFolder, SurroundingsSetup.ModelFolder };
            string[] textures = AssetDatabase.FindAssets("t:Texture2D", folders).Select(AssetDatabase.GUIDToAssetPath).ToArray();
            Assert.GreaterOrEqual(textures.Length, 10, "dirt, gravel, rock, snow and the nature sheet, colour and bumps");
            foreach (string path in textures)
            {
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                Assert.LessOrEqual(importer.maxTextureSize, 1024, path);
                TextureImporterPlatformSettings android = importer.GetPlatformTextureSettings("Android");
                Assert.IsTrue(android.overridden, path + " has its own Android setting");
                TextureImporterFormat expected = importer.textureType == TextureImporterType.NormalMap ? TextureImporterFormat.ASTC_5x5 : TextureImporterFormat.ASTC_6x6;
                Assert.AreEqual(expected, android.format, path + " (bump maps 5x5, colour 6x6, as ModelImportSetup)");
                Assert.LessOrEqual(android.maxTextureSize, 1024, path);
            }
        }

        [Test]
        public void TileMaterials_UseTheirTextures()
        {
            string[] mats = { SurroundingsSetup.GroundMaterial, SurroundingsSetup.RoadMaterial, SurroundingsSetup.YardMaterial };
            foreach (string path in mats)
            {
                var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                Assert.IsNotNull(m, path);
                Assert.IsNotNull(m.GetTexture("_BaseMap"), path + " colour");
                Assert.IsNotNull(m.GetTexture("_BumpMap"), path + " bumps");
            }
        }
    }
}
