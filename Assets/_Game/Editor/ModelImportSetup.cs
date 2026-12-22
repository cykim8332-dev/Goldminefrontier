using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace GoldMineFrontier.Editor
{
    /// <summary>
    /// Gives new models the import settings of ART_GUIDE.md (STEP 113): texture types and Android compression, one material M_Name with the
    /// textures T_Name_* from the same folder, and a model without cameras, lights and spare memory. Already correct files are not touched.
    /// Menu: Tools > Gold Mine Frontier > Set Up Model Import.
    /// (새 모델의 임포트 설정을 규격대로 맞춤: 텍스처·머티리얼·모델)
    /// </summary>
    public static class ModelImportSetup
    {
        private const string MenuPath = "Tools/Gold Mine Frontier/Set Up Model Import";

        /// <summary>Where the buildings' shared trim material lives (a prop without textures of its own uses it).</summary>
        public const string SharedFolder = ModelAudit.ModelFolder + "/Buildings";

        /// <summary>Sets up one model; returns what was changed (empty when all was right already).</summary>
        public static List<string> Apply(string modelPath)
        {
            var changed = new List<string>();
            var importer = (ModelImporter)AssetImporter.GetAtPath(modelPath);
            string folder = Path.GetDirectoryName(modelPath).Replace('\\', '/');

            foreach (Object part in AssetDatabase.LoadAllAssetsAtPath(modelPath).Where(a => a is Material).ToArray())
            {
                var id = new AssetImporter.SourceAssetIdentifier(typeof(Material), part.name);
                Link(importer, id, folder, changed);
            }
            foreach (string name in MaterialNames(modelPath))
            {
                SetUpTextures(folder, name, changed);
            }
            if (importer.importCameras || importer.importLights || importer.isReadable || importer.addCollider
                || (importer.importAnimation && importer.defaultClipAnimations.Length == 0))
            {
                importer.importCameras = false;
                importer.importLights = false;
                importer.isReadable = false;
                importer.addCollider = false;
                importer.importAnimation = importer.defaultClipAnimations.Length > 0;
                changed.Add(Path.GetFileName(modelPath) + " import settings");
            }
            // people share one set of animations through Unity's human skeleton (STEP 116)
            if (ModelAudit.KindOf(modelPath) == ModelKind.Character && importer.animationType != ModelImporterAnimationType.Human)
            {
                importer.animationType = ModelImporterAnimationType.Human;
                importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                changed.Add(Path.GetFileName(modelPath) + " human skeleton");
            }
            if (changed.Count > 0)
            {
                importer.SaveAndReimport();
            }
            return changed;
        }

        private static IEnumerable<string> MaterialNames(string modelPath)
        {
            return AssetDatabase.LoadAssetAtPath<GameObject>(modelPath).GetComponentsInChildren<Renderer>(true)
                .SelectMany(r => r.sharedMaterials).Where(m => m != null && m.name.StartsWith("M_")).Select(m => m.name.Substring(2)).Distinct().ToList();
        }

        // The model file's own material is replaced by the project's material of the same name, made from the textures if it is new.
        private static void Link(ModelImporter importer, AssetImporter.SourceAssetIdentifier id, string folder, List<string> changed)
        {
            if (!id.name.StartsWith("M_"))
            {
                return;
            }
            string name = id.name.Substring(2);
            string path = folder + "/" + id.name + ".mat";
            SetUpTextures(folder, name, changed);
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null && Texture(folder, name, "BaseColor") == null)
            {
                // a small prop on the buildings' shared trim sheet (STEP 117: hand tools) uses that same material
                material = AssetDatabase.LoadAssetAtPath<Material>(SharedFolder + "/" + id.name + ".mat");
            }
            if (material == null)
            {
                Texture2D colour = Texture(folder, name, "BaseColor");
                // alpha in a character's colour texture is the hard hat's paint (ArtSource/Tools/split_helmet.py)
                bool helmet = folder.EndsWith("/Characters") && colour != null
                    && ((TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(colour))).DoesSourceTextureHaveAlpha();
                material = new Material(Shader.Find(helmet ? ModelAudit.CharacterShader : "Universal Render Pipeline/Lit"));
                Put(material, "_BaseMap", colour);
                if (Put(material, "_BumpMap", Texture(folder, name, "Normal"))) material.EnableKeyword("_NORMALMAP");
                if (Put(material, "_MetallicGlossMap", Texture(folder, name, "MetallicSmoothness"))) material.EnableKeyword("_METALLICSPECGLOSSMAP");
                else material.SetFloat("_Smoothness", 0.2f);       // cloth and leather
                AssetDatabase.CreateAsset(material, path);
                changed.Add(id.name + " made");
            }
            importer.AddRemap(id, material);
            changed.Add(id.name + " linked");
        }

        private static bool Put(Material material, string property, Texture2D texture)
        {
            if (texture == null)
            {
                return false;
            }
            material.SetTexture(property, texture);
            return true;
        }

        private static Texture2D Texture(string folder, string name, string kind) =>
            AssetDatabase.LoadAssetAtPath<Texture2D>(folder + "/T_" + name + "_" + kind + ".png");

        private static void SetUpTextures(string folder, string name, List<string> changed)
        {
            foreach (string kind in new[] { "BaseColor", "Normal", "MetallicSmoothness" })
            {
                if (!(AssetImporter.GetAtPath(folder + "/T_" + name + "_" + kind + ".png") is TextureImporter importer))
                {
                    continue;
                }
                bool normal = kind == "Normal", colour = kind == "BaseColor";
                TextureImporterType type = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                TextureImporterPlatformSettings android = importer.GetPlatformTextureSettings("Android");
                if (importer.textureType == type && android.overridden && (normal || importer.sRGBTexture == colour)
                    && importer.alphaSource == TextureImporterAlphaSource.FromInput)
                {
                    continue;
                }
                importer.textureType = type;
                importer.sRGBTexture = colour;
                importer.alphaSource = TextureImporterAlphaSource.FromInput;   // the hard hat's paint, smoothness
                importer.mipmapEnabled = true;
                importer.maxTextureSize = ModelAudit.MaxTextureSize;
                android.overridden = true;
                android.maxTextureSize = ModelAudit.MaxTextureSize;
                android.format = normal ? TextureImporterFormat.ASTC_5x5 : TextureImporterFormat.ASTC_6x6;
                importer.SetPlatformTextureSettings(android);
                importer.SaveAndReimport();
                changed.Add("T_" + name + "_" + kind);
            }
        }

        [MenuItem(MenuPath)]
        private static void RunFromMenu()
        {
            List<string> changed = ModelAudit.FindModels().SelectMany(Apply).ToList();
            Debug.Log(changed.Count == 0 ? "[Art] Every model was set up already." : "[Art] Set up: " + string.Join(", ", changed));
        }
    }
}
