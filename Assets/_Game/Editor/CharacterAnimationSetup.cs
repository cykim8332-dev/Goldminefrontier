using System.Collections.Generic;
using System.IO;
using System.Linq;
using GoldMineFrontier.AI;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace GoldMineFrontier.Editor
{
    /// <summary>
    /// Standing, walking and running for every person (STEP 116, developer decision: the Mixamo clips Breathing Idle, Walking and
    /// Running, shared by men and women, no root motion). The clips A_Idle/A_Walk/A_Run are set up as Humanoid loops in place, their
    /// ground speeds are measured on a person, AC_Character blends them by the speed CharacterMotion measures, and every character
    /// prefab gets the Animator and CharacterMotion. Menu: Tools > Gold Mine Frontier > Set Up Character Animation.
    /// (사람 모두의 대기·걷기·달리기: 클립 설정, 속도 측정, 동작 조절기, 프리팹 연결)
    /// </summary>
    public static class CharacterAnimationSetup
    {
        public const string Folder = "Assets/_Game/Art/Animations/Characters";
        public const string ControllerPath = Folder + "/AC_Character.controller";
        public const string MoveState = "Move";
        public const string ReferenceModel = ModelAudit.ModelFolder + "/Characters/RookieMiner.fbx";
        public static readonly string[] ClipNames = { "Idle", "Walk", "Run" };
        private const string MenuPath = "Tools/Gold Mine Frontier/Set Up Character Animation";

        public static string ClipPath(string name) => Folder + "/A_" + name + ".fbx";

        public static AnimationClip Clip(string name) =>
            AssetDatabase.LoadAllAssetsAtPath(ClipPath(name)).OfType<AnimationClip>().FirstOrDefault(c => c.name == name);

        /// <summary>Does it all; returns what was done.</summary>
        public static List<string> Run()
        {
            var done = new List<string>();
            foreach (string name in ClipNames)
            {
                if (SetUpClip(name)) done.Add("A_" + name);
            }
            float walk = MeasureGroundSpeed(ReferenceModel, Clip("Walk"));
            float run = MeasureGroundSpeed(ReferenceModel, Clip("Run"));
            done.Add(string.Format("speeds walk {0:F2} run {1:F2} m/s", walk, run));
            AnimatorController controller = MakeController(walk, run);
            foreach (string path in ModelAudit.FindModels().Where(p => ModelAudit.KindOf(p) == ModelKind.Character))
            {
                string prefab = CharacterPrefabMaker.PrefabPath(Path.GetFileNameWithoutExtension(path));
                if (AssetDatabase.LoadAssetAtPath<GameObject>(prefab) == null)
                {
                    continue;
                }
                GameObject root = PrefabUtility.LoadPrefabContents(prefab);
                try
                {
                    Attach(root, path, controller, run);
                    PrefabUtility.SaveAsPrefabAsset(root, prefab);
                    done.Add(Path.GetFileNameWithoutExtension(prefab));
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }
            return done;
        }

        /// <summary>A Humanoid loop that stays in place, without materials; true when something was changed.</summary>
        public static bool SetUpClip(string name)
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath(ClipPath(name));
            ModelImporterClipAnimation[] clips = importer.clipAnimations.Length > 0 ? importer.clipAnimations : importer.defaultClipAnimations;
            bool right = importer.animationType == ModelImporterAnimationType.Human
                && importer.avatarSetup == ModelImporterAvatarSetup.CreateFromThisModel
                && importer.materialImportMode == ModelImporterMaterialImportMode.None
                && !importer.importCameras && !importer.importLights
                && clips.Length == 1 && clips[0].name == name && clips[0].loopTime && clips[0].loopPose
                && clips[0].lockRootRotation && clips[0].lockRootHeightY && clips[0].lockRootPositionXZ;
            if (right)
            {
                return false;
            }
            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.materialImportMode = ModelImporterMaterialImportMode.None;
            importer.importCameras = false;
            importer.importLights = false;
            ModelImporterClipAnimation clip = importer.defaultClipAnimations[0];
            clip.name = name;
            clip.loopTime = true;
            clip.loopPose = true;
            clip.lockRootRotation = true;          // "Bake Into Pose": the body turns and moves only with the game's movement
            clip.lockRootHeightY = true;
            clip.lockRootPositionXZ = true;
            clip.keepOriginalOrientation = true;
            clip.keepOriginalPositionY = true;
            clip.keepOriginalPositionXZ = true;
            importer.clipAnimations = new[] { clip };
            importer.SaveAndReimport();
            return true;
        }

        /// <summary>
        /// How fast the ground passes under the feet when a clip plays on a person, metres per second: the backward speed of the
        /// lower foot while it is on the ground (the clips walk in place, so a planted foot moves back at the walking speed).
        /// </summary>
        public static float MeasureGroundSpeed(string modelPath, AnimationClip clip)
        {
            var person = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(modelPath));
            try
            {
                Animator animator = person.GetComponent<Animator>();
                if (animator == null) animator = person.AddComponent<Animator>();
                animator.avatar = AvatarOf(modelPath);
                Transform left = animator.GetBoneTransform(HumanBodyBones.LeftFoot), right = animator.GetBoneTransform(HumanBodyBones.RightFoot);
                const int samples = 240;
                float dt = clip.length / samples;
                var l = new Vector3[samples + 1];
                var r = new Vector3[samples + 1];
                for (int i = 0; i <= samples; i++)
                {
                    clip.SampleAnimation(person, dt * i);
                    l[i] = left.position;
                    r[i] = right.position;
                }
                float lowL = l.Min(p => p.y), lowR = r.Min(p => p.y);
                double sum = 0;
                int count = 0;
                for (int i = 0; i < samples; i++)
                {
                    float heightL = l[i].y - lowL, heightR = r[i].y - lowR;
                    if (Mathf.Min(heightL, heightR) > 0.03f)
                    {
                        continue;                      // both feet in the air (running)
                    }
                    Vector3[] foot = heightL < heightR ? l : r;
                    sum += -(foot[i + 1].z - foot[i].z) / dt;
                    count++;
                }
                return count == 0 ? 0f : (float)(sum / count);
            }
            finally
            {
                Object.DestroyImmediate(person);
            }
        }

        public static Avatar AvatarOf(string modelPath) => AssetDatabase.LoadAllAssetsAtPath(modelPath).OfType<Avatar>().FirstOrDefault();

        /// <summary>AC_Character: one state "Move" blending Idle (0), Walk and Run by Speed at their own ground speeds; Pace speeds the steps.</summary>
        public static AnimatorController MakeController(float walkSpeed, float runSpeed)
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath)
                ?? AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            foreach (string parameter in new[] { CharacterMotion.SpeedParameter, CharacterMotion.PaceParameter })
            {
                if (controller.parameters.All(p => p.name != parameter))
                {
                    controller.AddParameter(parameter, AnimatorControllerParameterType.Float);
                }
            }
            AnimatorControllerParameter[] parameters = controller.parameters;
            foreach (AnimatorControllerParameter p in parameters)
            {
                p.defaultFloat = p.name == CharacterMotion.PaceParameter ? 1f : 0f;
            }
            controller.parameters = parameters;

            AnimatorStateMachine machine = controller.layers[0].stateMachine;
            AnimatorState state = machine.states.Select(s => s.state).FirstOrDefault(s => s.name == MoveState);
            if (state == null)
            {
                state = controller.CreateBlendTreeInController(MoveState, out BlendTree _, 0);
            }
            var tree = state.motion as BlendTree;
            if (tree == null)
            {
                tree = new BlendTree { name = MoveState, hideFlags = HideFlags.HideInHierarchy };
                AssetDatabase.AddObjectToAsset(tree, controller);
                state.motion = tree;
            }
            tree.blendType = BlendTreeType.Simple1D;
            tree.blendParameter = CharacterMotion.SpeedParameter;
            tree.useAutomaticThresholds = false;
            tree.children = new[]
            {
                new ChildMotion { motion = Clip("Idle"), threshold = 0f, timeScale = 1f },
                new ChildMotion { motion = Clip("Walk"), threshold = walkSpeed, timeScale = 1f },
                new ChildMotion { motion = Clip("Run"), threshold = runSpeed, timeScale = 1f },
            };
            state.speedParameter = CharacterMotion.PaceParameter;
            state.speedParameterActive = true;
            machine.defaultState = state;
            EditorUtility.SetDirty(tree);
            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            return controller;
        }

        /// <summary>Gives a character model (prefab contents) its Animator and CharacterMotion.</summary>
        public static void Attach(GameObject root, string modelPath, AnimatorController controller, float runSpeed)
        {
            Animator animator = root.GetComponent<Animator>();
            if (animator == null) animator = root.AddComponent<Animator>();
            animator.runtimeAnimatorController = controller;
            animator.avatar = AvatarOf(modelPath);
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.CullUpdateTransforms;
            CharacterMotion motion = root.GetComponent<CharacterMotion>();
            if (motion == null) motion = root.AddComponent<CharacterMotion>();
            motion.SetRunSpeed(runSpeed);
        }

        /// <summary>Attaches the animations to a new character prefab when AC_Character is already made.</summary>
        public static void AttachIfReady(GameObject root, string modelPath)
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if (controller != null && controller.layers[0].stateMachine.defaultState?.motion is BlendTree tree && tree.children.Length == 3)
            {
                Attach(root, modelPath, controller, tree.children[2].threshold);
            }
        }

        [MenuItem(MenuPath)]
        private static void RunFromMenu()
        {
            Debug.Log("[Art] Character animation: " + string.Join(", ", Run()));
        }
    }
}
