using System.IO;
using System.Linq;
using GoldMineFrontier.AI;
using GoldMineFrontier.Combat;
using GoldMineFrontier.Editor;
using GoldMineFrontier.Workers;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace GoldMineFrontier.Tests.EditMode
{
    /// <summary>
    /// STEP 116: standing, walking and running for every person (developer decision: the shared Mixamo clips, no root motion).
    /// The clips are Humanoid loops in place, AC_Character blends them by speed at the speeds the feet really move, and every
    /// character prefab has the Animator and CharacterMotion. STEP 117: digging, resting, shooting a rifle or a revolver, the flinch and the
    /// fall, chosen by Action and Hit; a pickaxe for miners (only while digging), a rifle for guards, a revolver for the thief.
    /// (사람 모두의 대기·걷기·달리기 설정: 클립, 동작 조절기, 프리팹)
    /// </summary>
    public class CharacterAnimationTests
    {
        private static string[] CharacterModels() =>
            ModelAudit.FindModels().Where(p => ModelAudit.KindOf(p) == ModelKind.Character).ToArray();

        private static BlendTree Tree()
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(CharacterAnimationSetup.ControllerPath);
            Assert.IsNotNull(controller, "AC_Character");
            AnimatorState state = controller.layers[0].stateMachine.defaultState;
            Assert.IsNotNull(state, "a starting state");
            Assert.AreEqual(CharacterAnimationSetup.MoveState, state.name);
            Assert.IsTrue(state.speedParameterActive, "the steps can play faster");
            Assert.AreEqual(CharacterMotion.PaceParameter, state.speedParameter);
            var tree = state.motion as BlendTree;
            Assert.IsNotNull(tree, "Move blends the clips");
            return tree;
        }

        [Test]
        public void ThereAreElevenPeople_AllOnTheHumanSkeleton()
        {
            string[] models = CharacterModels();
            Assert.AreEqual(11, models.Length, "8 miners, 2 guards, 1 thief");
            foreach (string path in models)
            {
                var importer = (ModelImporter)AssetImporter.GetAtPath(path);
                Assert.AreEqual(ModelImporterAnimationType.Human, importer.animationType, path);
                Avatar avatar = CharacterAnimationSetup.AvatarOf(path);
                Assert.IsNotNull(avatar, path);
                Assert.IsTrue(avatar.isValid && avatar.isHuman, path + " human skeleton");
            }
        }

        [TestCase("Idle")]
        [TestCase("Walk")]
        [TestCase("Run")]
        [TestCase("Mine")]
        [TestCase("Rest")]
        [TestCase("ShootRifle")]
        [TestCase("ShootPistol")]
        public void Clip_IsAHumanLoop_ThatStaysInPlace(string name)
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath(CharacterAnimationSetup.ClipPath(name));
            Assert.IsNotNull(importer, name);
            Assert.AreEqual(ModelImporterAnimationType.Human, importer.animationType);
            Assert.AreEqual(1, importer.clipAnimations.Length);
            ModelImporterClipAnimation clip = importer.clipAnimations[0];
            Assert.AreEqual(name, clip.name);
            Assert.IsTrue(clip.loopTime, "loops");
            Assert.IsTrue(clip.lockRootRotation && clip.lockRootHeightY && clip.lockRootPositionXZ, "the clip never moves or turns the person");
            Assert.AreEqual(ModelImporterMaterialImportMode.None, importer.materialImportMode, "no spare materials");
            AnimationClip loaded = CharacterAnimationSetup.Clip(name);
            Assert.IsNotNull(loaded);
            Assert.IsTrue(loaded.humanMotion, "works on every person");
            Assert.IsTrue(loaded.isLooping);
        }

        [TestCase("Hit")]
        [TestCase("Fall")]
        public void FlinchAndFall_PlayOnce_OnTheHumanSkeleton(string name)
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath(CharacterAnimationSetup.ClipPath(name));
            Assert.IsNotNull(importer, name);
            Assert.AreEqual(ModelImporterAnimationType.Human, importer.animationType);
            ModelImporterClipAnimation clip = importer.clipAnimations[0];
            Assert.IsFalse(clip.loopTime, "plays once");
            Assert.IsTrue(clip.lockRootRotation && clip.lockRootHeightY, "never turns the person; goes down as the clip does");
            Assert.AreEqual(name != "Fall", clip.lockRootPositionXZ, "the fall's step back is dropped by the game (no root motion)");
            AnimationClip loaded = CharacterAnimationSetup.Clip(name);
            Assert.IsTrue(loaded.humanMotion);
            Assert.IsFalse(loaded.isLooping);
            Assert.That(loaded.length, Is.InRange(0.8f, 3.5f), "short");
        }

        [Test]
        public void TheFall_EndsLyingOnTheGround()
        {
            var person = (GameObject)Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(CharacterPrefabMaker.PrefabPath("GuardMan")));
            try
            {
                Animator animator = person.GetComponent<Animator>();
                AnimationClip fall = CharacterAnimationSetup.Clip("Fall");
                fall.SampleAnimation(person, 0f);
                Assert.Greater(animator.GetBoneTransform(HumanBodyBones.Head).position.y, 1.3f, "starts standing");
                fall.SampleAnimation(person, fall.length);
                Assert.Less(animator.GetBoneTransform(HumanBodyBones.Hips).position.y, 0.4f, "ends lying");
                Assert.Less(animator.GetBoneTransform(HumanBodyBones.Head).position.y, 0.45f, "head on the ground");
            }
            finally
            {
                Object.DestroyImmediate(person);
            }
        }

        [Test]
        public void Controller_HasAStatePerAction_ChosenByActionAndHit()
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(CharacterAnimationSetup.ControllerPath);
            Assert.AreEqual(AnimatorControllerParameterType.Int, controller.parameters.Single(p => p.name == CharacterMotion.ActionParameter).type);
            Assert.AreEqual(AnimatorControllerParameterType.Trigger, controller.parameters.Single(p => p.name == CharacterMotion.HitParameter).type);
            AnimatorStateMachine machine = controller.layers[0].stateMachine;
            foreach (var pair in CharacterAnimationSetup.ActionClips)
            {
                AnimatorState state = machine.states.Select(s => s.state).Single(s => s.name == pair.Key.ToString());
                Assert.AreSame(CharacterAnimationSetup.Clip(pair.Value), state.motion, pair.Key + " plays " + pair.Value);
            }
            Assert.AreSame(CharacterAnimationSetup.Clip("Hit"), machine.states.Single(s => s.state.name == CharacterAnimationSetup.HitState).state.motion);
            // every standing action reaches every other one, and the fall reaches all of them when getting up
            foreach (ChildAnimatorState from in machine.states.Where(s => s.state.name != CharacterAnimationSetup.HitState))
            {
                int expected = from.state.name == "Down" ? 5 : 4;
                Assert.AreEqual(expected, from.state.transitions.Length, from.state.name);
                foreach (AnimatorStateTransition t in from.state.transitions)
                {
                    Assert.AreEqual(CharacterMotion.ActionParameter, t.conditions.Single().parameter, from.state.name);
                }
            }
            AnimatorStateTransition fall = machine.anyStateTransitions.Single(t => t.destinationState.name == "Down");
            Assert.IsFalse(fall.canTransitionToSelf, "falls once, then stays lying");
            AnimatorStateTransition flinch = machine.anyStateTransitions.Single(t => t.destinationState.name == CharacterAnimationSetup.HitState);
            Assert.IsTrue(flinch.conditions.Any(c => c.parameter == CharacterMotion.HitParameter && c.mode == AnimatorConditionMode.If));
            Assert.IsTrue(flinch.conditions.Any(c => c.mode == AnimatorConditionMode.NotEqual && (int)c.threshold == (int)CharacterAction.Down),
                "a lying body does not flinch");
        }

        [Test]
        public void HandTools_MinersPickaxe_GuardsRifle_ThiefRevolver()
        {
            foreach (string path in CharacterModels())
            {
                string name = Path.GetFileNameWithoutExtension(path);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(CharacterPrefabMaker.PrefabPath(name));
                var motion = prefab.GetComponent<CharacterMotion>();
                Transform hand = prefab.GetComponentsInChildren<Transform>(true).Single(t => t.name.EndsWith(":RightHand"));
                bool guard = name.StartsWith("Guard"), thief = name == "Thief", armed = guard || thief;
                string tool = guard ? CharacterAnimationSetup.RiflePath : thief ? CharacterAnimationSetup.PistolPath : CharacterAnimationSetup.PickaxePath;
                Assert.IsNotNull(motion.Tool, name);
                Assert.AreSame(hand, motion.Tool.transform.parent, name + " in the right hand");
                Assert.AreEqual(tool, AssetDatabase.GetAssetPath(PrefabUtility.GetCorrespondingObjectFromSource(motion.Tool)), name);
                Assert.AreEqual(armed, motion.ToolAlways, name + (armed ? " always holds its gun" : " takes the pickaxe out to dig"));
                Assert.AreEqual(armed, motion.Tool.activeSelf, name + " shown as it starts");
                Assert.AreEqual(thief, motion.OtherHand == null, name + " the pickaxe and the rifle are held with both hands");
                Assert.AreEqual(thief, motion.Forearm != null, name + " the revolver points along the forearm");
                Assert.Less(Vector3.Distance(hand.position, motion.Tool.transform.position), 0.15f, name + " gripped in the fist");
                Assert.AreEqual(0, motion.Tool.GetComponentsInChildren<Collider>(true).Length, name + " the tool is not tappable");
                Transform flash = motion.Tool.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name.StartsWith(CharacterMotion.FlashName));
                Assert.AreEqual(armed, flash != null, name + " a gun has a muzzle flash");
                if (flash != null)
                {
                    Assert.IsFalse(flash.gameObject.activeSelf, name + " the flash shows only when firing");
                }
            }
        }

        [TestCase("Pickaxe", 0.7f, 1.0f)]
        [TestCase("Rifle", 0.9f, 1.3f)]
        [TestCase("Pistol", 0.15f, 0.35f)]
        public void HandTool_IsSmall_OnTheSharedMaterial(string name, float shortest, float longest)
        {
            string path = ModelAudit.ModelFolder + "/Props/" + name + ".fbx";
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Assert.IsNotNull(model, path);
            Assert.AreEqual(0, ModelAudit.CheckModel(model, ModelAudit.KindOf(path)).Count, string.Join("; ", ModelAudit.CheckModel(model, ModelKind.Other)));
            MeshFilter[] meshes = model.GetComponentsInChildren<MeshFilter>(true);
            Assert.LessOrEqual(meshes.Sum(m => m.sharedMesh.triangles.Length / 3), 400, "at most 400 triangles");
            foreach (Renderer r in model.GetComponentsInChildren<Renderer>(true))
            {
                Assert.AreEqual(ModelImportSetup.SharedFolder + "/M_BuildingTrim.mat", AssetDatabase.GetAssetPath(r.sharedMaterial), "no new material");
            }
            Bounds b = meshes.First(m => !m.name.StartsWith(CharacterMotion.FlashName)).sharedMesh.bounds;
            Assert.That(Mathf.Max(b.size.x, b.size.y, b.size.z), Is.InRange(shortest, longest), "a hand tool's size");
        }

        [Test]
        public void ActionsFollowTheGame()
        {
            Assert.AreEqual(CharacterAction.Mine, MinerView.ActionFor(MinerActivity.Mining));
            Assert.AreEqual(CharacterAction.Mine, MinerView.ActionFor(MinerActivity.Finishing), "wraps up digging");
            Assert.AreEqual(CharacterAction.Rest, MinerView.ActionFor(MinerActivity.Resting));
            Assert.AreEqual(CharacterAction.Move, MinerView.ActionFor(MinerActivity.Moving));
            Assert.AreEqual(CharacterAction.Move, MinerView.ActionFor(MinerActivity.Idle));
            Assert.AreEqual(CharacterAction.Move, MinerView.ActionFor(MinerActivity.Driving), "hidden in its machine");

            Assert.AreEqual(CharacterAction.ShootRifle, CombatLook.ActionFor(false, CombatState.Attacking, CharacterAction.ShootRifle));
            Assert.AreEqual(CharacterAction.ShootPistol, CombatLook.ActionFor(false, CombatState.Attacking, CharacterAction.ShootPistol));
            Assert.AreEqual(CharacterAction.Move, CombatLook.ActionFor(false, CombatState.Moving, CharacterAction.ShootRifle));
            Assert.AreEqual(CharacterAction.Move, CombatLook.ActionFor(false, CombatState.Retreating, CharacterAction.ShootRifle));
            Assert.AreEqual(CharacterAction.Down, CombatLook.ActionFor(true, CombatState.Attacking, CharacterAction.ShootRifle), "lying wins");

            Assert.IsTrue(CharacterMotion.ShowsTool(true, CharacterAction.Move), "guns always");
            Assert.IsTrue(CharacterMotion.ShowsTool(false, CharacterAction.Mine), "pickaxe while digging");
            Assert.IsFalse(CharacterMotion.ShowsTool(false, CharacterAction.Rest));
            Assert.IsFalse(CharacterMotion.ShowsTool(false, CharacterAction.Move));
        }

        [Test]
        public void Controller_BlendsIdleWalkRun_AtTheSpeedsTheFeetReallyMove()
        {
            BlendTree tree = Tree();
            Assert.AreEqual(CharacterMotion.SpeedParameter, tree.blendParameter);
            Assert.AreEqual(BlendTreeType.Simple1D, tree.blendType);
            ChildMotion[] children = tree.children;
            Assert.AreEqual(new[] { "Idle", "Walk", "Run" }, children.Select(c => c.motion.name).ToArray());
            Assert.AreEqual(0f, children[0].threshold);
            float walk = CharacterAnimationSetup.MeasureGroundSpeed(CharacterAnimationSetup.ReferenceModel, CharacterAnimationSetup.Clip("Walk"));
            float run = CharacterAnimationSetup.MeasureGroundSpeed(CharacterAnimationSetup.ReferenceModel, CharacterAnimationSetup.Clip("Run"));
            Assert.That(walk, Is.InRange(1.2f, 2.2f), "a walk");
            Assert.That(run, Is.InRange(3.0f, 6.0f), "a run");
            Assert.AreEqual(walk, children[1].threshold, 0.05f, "walk plays at its own speed");
            Assert.AreEqual(run, children[2].threshold, 0.05f, "run plays at its own speed");
            Assert.That(Core.WorldScale.MinerWalkSpeed, Is.InRange(children[1].threshold, children[2].threshold), "miners blend walk and run");
        }

        [Test]
        public void WomenAndMen_StepAtAboutTheSameSpeed()
        {
            float man = CharacterAnimationSetup.MeasureGroundSpeed(ModelAudit.ModelFolder + "/Characters/GuardMan.fbx", CharacterAnimationSetup.Clip("Walk"));
            float woman = CharacterAnimationSetup.MeasureGroundSpeed(ModelAudit.ModelFolder + "/Characters/GuardWoman.fbx", CharacterAnimationSetup.Clip("Walk"));
            Assert.AreEqual(man, woman, 0.2f * man, "one set of clips fits both");
        }

        [Test]
        public void EveryCharacterPrefab_HasTheAnimation_WithoutRootMotion()
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(CharacterAnimationSetup.ControllerPath);
            float run = Tree().children[2].threshold;
            foreach (string path in CharacterModels())
            {
                string prefabPath = CharacterPrefabMaker.PrefabPath(Path.GetFileNameWithoutExtension(path));
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
                Assert.IsNotNull(prefab, prefabPath);
                var animator = prefab.GetComponent<Animator>();
                Assert.IsNotNull(animator, prefabPath);
                Assert.AreSame(controller, animator.runtimeAnimatorController, prefabPath);
                Assert.AreSame(CharacterAnimationSetup.AvatarOf(path), animator.avatar, prefabPath + " its own skeleton");
                Assert.IsFalse(animator.applyRootMotion, prefabPath + " the game moves the person, not the clip");
                Assert.AreEqual(AnimatorCullingMode.CullUpdateTransforms, animator.cullingMode, prefabPath + " rests off screen");
                var motion = prefab.GetComponent<CharacterMotion>();
                Assert.IsNotNull(motion, prefabPath);
                Assert.AreEqual(run, motion.RunSpeed, 0.001f, prefabPath);
            }
        }

        [Test]
        public void Pace_SpeedsTheStepsOnlyAboveTheRun()
        {
            Assert.AreEqual(1f, CharacterMotion.PaceFor(0f, 5f));
            Assert.AreEqual(1f, CharacterMotion.PaceFor(3f, 5f));
            Assert.AreEqual(1f, CharacterMotion.PaceFor(5f, 5f));
            Assert.AreEqual(1.5f, CharacterMotion.PaceFor(7.5f, 5f), 0.0001f);
            Assert.AreEqual(1f, CharacterMotion.PaceFor(3f, 0f), "no run speed: normal steps");
        }
    }
}
