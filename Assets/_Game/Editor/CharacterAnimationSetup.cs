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
    /// prefab gets the Animator and CharacterMotion. STEP 117: work and combat (Mixamo Digging, Idle, Firing Rifle, Shooting, Big Hit To
    /// Head, Falling Back Death as A_Mine/A_Rest/A_ShootRifle/A_ShootPistol/A_Hit/A_Fall), chosen by the "Action" value and the
    /// "Hit" trigger, and a tool in the right hand (pickaxe for miners, rifle for guards, revolver for the thief).
    /// Menu: Tools > Gold Mine Frontier > Set Up Character Animation.
    /// (사람 모두의 동작: 클립 설정, 속도 측정, 동작 조절기, 손 도구, 프리팹 연결)
    /// </summary>
    public static class CharacterAnimationSetup
    {
        public const string Folder = "Assets/_Game/Art/Animations/Characters";
        public const string ControllerPath = Folder + "/AC_Character.controller";
        public const string MoveState = "Move";
        public const string HitState = "Hit";
        public const string ReferenceModel = ModelAudit.ModelFolder + "/Characters/RookieMiner.fbx";
        public const string PickaxePath = ModelAudit.ModelFolder + "/Props/Pickaxe.fbx";
        public const string RiflePath = ModelAudit.ModelFolder + "/Props/Rifle.fbx";
        public const string PistolPath = ModelAudit.ModelFolder + "/Props/Pistol.fbx";
        public const string ToolName = "Tool";
        public static readonly string[] ClipNames = { "Idle", "Walk", "Run", "Mine", "Rest", "ShootRifle", "ShootPistol", "Hit", "Fall" };
        private const string MenuPath = "Tools/Gold Mine Frontier/Set Up Character Animation";

        /// <summary>The Animator state of each action and the clip it plays (Move is the speed blend).</summary>
        public static readonly Dictionary<CharacterAction, string> ActionClips = new Dictionary<CharacterAction, string>
        {
            { CharacterAction.Mine, "Mine" },
            { CharacterAction.Rest, "Rest" },
            { CharacterAction.ShootRifle, "ShootRifle" },
            { CharacterAction.ShootPistol, "ShootPistol" },
            { CharacterAction.Down, "Fall" },
        };

        /// <summary>Seconds a change from one action to another blends; getting up from lying takes longer.</summary>
        public const float Blend = 0.25f, GetUpBlend = 0.6f, FallBlend = 0.15f, HitBlend = 0.1f;

        public static string ClipPath(string name) => Folder + "/A_" + name + ".fbx";

        public static AnimationClip Clip(string name) =>
            AssetDatabase.LoadAllAssetsAtPath(ClipPath(name)).OfType<AnimationClip>().FirstOrDefault(c => c.name == name);

        /// <summary>The flinch and the fall play once; everything else repeats.</summary>
        public static bool Loops(string name) => name != "Hit" && name != "Fall";

        /// <summary>The fall keeps its sideways movement out of the body (it lies where it stood); the rest stays fully in place.</summary>
        public static bool StaysInPlace(string name) => name != "Fall";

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

        /// <summary>A Humanoid clip without materials (a loop or once, see <see cref="Loops"/>); true when something was changed.</summary>
        public static bool SetUpClip(string name)
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath(ClipPath(name));
            ModelImporterClipAnimation[] clips = importer.clipAnimations.Length > 0 ? importer.clipAnimations : importer.defaultClipAnimations;
            bool loop = Loops(name), inPlace = StaysInPlace(name);
            bool right = importer.animationType == ModelImporterAnimationType.Human
                && importer.avatarSetup == ModelImporterAvatarSetup.CreateFromThisModel
                && importer.materialImportMode == ModelImporterMaterialImportMode.None
                && !importer.importCameras && !importer.importLights
                && clips.Length == 1 && clips[0].name == name && clips[0].loopTime == loop && clips[0].loopPose == loop
                && clips[0].lockRootRotation && clips[0].lockRootHeightY && clips[0].lockRootPositionXZ == inPlace;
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
            clip.loopTime = loop;
            clip.loopPose = loop;
            clip.lockRootRotation = true;          // "Bake Into Pose": the body turns and moves only with the game's movement
            clip.lockRootHeightY = true;           // ...and goes down to the ground as the clip does (the fall)
            clip.lockRootPositionXZ = inPlace;     // the fall's step backwards is dropped: it lies where it stood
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

        /// <summary>
        /// AC_Character: "Move" blends Idle (0), Walk and Run by Speed at their own ground speeds (Pace speeds the steps); one state per
        /// action, chosen by Action; the Hit trigger flinches from any state but lying; Down falls and stays lying until Action changes.
        /// </summary>
        public static AnimatorController MakeController(float walkSpeed, float runSpeed)
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath)
                ?? AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
            Parameter(controller, CharacterMotion.SpeedParameter, AnimatorControllerParameterType.Float);
            Parameter(controller, CharacterMotion.PaceParameter, AnimatorControllerParameterType.Float);
            Parameter(controller, CharacterMotion.ActionParameter, AnimatorControllerParameterType.Int);
            Parameter(controller, CharacterMotion.HitParameter, AnimatorControllerParameterType.Trigger);
            AnimatorControllerParameter[] parameters = controller.parameters;
            foreach (AnimatorControllerParameter p in parameters)
            {
                p.defaultFloat = p.name == CharacterMotion.PaceParameter ? 1f : 0f;
                p.defaultInt = 0;
            }
            controller.parameters = parameters;

            AnimatorStateMachine machine = controller.layers[0].stateMachine;
            AnimatorState move = machine.states.Select(s => s.state).FirstOrDefault(s => s.name == MoveState);
            if (move == null)
            {
                move = controller.CreateBlendTreeInController(MoveState, out BlendTree _, 0);
            }
            var tree = move.motion as BlendTree;
            if (tree == null)
            {
                tree = new BlendTree { name = MoveState, hideFlags = HideFlags.HideInHierarchy };
                AssetDatabase.AddObjectToAsset(tree, controller);
                move.motion = tree;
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
            move.speedParameter = CharacterMotion.PaceParameter;
            move.speedParameterActive = true;
            machine.defaultState = move;

            // the other states are made again each time, with all transitions, so the controller always matches this code
            foreach (ChildAnimatorState child in machine.states.Where(s => s.state != move).ToArray())
            {
                machine.RemoveState(child.state);
            }
            foreach (AnimatorStateTransition t in machine.anyStateTransitions.ToArray())
            {
                machine.RemoveAnyStateTransition(t);
            }
            foreach (AnimatorStateTransition t in move.transitions.ToArray())
            {
                move.RemoveTransition(t);
            }
            var states = new Dictionary<CharacterAction, AnimatorState> { { CharacterAction.Move, move } };
            int row = 1;
            foreach (KeyValuePair<CharacterAction, string> pair in ActionClips)
            {
                AnimatorState state = machine.AddState(pair.Key.ToString(), new Vector3(300f, 60f * row++, 0f));
                state.motion = Clip(pair.Value);
                states.Add(pair.Key, state);
            }
            AnimatorState hit = machine.AddState(HitState, new Vector3(550f, 0f, 0f));
            hit.motion = Clip("Hit");

            AnimatorState down = states[CharacterAction.Down];
            List<CharacterAction> standing = states.Keys.Where(a => a != CharacterAction.Down).ToList();
            foreach (CharacterAction from in standing)
            {
                foreach (CharacterAction to in standing.Where(a => a != from))
                {
                    To(states[from].AddTransition(states[to]), to, Blend, null);
                }
            }
            foreach (CharacterAction to in standing)
            {
                To(down.AddTransition(states[to]), to, GetUpBlend, null);          // gets up when it is no longer down
                To(hit.AddTransition(states[to]), to, Blend, 0.85f);              // back to what it does after the flinch
            }
            AnimatorStateTransition fall = machine.AddAnyStateTransition(down);
            To(fall, CharacterAction.Down, FallBlend, null);
            fall.canTransitionToSelf = false;
            AnimatorStateTransition flinch = machine.AddAnyStateTransition(hit);
            flinch.AddCondition(AnimatorConditionMode.If, 0f, CharacterMotion.HitParameter);
            flinch.AddCondition(AnimatorConditionMode.NotEqual, (int)CharacterAction.Down, CharacterMotion.ActionParameter);
            flinch.duration = HitBlend;
            flinch.hasFixedDuration = true;
            flinch.hasExitTime = false;
            flinch.canTransitionToSelf = true;

            EditorUtility.SetDirty(tree);
            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            return controller;
        }

        private static void Parameter(AnimatorController controller, string name, AnimatorControllerParameterType type)
        {
            AnimatorControllerParameter old = controller.parameters.FirstOrDefault(p => p.name == name);
            if (old != null && old.type != type)
            {
                controller.RemoveParameter(old);
                old = null;
            }
            if (old == null)
            {
                controller.AddParameter(name, type);
            }
        }

        private static void To(AnimatorStateTransition t, CharacterAction action, float seconds, float? exitTime)
        {
            t.AddCondition(AnimatorConditionMode.Equals, (int)action, CharacterMotion.ActionParameter);
            t.duration = seconds;
            t.hasFixedDuration = true;
            t.hasExitTime = exitTime.HasValue;
            t.exitTime = exitTime ?? 0f;
            t.interruptionSource = TransitionInterruptionSource.None;
        }

        /// <summary>Which tool a person holds: guards a rifle, the thief a revolver (both always), miners a pickaxe (while mining).</summary>
        public static string ToolFor(string modelName, out bool always)
        {
            bool guard = modelName.StartsWith("Guard"), thief = modelName.StartsWith("Thief");
            always = guard || thief;
            return guard ? RiflePath : thief ? PistolPath : PickaxePath;
        }

        /// <summary>Held with both hands, so its long part runs through the left hand too (pickaxe, rifle).</summary>
        public static bool TwoHanded(string toolPath) => toolPath == PickaxePath || toolPath == RiflePath;

        /// <summary>Gives a character model (prefab contents) its Animator, CharacterMotion and hand tool.</summary>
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
            string tool = ToolFor(Path.GetFileNameWithoutExtension(modelPath), out bool always);
            // the pickaxe (digging clip) and the rifle are held with both hands; the revolver with the right hand only
            motion.SetTool(GiveTool(root, tool), always, TwoHanded(tool) ? Bone(root.transform, "LeftHand") : null,
                tool == PistolPath ? Bone(root.transform, "RightForeArm") : null);   // the revolver points along the forearm
        }

        /// <summary>Puts the tool model in the right hand (an old one is replaced); null when the person holds none.</summary>
        public static GameObject GiveTool(GameObject root, string toolPath)
        {
            Transform hand = Bone(root.transform, "RightHand");
            if (hand == null)
            {
                return null;
            }
            Transform old = hand.Find(ToolName);
            if (old != null)
            {
                Object.DestroyImmediate(old.gameObject);
            }
            var model = toolPath != null ? AssetDatabase.LoadAssetAtPath<GameObject>(toolPath) : null;
            if (model == null)
            {
                return null;
            }
            var tool = (GameObject)PrefabUtility.InstantiatePrefab(model, hand);
            tool.name = ToolName;
            PlaceInFist(hand, tool.transform, toolPath == PickaxePath);
            foreach (Transform part in tool.GetComponentsInChildren<Transform>(true))
            {
                if (part.name.StartsWith(CharacterMotion.FlashName, System.StringComparison.Ordinal))
                {
                    part.gameObject.SetActive(false);   // only while firing
                }
            }
            return tool;
        }

        /// <summary>
        /// Lays a tool across the fist: its handle (+Y) runs from the little finger to the index finger (<paramref name="downward"/>:
        /// the other way, as the top hand on a digging tool holds it), its head (+X) points the way the fingers do, and its grip
        /// (pivot) sits in front of the palm at the finger roots. Worked out from the hand's own bones.
        /// </summary>
        public static void PlaceInFist(Transform hand, Transform tool, bool downward = false)
        {
            Transform index = Bone(hand, "RightHandIndex1"), pinky = Bone(hand, "RightHandPinky1"), middle = Bone(hand, "RightHandMiddle1"),
                thumb = Bone(hand, "RightHandThumb1");
            if (index == null || pinky == null || middle == null || thumb == null)
            {
                tool.localPosition = Vector3.zero;
                tool.localRotation = Quaternion.identity;
                return;
            }
            Vector3 across = (index.position - pinky.position).normalized;
            Vector3 fingers = Vector3.ProjectOnPlane(middle.position - hand.position, across).normalized;
            Vector3 palm = Vector3.Cross(fingers, across);
            if (Vector3.Dot(palm, thumb.position - hand.position) < 0f)
            {
                palm = -palm;                              // the palm faces the thumb's side
            }
            float handLength = Vector3.Distance(hand.position, middle.position);
            Vector3 grip = hand.position + (middle.position - hand.position) * 0.8f + palm * (0.35f * handLength);
            Vector3 handle = downward ? -across : across;
            tool.SetPositionAndRotation(grip, Quaternion.LookRotation(Vector3.Cross(fingers, handle), handle));
            tool.localScale = Vector3.one;
        }

        private static Transform Bone(Transform root, string name) =>
            root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == name || t.name.EndsWith(":" + name));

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
