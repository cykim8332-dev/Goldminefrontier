using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace GoldMineFrontier.Editor
{
    /// <summary>
    /// Checks every model under Assets/_Game/Art/Models against ART_GUIDE.md (STEP 113): size, direction, pivot, mesh, far version,
    /// materials, textures, colliders and import settings, and every game prefab for missing parts.
    /// Menu: Tools > Gold Mine Frontier > Check All Models.
    /// (모델 검사: 크기·방향·기준점·메시·재질·텍스처·충돌체·임포트 설정·빠진 연결)
    /// </summary>
    public static class ModelAudit
    {
        public const string ModelFolder = "Assets/_Game/Art/Models";
        public const string PrefabFolder = "Assets/_Game/Prefabs";
        public const int MaxTextureSize = 1024;

        /// <summary>URP Lit with a paintable hard hat (STEP 114).</summary>
        public const string CharacterShader = "Gold Mine Frontier/Character";

        private const string MenuPath = "Tools/Gold Mine Frontier/Check All Models";

        public static List<string> FindModels() =>
            AssetDatabase.FindAssets("t:Model", new[] { ModelFolder }).Select(AssetDatabase.GUIDToAssetPath).Distinct().OrderBy(p => p).ToList();

        public static List<string> FindPrefabs() =>
            AssetDatabase.FindAssets("t:Prefab", new[] { PrefabFolder }).Select(AssetDatabase.GUIDToAssetPath).OrderBy(p => p).ToList();

        public static ModelKind KindOf(string path) =>
            path.StartsWith(ModelFolder + "/Buildings/", StringComparison.Ordinal) ? ModelKind.Building
            : path.StartsWith(ModelFolder + "/Characters/", StringComparison.Ordinal) ? ModelKind.Character : ModelKind.Other;

        /// <summary>Returns one line per problem; empty when every model and prefab is fine.</summary>
        public static List<string> Run()
        {
            var problems = new List<string>();
            foreach (string path in FindModels())
            {
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                problems.AddRange(CheckModel(model, KindOf(path)).Concat(CheckMaterials(model)).Concat(CheckImport((ModelImporter)AssetImporter.GetAtPath(path)))
                    .Select(p => path + ": " + p));
            }
            foreach (string path in FindPrefabs())
            {
                problems.AddRange(CheckLinks(AssetDatabase.LoadAssetAtPath<GameObject>(path)).Select(p => path + ": " + p));
            }
            return problems;
        }

        /// <summary>Size, direction, pivot, mesh, far version and colliders of one model.</summary>
        public static List<string> CheckModel(GameObject model, ModelKind kind)
        {
            var problems = new List<string>();
            Renderer[] all = model.GetComponentsInChildren<Renderer>(true);
            if (all.Length == 0)
            {
                problems.Add("has nothing to show (no renderer).");
                return problems;
            }
            foreach (Renderer r in all)
            {
                if (Quaternion.Angle(Quaternion.identity, r.transform.rotation) > 0.05f)
                {
                    problems.Add(r.name + " is turned (rotation must be 0; fix the export).");
                }
                if (Vector3.Distance(Vector3.one, r.transform.lossyScale) > 0.001f)
                {
                    problems.Add(r.name + " is scaled (scale must be 1; fix the export).");
                }
                Mesh mesh = MeshOf(r);
                if (mesh == null)
                {
                    problems.Add(r.name + " has no mesh.");
                }
                else if (!mesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord0))
                {
                    problems.Add(r.name + " has no texture coordinates.");
                }
            }
            if (model.GetComponentsInChildren<Collider>(true).Length > 0)
            {
                problems.Add("carries a collider (colliders belong to the game object, not to the model).");
            }

            var near = new List<Renderer>(all);
            var group = model.GetComponent<LODGroup>();
            if (group != null && group.lodCount > 1)
            {
                near = group.GetLODs()[0].renderers.Where(r => r != null).ToList();
            }
            else if (kind != ModelKind.Other)
            {
                problems.Add("has no far version (name the parts _LOD0 and _LOD1).");
            }

            Bounds b = BoundsOf(near[0]);
            near.ForEach(r => b.Encapsulate(BoundsOf(r)));
            if (kind != ModelKind.Other)
            {
                if (Mathf.Abs(b.min.y) > 0.02f)
                {
                    problems.Add("does not stand on the ground (lowest point " + b.min.y.ToString("0.00") + " m).");
                }
                if (Mathf.Abs(b.center.x) > 0.05f || Mathf.Abs(b.center.z) > 0.05f)
                {
                    problems.Add("pivot is not in the middle (off by " + b.center.x.ToString("0.00") + ", " + b.center.z.ToString("0.00") + " m).");
                }
                (int low, int high, int far) = kind == ModelKind.Building ? (5000, 10000, 2400) : (5000, 8000, 2400);
                long triangles = near.Sum(Triangles);
                if (triangles > high)
                {
                    problems.Add("has " + triangles + " triangles (at most " + high + ").");
                }
                if (group != null && group.lodCount > 1 && group.GetLODs()[1].renderers.Where(r => r != null).Sum(Triangles) > far)
                {
                    problems.Add("the far version has more than " + far + " triangles.");
                }
            }
            if (kind == ModelKind.Building && (b.size.y > 8f || b.size.x < 1f || b.size.z < 1f))
            {
                problems.Add("has an odd building size " + b.size.ToString("0.0") + " m (at most 8 m high).");
            }
            if (kind == ModelKind.Character)
            {
                if (b.size.y < 1.5f || b.size.y > 2.1f)
                {
                    problems.Add("is " + b.size.y.ToString("0.00") + " m tall (a person is 1.5 to 2.1 m).");
                }
                Transform foot = Bone(model, "LeftFoot"), toe = Bone(model, "LeftToeBase"), hand = Bone(model, "LeftHand");
                if (foot == null || toe == null || hand == null)
                {
                    problems.Add("has no usable skeleton (LeftFoot, LeftToeBase, LeftHand).");
                }
                else if (toe.position.z <= foot.position.z || hand.position.x >= 0f)
                {
                    problems.Add("looks the wrong way (the front must be +Z).");
                }
            }
            return problems;
        }

        /// <summary>Materials and textures of one model.</summary>
        public static List<string> CheckMaterials(GameObject model)
        {
            var problems = new List<string>();
            var materials = new HashSet<Material>();
            foreach (Renderer r in model.GetComponentsInChildren<Renderer>(true))
            {
                foreach (Material m in r.sharedMaterials)
                {
                    if (m == null)
                    {
                        problems.Add(r.name + " has an empty material slot.");
                    }
                    else
                    {
                        materials.Add(m);
                    }
                }
            }
            if (materials.Count > 2)
            {
                problems.Add("uses " + materials.Count + " materials (at most 2).");
            }
            foreach (Material m in materials)
            {
                if (!AssetDatabase.GetAssetPath(m).EndsWith(".mat", StringComparison.OrdinalIgnoreCase))
                {
                    problems.Add("uses the built-in material " + m.name + " (run Set Up Model Import).");
                    continue;
                }
                if (!m.shader.name.StartsWith("Universal Render Pipeline/", StringComparison.Ordinal) && m.shader.name != CharacterShader)
                {
                    problems.Add(m.name + " does not use a URP shader (" + m.shader.name + ").");
                }
                if (m.mainTexture == null)
                {
                    problems.Add(m.name + " has no colour texture.");
                }
                if (m.shader.name == CharacterShader && !HasAlpha(m.mainTexture))
                {
                    problems.Add(m.name + " would paint the whole body in the hard hat colour (its colour texture has no alpha; run split_helmet.py and Set Up Model Import).");
                }
                foreach (string property in m.GetTexturePropertyNames())
                {
                    Texture t = m.GetTexture(property);
                    if (t != null && AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(t)) is TextureImporter importer)
                    {
                        problems.AddRange(CheckTexture(t, importer, property));
                    }
                }
            }
            return problems;
        }

        private static bool HasAlpha(Texture t) =>
            t != null && AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(t)) is TextureImporter importer
            && importer.alphaSource == TextureImporterAlphaSource.FromInput && importer.DoesSourceTextureHaveAlpha();

        private static IEnumerable<string> CheckTexture(Texture t, TextureImporter importer, string property)
        {
            if (Mathf.Max(t.width, t.height) > MaxTextureSize || !Mathf.IsPowerOfTwo(t.width) || !Mathf.IsPowerOfTwo(t.height))
            {
                yield return t.name + " is " + t.width + " x " + t.height + " (at most " + MaxTextureSize + ", a power of two).";
            }
            bool normal = property == "_BumpMap", colour = property == "_BaseMap" || property == "_MainTex";
            if (normal != (importer.textureType == TextureImporterType.NormalMap))
            {
                yield return t.name + (normal ? " must be a normal map." : " must not be a normal map.");
            }
            if (!normal && importer.sRGBTexture != colour)
            {
                yield return t.name + " has the wrong colour setting (sRGB only for the colour texture).";
            }
            if (!importer.mipmapEnabled)
            {
                yield return t.name + " has no mip maps (it would flicker far away).";
            }
            if (!importer.GetPlatformTextureSettings("Android").overridden)
            {
                yield return t.name + " has no Android compression.";
            }
        }

        private static IEnumerable<string> CheckImport(ModelImporter importer)
        {
            if (importer.importCameras || importer.importLights) yield return "imports cameras or lights.";
            if (importer.addCollider) yield return "makes colliders at import.";
            if (importer.isReadable) yield return "keeps a second copy of the mesh in memory (Read/Write is on).";
            if (!Mathf.Approximately(importer.globalScale, 1f)) yield return "is resized at import (Scale Factor must be 1).";
        }

        /// <summary>Missing scripts, meshes and materials of a prefab or scene object.</summary>
        public static List<string> CheckLinks(GameObject prefab)
        {
            var problems = new List<string>();
            foreach (Transform t in prefab.GetComponentsInChildren<Transform>(true))
            {
                if (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject) > 0)
                {
                    problems.Add(t.name + " has a missing script.");
                }
                var r = t.GetComponent<Renderer>();
                if (r == null || !(r is MeshRenderer || r is SkinnedMeshRenderer))
                {
                    continue;
                }
                if (MeshOf(r) == null && t.GetComponent<TextMesh>() == null)
                {
                    problems.Add(t.name + " has no mesh.");
                }
                if (r.sharedMaterials.Length == 0 || r.sharedMaterials.Any(m => m == null))
                {
                    problems.Add(t.name + " has an empty material slot.");
                }
            }
            return problems;
        }

        private static Mesh MeshOf(Renderer r)
        {
            if (r is SkinnedMeshRenderer skin)
            {
                return skin.sharedMesh;
            }
            var filter = r.GetComponent<MeshFilter>();
            return filter != null ? filter.sharedMesh : null;
        }

        // A skinned renderer's own bounds follow its bones; the mesh itself says how big the model really is.
        private static Bounds BoundsOf(Renderer r)
        {
            return r is SkinnedMeshRenderer skin && skin.sharedMesh != null
                ? new Bounds(r.transform.TransformPoint(skin.sharedMesh.bounds.center), skin.sharedMesh.bounds.size) : r.bounds;
        }

        private static long Triangles(Renderer r)
        {
            Mesh mesh = MeshOf(r);
            long count = 0;
            for (int i = 0; mesh != null && i < mesh.subMeshCount; i++)
            {
                count += mesh.GetIndexCount(i) / 3;
            }
            return count;
        }

        private static Transform Bone(GameObject model, string name) =>
            model.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == name || t.name.EndsWith(":" + name, StringComparison.Ordinal));

        [MenuItem(MenuPath)]
        private static void RunFromMenu()
        {
            List<string> problems = Run();
            if (problems.Count == 0)
            {
                Debug.Log("[Art] " + FindModels().Count + " models and " + FindPrefabs().Count + " prefabs are fine.");
            }
            else
            {
                Debug.LogError("[Art] " + problems.Count + " problem(s) in models:\n" + string.Join("\n", problems));
            }
        }
    }
}
