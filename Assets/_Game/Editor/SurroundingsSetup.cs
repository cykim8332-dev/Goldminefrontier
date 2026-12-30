using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GoldMineFrontier.Vehicles;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GoldMineFrontier.Editor
{
    /// <summary>
    /// Dresses the TestMine scene (STEP 119-B, developer decisions): dirt on the ground, gravel on the truck road and the test yard, a log
    /// fence with yellow posts in place of the drawn yellow walls (their colliders stay), the mountain ring and the trees, rocks, stumps
    /// and logs of ArtSource/Environment/layout.json outside the fence, the scale boxes switched off (not deleted), warm sunlight and a
    /// light haze. Nothing here has a collider, so taps, the walkable map and the build grid stay as they were. Running it again changes
    /// nothing. Menu: Tools > Gold Mine Frontier > Set Up Surroundings (with TestMine open).
    /// (광산 둘레 꾸미기: 땅·길·울타리·산자락·나무·바위·조명. 충돌체가 없어 게임은 그대로, 다시 실행해도 바뀌는 것 없음)
    /// </summary>
    public static class SurroundingsSetup
    {
        private const string MenuPath = "Tools/Gold Mine Frontier/Set Up Surroundings";
        public const string ScenePath = SiteModelSetup.ScenePath;
        public const string ModelFolder = ModelAudit.ModelFolder + "/Environment";
        public const string TextureFolder = "Assets/_Game/Art/Textures/Environment";
        public const string MaterialFolder = "Assets/_Game/Art/Materials/Environment";
        public const string LayoutPath = "ArtSource/Environment/layout.json";

        public const string GroundMaterial = MaterialFolder + "/M_Ground.mat";
        public const string RoadMaterial = MaterialFolder + "/M_Road.mat";
        public const string YardMaterial = MaterialFolder + "/M_GravelYard.mat";

        /// <summary>One repeat of the dirt and gravel textures, in metres.</summary>
        public const float TileMeters = 8f;

        /// <summary>Trees and rocks are pushed this far into the slope so no gap shows under them.</summary>
        public const float SinkMeters = 0.08f;

        /// <summary>The scale boxes switched off by the developer's decision (kept for tests that switch them on).</summary>
        public static readonly string[] HiddenScaleBoxes = { "DumpTruck_2.6x3x7m", "Excavator_3x3.2x5m" };

        public static readonly Color SunColour = new Color(1f, 0.94f, 0.84f);
        public const float SunIntensity = 1.35f;
        public static readonly Color HazeColour = new Color(0.70f, 0.76f, 0.84f);
        public const float FogStart = 150f;
        public const float FogEnd = 340f;

        [Serializable]
        private class Layout
        {
            public Item[] items = Array.Empty<Item>();
        }

        [Serializable]
        private class Item
        {
            public string model = "";
            public float x, y, z, turn, scale = 1f;
        }

        [MenuItem(MenuPath)]
        private static void RunFromMenu()
        {
            List<string> changes = Run();
            Debug.Log(changes.Count == 0 ? "[SurroundingsSetup] all set already" : "[SurroundingsSetup] " + string.Join("; ", changes));
        }

        /// <summary>Sets up textures, materials and the open TestMine scene; returns what was changed.</summary>
        public static List<string> Run()
        {
            Scene scene = SceneManager.GetSceneByPath(ScenePath);
            if (!scene.IsValid() || !scene.isLoaded)
            {
                throw new InvalidOperationException("Open " + ScenePath + " first.");
            }
            var changes = new List<string>();
            foreach (string tile in new[] { "T_Dirt", "T_Gravel", "T_Rock", "T_Snow" })
            {
                SetUpTileTexture(TextureFolder + "/" + tile + "_BaseColor.png", false, changes);
                SetUpTileTexture(TextureFolder + "/" + tile + "_Normal.png", true, changes);
            }
            // the slopes' materials are made first, so the mountain model links to them (8 m per repeat, laid from above)
            TileMaterial(ModelFolder + "/M_SlopeRock.mat", "T_Rock", Vector2.one, changes);
            TileMaterial(ModelFolder + "/M_SlopeSnow.mat", "T_Snow", Vector2.one, changes);
            foreach (string model in AssetDatabase.FindAssets("t:Model", new[] { ModelFolder }).Select(AssetDatabase.GUIDToAssetPath))
            {
                changes.AddRange(ModelImportSetup.Apply(model));
            }
            Material ground = TileMaterial(GroundMaterial, "T_Dirt", new Vector2(100f / TileMeters, 100f / TileMeters), changes);
            Material road = TileMaterial(RoadMaterial, "T_Gravel", Vector2.one, changes);
            Material yard = TileMaterial(YardMaterial, "T_Gravel", new Vector2(16f / TileMeters, 12f / TileMeters), changes);
            var nature = AssetDatabase.LoadAssetAtPath<Material>(ModelFolder + "/M_Nature.mat");
            if (nature != null && !nature.enableInstancing)
            {
                nature.enableInstancing = true;   // many trees and rocks of the same shape: drawn together
                EditorUtility.SetDirty(nature);
                changes.Add("M_Nature instancing");
            }

            bool sceneChanged = false;
            Transform map = Find(scene, "TestMine/Map");
            sceneChanged |= SetMaterial(map.Find("Ground"), ground, changes);
            sceneChanged |= SetMaterial(map.Find("TestSpace"), yard, changes);
            TruckRoute route = Find(scene, "TestMine").GetComponentInChildren<TruckRoute>(true);
            sceneChanged |= SetField(route, "_roadMaterial", road, changes);
            Transform scaleBoxes = Find(scene, "TestMine/ScaleReference");
            foreach (string name in HiddenScaleBoxes)
            {
                GameObject box = scaleBoxes.Find(name).gameObject;
                if (box.activeSelf)
                {
                    box.SetActive(false);
                    sceneChanged = true;
                    changes.Add(name + " off");
                }
            }
            sceneChanged |= SetUpFence(map, changes);
            sceneChanged |= SetUpSurroundings(map, changes);
            sceneChanged |= SetUpLight(scene, changes);
            if (sceneChanged)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
            AssetDatabase.SaveAssets();
            return changes;
        }

        private static Transform Find(Scene scene, string path)
        {
            string[] parts = path.Split('/');
            GameObject root = scene.GetRootGameObjects().First(g => g.name == parts[0]);
            Transform t = root.transform;
            foreach (string part in parts.Skip(1))
            {
                t = t.Find(part) ?? throw new InvalidOperationException("missing " + path);
            }
            return t;
        }

        private static void SetUpTileTexture(string path, bool normal, List<string> changes)
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(path) ?? throw new InvalidOperationException("missing " + path);
            TextureImporterPlatformSettings android = importer.GetPlatformTextureSettings("Android");
            // same rule as ModelImportSetup: bump maps a little sharper (5x5), colour 6x6
            TextureImporterFormat format = normal ? TextureImporterFormat.ASTC_5x5 : TextureImporterFormat.ASTC_6x6;
            bool right = importer.textureType == (normal ? TextureImporterType.NormalMap : TextureImporterType.Default)
                && importer.wrapMode == TextureWrapMode.Repeat && importer.maxTextureSize == 1024
                && android.overridden && android.format == format && android.maxTextureSize == 1024;
            if (right)
            {
                return;
            }
            importer.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            importer.sRGBTexture = !normal;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.maxTextureSize = 1024;
            importer.mipmapEnabled = true;
            android.overridden = true;
            android.format = format;
            android.maxTextureSize = 1024;
            importer.SetPlatformTextureSettings(android);
            importer.SaveAndReimport();
            changes.Add(Path.GetFileName(path) + " import");
        }

        private static Material TileMaterial(string path, string texture, Vector2 tiling, List<string> changes)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
                changes.Add(Path.GetFileName(path) + " made");
            }
            var colour = AssetDatabase.LoadAssetAtPath<Texture2D>(TextureFolder + "/" + texture + "_BaseColor.png");
            var normal = AssetDatabase.LoadAssetAtPath<Texture2D>(TextureFolder + "/" + texture + "_Normal.png");
            bool changed = false;
            if (material.GetTexture("_BaseMap") != colour) { material.SetTexture("_BaseMap", colour); changed = true; }
            if (material.GetTexture("_BumpMap") != normal) { material.SetTexture("_BumpMap", normal); material.EnableKeyword("_NORMALMAP"); changed = true; }
            if (material.GetTextureScale("_BaseMap") != tiling) { material.SetTextureScale("_BaseMap", tiling); changed = true; }
            if (Mathf.Abs(material.GetFloat("_Smoothness") - 0.12f) > 0.001f) { material.SetFloat("_Smoothness", 0.12f); changed = true; }
            if (material.GetColor("_BaseColor") != Color.white) { material.SetColor("_BaseColor", Color.white); changed = true; }
            if (changed)
            {
                EditorUtility.SetDirty(material);
                changes.Add(Path.GetFileName(path));
            }
            return material;
        }

        private static bool SetMaterial(Transform t, Material material, List<string> changes)
        {
            var r = t.GetComponent<Renderer>();
            if (r.sharedMaterial == material)
            {
                return false;
            }
            r.sharedMaterial = material;
            changes.Add(t.name + " material");
            return true;
        }

        private static bool SetField(UnityEngine.Object target, string field, UnityEngine.Object value, List<string> changes)
        {
            var so = new SerializedObject(target);
            SerializedProperty p = so.FindProperty(field);
            if (p.objectReferenceValue == value)
            {
                return false;
            }
            p.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
            changes.Add(target.name + "." + field);
            return true;
        }

        // The drawn yellow walls go; the walls themselves (colliders, size) stay. One fence side model is used four times.
        private static bool SetUpFence(Transform map, List<string> changes)
        {
            bool changed = false;
            foreach (Transform wall in map.Find("Boundary"))
            {
                var r = wall.GetComponent<MeshRenderer>();
                if (r.enabled)
                {
                    r.enabled = false;
                    changed = true;
                }
            }
            Transform fence = Holder(map, "BoundaryFence", ref changed);
            var source = Model("Fence");
            var sides = new (string name, Vector3 at, float turn)[]
            {
                ("North", new Vector3(0f, 0f, 30f), 0f), ("South", new Vector3(0f, 0f, -30f), 180f),
                ("East", new Vector3(30f, 0f, 0f), 90f), ("West", new Vector3(-30f, 0f, 0f), 270f),
            };
            foreach (var side in sides)
            {
                changed |= Place(fence, "Fence_" + side.name, source, side.at, side.turn, 1f);
            }
            if (changed)
            {
                changes.Add("fence");
            }
            return changed;
        }

        private static bool SetUpSurroundings(Transform map, List<string> changes)
        {
            bool changed = false;
            Transform holder = Holder(map, "Surroundings", ref changed);
            changed |= Place(holder, "Mountains", Model("Mountains"), Vector3.zero, 0f, 1f);
            if (!File.Exists(LayoutPath))
            {
                throw new InvalidOperationException("missing " + LayoutPath);
            }
            Layout layout = JsonUtility.FromJson<Layout>(File.ReadAllText(LayoutPath));
            var wanted = new HashSet<string> { "Mountains" };
            // each tree, rock, stump and log stands on the slope surface itself, measured with a collider that exists only meanwhile
            MeshFilter slopes = holder.Find("Mountains").GetComponentInChildren<MeshFilter>();
            var surface = slopes.gameObject.AddComponent<MeshCollider>();
            try
            {
                for (int i = 0; i < layout.items.Length; i++)
                {
                    Item item = layout.items[i];
                    string name = item.model + "_" + i.ToString("000");
                    wanted.Add(name);
                    // Blender (x, y) on the ground arrives in Unity as (-x, -y): the exporter turns the model the same way
                    var at = new Vector3(-item.x, item.y, -item.z);
                    if (surface.Raycast(new Ray(new Vector3(at.x, 200f, at.z), Vector3.down), out RaycastHit hit, 400f))
                    {
                        at.y = (float)Math.Round(hit.point.y - SinkMeters, 3);
                    }
                    changed |= Place(holder, name, Model(item.model), at, item.turn, item.scale);
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(surface);
            }
            for (int i = holder.childCount - 1; i >= 0; i--)
            {
                if (!wanted.Contains(holder.GetChild(i).name))
                {
                    UnityEngine.Object.DestroyImmediate(holder.GetChild(i).gameObject);   // a place no longer in the layout
                    changed = true;
                }
            }
            if (changed)
            {
                changes.Add("surroundings (" + layout.items.Length + " items)");
            }
            return changed;
        }

        private static bool SetUpLight(Scene scene, List<string> changes)
        {
            bool changed = false;
            Light sun = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Light>(true)).First(l => l.type == LightType.Directional);
            if (sun.color != SunColour || Mathf.Abs(sun.intensity - SunIntensity) > 0.001f)
            {
                sun.color = SunColour;
                sun.intensity = SunIntensity;
                EditorUtility.SetDirty(sun);
                changed = true;
            }
            if (!RenderSettings.fog || RenderSettings.fogMode != FogMode.Linear || RenderSettings.fogColor != HazeColour
                || Mathf.Abs(RenderSettings.fogStartDistance - FogStart) > 0.01f || Mathf.Abs(RenderSettings.fogEndDistance - FogEnd) > 0.01f)
            {
                RenderSettings.fog = true;              // far mountains fade a little into the sky
                RenderSettings.fogMode = FogMode.Linear;
                RenderSettings.fogColor = HazeColour;
                RenderSettings.fogStartDistance = FogStart;
                RenderSettings.fogEndDistance = FogEnd;
                changed = true;
            }
            if (changed)
            {
                changes.Add("sunlight and haze");
            }
            return changed;
        }

        private static GameObject Model(string name) =>
            AssetDatabase.LoadAssetAtPath<GameObject>(ModelFolder + "/" + name + ".fbx") ?? throw new InvalidOperationException("missing model " + name);

        private static Transform Holder(Transform parent, string name, ref bool changed)
        {
            Transform t = parent.Find(name);
            if (t == null)
            {
                t = new GameObject(name).transform;
                t.SetParent(parent, false);
                changed = true;
            }
            return t;
        }

        // One model instance under the holder, by name; made, replaced (other model) or moved as needed. Static so it is drawn in batches.
        private static bool Place(Transform holder, string name, GameObject source, Vector3 at, float turn, float scale)
        {
            bool changed = false;
            Transform t = holder.Find(name);
            if (t != null && PrefabUtility.GetCorrespondingObjectFromOriginalSource(t.gameObject) != source)
            {
                UnityEngine.Object.DestroyImmediate(t.gameObject);
                t = null;
            }
            if (t == null)
            {
                t = ((GameObject)PrefabUtility.InstantiatePrefab(source, holder)).transform;
                t.name = name;
                changed = true;
            }
            Quaternion rotation = Quaternion.Euler(0f, turn, 0f);
            Vector3 size = Vector3.one * scale;
            if ((t.localPosition - at).sqrMagnitude > 1e-6f || Quaternion.Angle(t.localRotation, rotation) > 0.01f || (t.localScale - size).sqrMagnitude > 1e-6f)
            {
                t.localPosition = at;
                t.localRotation = rotation;
                t.localScale = size;
                changed = true;
            }
            foreach (Transform part in t.GetComponentsInChildren<Transform>(true))
            {
                const StaticEditorFlags flags = StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic;
                if (GameObjectUtility.GetStaticEditorFlags(part.gameObject) != flags)
                {
                    GameObjectUtility.SetStaticEditorFlags(part.gameObject, flags);
                    changed = true;
                }
            }
            return changed;
        }
    }
}
