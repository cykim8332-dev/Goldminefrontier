using System.Collections.Generic;
using System.Linq;
using GoldMineFrontier.Mining;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace GoldMineFrontier.Editor
{
    /// <summary>
    /// Puts the STEP 119-A models into the mine: the ore storage, guard post and fuel tank models stand next to the hidden temporary body
    /// of their building in the TestMine scene (front to the camera, like the gold vault), and the ore vein model replaces the look of the
    /// grey rock in the vein prefab and in every vein of the scene, scaled to that vein's rock. Gold streaks show only on a gold-rich vein
    /// (at least <see cref="RichGradeGramsPerTon"/>). Colliders, nav volumes, the rock (whose size marks the build grid) and game components
    /// stay as they are; only drawing changes. Running it again changes nothing.
    /// Menu: Tools > Gold Mine Frontier > Set Up Site Models.
    /// (광석 저장소·경비 초소·연료 탱크·광맥 모델을 장면과 광맥 프리팹에 넣음: 그리기만 바뀌고 충돌체·내비·게임 부품은 그대로)
    /// </summary>
    public static class SiteModelSetup
    {
        private const string MenuPath = "Tools/Gold Mine Frontier/Set Up Site Models";
        public const string ScenePath = "Assets/_Game/Scenes/TestMine.unity";
        public const string VeinPrefab = ModelAudit.PrefabFolder + "/Mining/OreVein.prefab";
        public const string VeinModel = ModelAudit.ModelFolder + "/Mining/OreVein.fbx";

        /// <summary>A vein with at least this much gold (g/t) shows gold streaks (a look rule only; mining is unchanged).</summary>
        public const float RichGradeGramsPerTon = 8f;

        /// <summary>Name of the drawn model under a building or vein.</summary>
        public const string ModelName = "Model";

        /// <summary>Scene building name → its model.</summary>
        public static readonly IReadOnlyDictionary<string, string> Buildings = new Dictionary<string, string>
        {
            { "OreStorage", ModelAudit.ModelFolder + "/Buildings/OreStorage.fbx" },
            { "GuardPost", ModelAudit.ModelFolder + "/Buildings/GuardPost.fbx" },
            { "FuelTank", ModelAudit.ModelFolder + "/Buildings/FuelTank.fbx" },
        };

        [MenuItem(MenuPath)]
        private static void RunFromMenu()
        {
            List<string> changes = Run();
            Debug.Log(changes.Count == 0 ? "[SiteModelSetup] all set already" : "[SiteModelSetup] " + string.Join("; ", changes));
        }

        /// <summary>Sets up the vein prefab and the TestMine scene (it must be open); returns what was changed.</summary>
        public static List<string> Run()
        {
            Scene scene = SceneManager.GetSceneByPath(ScenePath);
            if (!scene.IsValid() || !scene.isLoaded)
            {
                throw new System.InvalidOperationException("Open " + ScenePath + " first.");
            }
            var changes = new List<string>();
            SetUpVeinPrefab(changes);
            bool sceneChanged = false;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (PlacedBuildingName building in Named(root))
                {
                    sceneChanged |= SetUpBuilding(building.Transform, Buildings[building.Name], changes);
                }
                foreach (OreVeinView vein in root.GetComponentsInChildren<OreVeinView>(true))
                {
                    sceneChanged |= SetUpVein(vein.transform, Rich(vein), changes);
                }
            }
            if (sceneChanged)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
            return changes;
        }

        /// <summary>True when the vein's card has enough gold for the streaks.</summary>
        public static bool Rich(OreVeinView vein) =>
            vein.Definition != null && vein.Definition.GoldGradeGramsPerTon >= RichGradeGramsPerTon;

        private struct PlacedBuildingName
        {
            public Transform Transform;
            public string Name;
        }

        // The original buildings of the scene (copies made while playing carry an id in their name and are not touched).
        private static IEnumerable<PlacedBuildingName> Named(GameObject root)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (Buildings.ContainsKey(t.name) && t.parent != null && t.parent.name == "Buildings")
                {
                    yield return new PlacedBuildingName { Transform = t, Name = t.name };
                }
            }
        }

        private static bool SetUpBuilding(Transform building, string modelPath, List<string> changes)
        {
            bool changed = false;
            Transform body = building.Find("Body");
            var bodyRenderer = body != null ? body.GetComponent<MeshRenderer>() : null;
            if (bodyRenderer == null)
            {
                throw new System.InvalidOperationException(building.name + " has no Body to hide.");
            }
            if (bodyRenderer.enabled)
            {
                bodyRenderer.enabled = false;   // its collider (taps) and nav volume stay
                changed = true;
            }
            GameObject model = EnsureModel(building, modelPath, ref changed);
            changed |= Place(model.transform, Vector3.zero, Quaternion.Euler(0f, 180f, 0f), Vector3.one);
            if (changed)
            {
                changes.Add(building.name + ": model " + modelPath);
            }
            return changed;
        }

        private static void SetUpVeinPrefab(List<string> changes)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(VeinPrefab);
            try
            {
                if (SetUpVein(root.transform, false, changes))
                {
                    PrefabUtility.SaveAsPrefabAsset(root, VeinPrefab);
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static bool SetUpVein(Transform vein, bool rich, List<string> changes)
        {
            bool changed = false;
            Transform rock = vein.Find("Rock");
            var rockRenderer = rock != null ? rock.GetComponent<MeshRenderer>() : null;
            var rockMesh = rock != null ? rock.GetComponent<MeshFilter>() : null;
            if (rockRenderer == null || rockMesh == null || rockMesh.sharedMesh == null)
            {
                throw new System.InvalidOperationException(vein.name + " has no Rock to fit the model to.");
            }
            if (rockRenderer.enabled)
            {
                rockRenderer.enabled = false;   // still there: its collider is tapped and its size marks the grid
                changed = true;
            }
            GameObject model = EnsureModel(vein, VeinModel, ref changed);
            Fit(rock, model.transform, out Vector3 position, out Vector3 scale);
            changed |= Place(model.transform, position, Quaternion.identity, scale);
            foreach (Transform part in model.GetComponentsInChildren<Transform>(true))
            {
                if (part.name.StartsWith("OreVeinGold_") && part.gameObject.activeSelf != rich)
                {
                    part.gameObject.SetActive(rich);
                    changed = true;
                }
            }
            if (changed)
            {
                changes.Add(vein.name + ": vein model" + (rich ? " (gold-rich)" : ""));
            }
            return changed;
        }

        /// <summary>Where the vein model goes and how big, so its rock covers the old grey rock (footprint) and reaches its top.</summary>
        public static void Fit(Transform rock, Transform model, out Vector3 position, out Vector3 scale)
        {
            Bounds mesh = rock.GetComponent<MeshFilter>().sharedMesh.bounds;
            Vector3 size = Vector3.Scale(mesh.size, rock.localScale);
            Vector3 center = rock.localPosition + Vector3.Scale(mesh.center, rock.localScale);
            Bounds own = ModelBounds(model);
            scale = new Vector3(size.x / own.size.x, (center.y + size.y / 2f) / own.max.y, size.z / own.size.z);
            position = new Vector3(center.x - own.center.x * scale.x, 0f, center.z - own.center.z * scale.z);
        }

        // Size of the model's close rock (gold streaks and far version left out), in the model's own space at scale 1.
        private static Bounds ModelBounds(Transform model)
        {
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(VeinModel);
            MeshFilter rock = source.GetComponentsInChildren<MeshFilter>(true).First(f => f.name == "OreVein_LOD0");
            Bounds b = rock.sharedMesh.bounds;
            Vector3 offset = rock.transform.localPosition;
            return new Bounds(b.center + offset, b.size);
        }

        private static bool Place(Transform t, Vector3 position, Quaternion rotation, Vector3 scale)
        {
            if ((t.localPosition - position).sqrMagnitude < 1e-8f && Quaternion.Angle(t.localRotation, rotation) < 0.01f
                && (t.localScale - scale).sqrMagnitude < 1e-8f)
            {
                return false;
            }
            t.localPosition = position;
            t.localRotation = rotation;
            t.localScale = scale;
            return true;
        }

        /// <summary>The model under parent, named "Model" (made from the FBX if missing).</summary>
        private static GameObject EnsureModel(Transform parent, string modelPath, ref bool changed)
        {
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            if (source == null)
            {
                throw new System.InvalidOperationException("model missing: " + modelPath);
            }
            foreach (Transform child in parent)
            {
                if (PrefabUtility.GetCorrespondingObjectFromOriginalSource(child.gameObject) == source)
                {
                    if (child.name != ModelName)
                    {
                        child.name = ModelName;
                        changed = true;
                    }
                    return child.gameObject;
                }
            }
            var model = (GameObject)PrefabUtility.InstantiatePrefab(source, parent);
            model.name = ModelName;
            changed = true;
            return model;
        }
    }
}
