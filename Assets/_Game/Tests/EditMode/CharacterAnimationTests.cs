using System.IO;
using System.Linq;
using GoldMineFrontier.AI;
using GoldMineFrontier.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace GoldMineFrontier.Tests.EditMode
{
    /// <summary>
    /// STEP 116: standing, walking and running for every person (developer decision: the shared Mixamo clips, no root motion).
    /// The clips are Humanoid loops in place, AC_Character blends them by speed at the speeds the feet really move, and every
    /// character prefab has the Animator and CharacterMotion.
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
