using System.Collections.Generic;
using GoldMineFrontier.Processing;
using GoldMineFrontier.Vehicles;
using UnityEditor;
using UnityEngine;

namespace GoldMineFrontier.Editor
{
    /// <summary>
    /// Puts the bought machine models (STEP 118) into their prefabs: the dump truck and excavator models replace the temporary shapes under
    /// "Model" and get an <see cref="EquipmentMotion"/>; the crusher and gold plant models go next to the hidden temporary body, whose
    /// collider (taps) and nav volume stay. The crusher's flywheels become the turning part, the gold plant's furnace the tilting part.
    /// Colliders, nav settings and game components are not changed. Running it again changes nothing.
    /// Menu: Tools > Gold Mine Frontier > Set Up Equipment Models.
    /// (구매한 장비 모델을 프리팹에 넣음: 임시 모양을 바꾸고, 충돌체·내비·게임 부품은 그대로)
    /// </summary>
    public static class EquipmentModelSetup
    {
        private const string MenuPath = "Tools/Gold Mine Frontier/Set Up Equipment Models";
        public const string Models = ModelAudit.ModelFolder;
        public const string Prefabs = ModelAudit.PrefabFolder;

        public const string TruckPrefab = Prefabs + "/Vehicles/DumpTruck.prefab";
        public const string ExcavatorPrefab = Prefabs + "/Vehicles/Excavator.prefab";
        public const string CrusherPrefab = Prefabs + "/Processing/Crusher.prefab";
        public const string GoldPlantPrefab = Prefabs + "/Processing/GoldPlant.prefab";

        public const string TruckModel = Models + "/Vehicles/DumpTruck.fbx";
        public const string ExcavatorModel = Models + "/Vehicles/Excavator.fbx";
        public const string CrusherModel = Models + "/Processing/Crusher.fbx";
        public const string GoldPlantModel = Models + "/Processing/GoldPlant.fbx";

        [MenuItem(MenuPath)]
        private static void RunFromMenu()
        {
            List<string> changes = Run();
            Debug.Log(changes.Count == 0 ? "[EquipmentModelSetup] all set already" : "[EquipmentModelSetup] " + string.Join("; ", changes));
        }

        /// <summary>Sets up all four prefabs; returns what was changed (empty when all was right already).</summary>
        public static List<string> Run()
        {
            var changes = new List<string>();
            SetUpVehicle(TruckPrefab, TruckModel, changes);
            SetUpVehicle(ExcavatorPrefab, ExcavatorModel, changes);
            SetUpPlant(CrusherPrefab, CrusherModel, changes, (root, model) =>
            {
                Transform flywheels = Find(model.transform, "Flywheels");
                return Link(root.GetComponent<CrusherView>(), "_rotor", flywheels);
            });
            SetUpPlant(GoldPlantPrefab, GoldPlantModel, changes, (root, model) =>
            {
                var view = root.GetComponent<GoldPlantView>();
                Transform molten = Find(model.transform, "Molten");
                bool changed = Link(view, "_furnace", Find(model.transform, "Furnace"));
                changed |= Link(view, "_molten", molten != null ? molten.gameObject : null);
                return changed;
            });
            return changes;
        }

        private static void SetUpVehicle(string prefabPath, string modelPath, List<string> changes)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                bool changed = false;
                Transform holder = root.transform.Find("Model");
                if (holder == null)
                {
                    holder = new GameObject("Model").transform;
                    holder.SetParent(root.transform, false);
                    changed = true;
                }
                if (holder.localPosition != Vector3.zero || holder.localRotation != Quaternion.identity || holder.localScale != Vector3.one)
                {
                    holder.localPosition = Vector3.zero;
                    holder.localRotation = Quaternion.identity;
                    holder.localScale = Vector3.one;
                    changed = true;
                }
                GameObject model = EnsureModel(holder, modelPath, ref changed);
                if (model.GetComponent<EquipmentMotion>() == null)
                {
                    model.AddComponent<EquipmentMotion>();
                    changed = true;
                }
                if (changed)
                {
                    PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                    changes.Add(prefabPath + ": model " + modelPath);
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void SetUpPlant(string prefabPath, string modelPath, List<string> changes, System.Func<GameObject, GameObject, bool> link)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                bool changed = false;
                // the old turning part (temporary shapes) goes; the body keeps its collider and nav volume but is not drawn
                foreach (string old in new[] { "Rotor", "Drum" })
                {
                    Transform part = root.transform.Find(old);
                    if (part != null)
                    {
                        Object.DestroyImmediate(part.gameObject);
                        changed = true;
                    }
                }
                Transform body = root.transform.Find("Body");
                var bodyRenderer = body != null ? body.GetComponent<MeshRenderer>() : null;
                if (bodyRenderer != null && bodyRenderer.enabled)
                {
                    bodyRenderer.enabled = false;
                    changed = true;
                }
                GameObject model = EnsureModel(root.transform, modelPath, ref changed);
                changed |= link(root, model);
                if (changed)
                {
                    PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                    changes.Add(prefabPath + ": model " + modelPath);
                }
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        /// <summary>The model under parent (made from the FBX if missing); any other drawn child of a "Model" holder is removed.</summary>
        private static GameObject EnsureModel(Transform parent, string modelPath, ref bool changed)
        {
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            if (source == null)
            {
                throw new System.InvalidOperationException("model missing: " + modelPath);
            }
            GameObject model = null;
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                GameObject child = parent.GetChild(i).gameObject;
                if (PrefabUtility.GetCorrespondingObjectFromSource(child) == source)
                {
                    model = child;
                }
                else if (parent.name == "Model")
                {
                    Object.DestroyImmediate(child); // the temporary shapes
                    changed = true;
                }
            }
            if (model == null)
            {
                model = (GameObject)PrefabUtility.InstantiatePrefab(source, parent);
                model.transform.localPosition = Vector3.zero;
                model.transform.localRotation = Quaternion.identity;
                model.transform.localScale = Vector3.one;
                changed = true;
            }
            return model;
        }

        private static Transform Find(Transform root, string name)
        {
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == name)
                {
                    return t;
                }
            }
            return null;
        }

        private static bool Link(Component view, string field, Object value)
        {
            if (view == null || value == null)
            {
                throw new System.InvalidOperationException("cannot link " + field);
            }
            var so = new SerializedObject(view);
            SerializedProperty property = so.FindProperty(field);
            if (property.objectReferenceValue == value)
            {
                return false;
            }
            property.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
            return true;
        }
    }
}
