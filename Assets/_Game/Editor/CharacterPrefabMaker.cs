using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace GoldMineFrontier.Editor
{
    /// <summary>
    /// Makes Prefabs/Characters/&lt;Name&gt;Model from a character model (STEP 114): arms lowered from the model's spread pose into a calm
    /// standing pose, the distances for the far version and, once AC_Character exists, the animations of STEP 116.
    /// Menu: Tools > Gold Mine Frontier > Make Character Prefabs (existing prefabs are kept).
    /// (캐릭터 모델로 게임용 프리팹을 만듦: 팔을 내린 선 자세, 먼 모양 거리)
    /// </summary>
    public static class CharacterPrefabMaker
    {
        public const string PrefabFolder = "Assets/_Game/Prefabs/Characters";
        private const string MenuPath = "Tools/Gold Mine Frontier/Make Character Prefabs";

        public static string PrefabPath(string name) => PrefabFolder + "/" + name + "Model.prefab";

        public static GameObject Make(string modelPath)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(modelPath);
            var made = (GameObject)PrefabUtility.InstantiatePrefab(model);
            try
            {
                StandCalmly(made);
                CharacterAnimationSetup.AttachIfReady(made, modelPath);
                LODGroup group = made.GetComponent<LODGroup>();
                LOD[] lods = group.GetLODs();
                lods[0].screenRelativeTransitionHeight = 0.05f;
                lods[1].screenRelativeTransitionHeight = 0.002f;
                group.SetLODs(lods);
                if (!AssetDatabase.IsValidFolder(PrefabFolder))
                {
                    AssetDatabase.CreateFolder("Assets/_Game/Prefabs", "Characters");
                }
                return PrefabUtility.SaveAsPrefabAsset(made, PrefabPath(Path.GetFileNameWithoutExtension(modelPath)));
            }
            finally
            {
                Object.DestroyImmediate(made);
            }
        }

        /// <summary>Turns the arms down beside the body, elbows a little bent.</summary>
        public static void StandCalmly(GameObject character)
        {
            foreach (string side in new[] { "Left", "Right" })
            {
                float outwards = side == "Left" ? -1f : 1f;
                Point(character, side + "Arm", side + "ForeArm", new Vector3(outwards * 0.30f, -1f, -0.04f));
                Point(character, side + "ForeArm", side + "Hand", new Vector3(outwards * 0.14f, -1f, 0.22f));
            }
        }

        private static void Point(GameObject character, string bone, string next, Vector3 direction)
        {
            Transform from = Bone(character, bone), to = Bone(character, next);
            if (from != null && to != null)
            {
                from.rotation = Quaternion.FromToRotation(to.position - from.position, direction) * from.rotation;
            }
        }

        public static Transform Bone(GameObject character, string name) =>
            character.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == name || t.name.EndsWith(":" + name));

        [MenuItem(MenuPath)]
        private static void RunFromMenu()
        {
            List<string> made = ModelAudit.FindModels().Where(p => ModelAudit.KindOf(p) == ModelKind.Character)
                .Where(p => AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath(Path.GetFileNameWithoutExtension(p))) == null)
                .Select(p => Make(p).name).ToList();
            Debug.Log("[Art] Character prefabs made: " + (made.Count == 0 ? "none (all there already)." : string.Join(", ", made)));
        }
    }
}
