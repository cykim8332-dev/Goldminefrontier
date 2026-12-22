using System.Collections;
using GoldMineFrontier.AI;
using GoldMineFrontier.Combat;
using GoldMineFrontier.Core;
using GoldMineFrontier.Data;
using GoldMineFrontier.Economy;
using GoldMineFrontier.Raid;
using GoldMineFrontier.Workers;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GoldMineFrontier.Tests.PlayMode
{
    /// <summary>
    /// STEP 115: guards and thieves look like people (developer decision: a man and a woman guard in navy, one thief in black).
    /// A guard gets the model that fits its name, the plain shapes hide, the tap collider stays, and a caught body lies on the
    /// ground; the thief's gold sack sits on its back. STEP 117: a model falls on its back through its animation (where it stood)
    /// and gets up again; the plain shapes are still tilted.
    /// (경비원·도둑 모델: 이름의 성별대로, 도형 숨김, 누운 모습, 금 자루)
    /// </summary>
    public class GuardThiefModelSceneTests
    {
        private GuardSpawner _guards;
        private ThiefSpawner _thieves;

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            yield return SceneManager.LoadSceneAsync("TestMine", LoadSceneMode.Single);
            yield return null;
            GuardSystem.Current.ResetToNewGame();
            CombatSystem.Current.ResetToNewGame();
            EconomySystem.Current.Wallet.ResetToNewGame();
            GameTimeSystem.Current.Pause(); // nobody walks off while the bodies are looked at
            _guards = Object.FindAnyObjectByType<GuardSpawner>();
            _thieves = Object.FindAnyObjectByType<ThiefSpawner>();
            Assert.IsNotNull(_guards, "guard spawner");
            Assert.IsNotNull(_thieves, "thief spawner");
            yield return null;
        }

        [TearDown]
        public void TearDown()
        {
            GameTimeSystem.Current?.Resume();
            Object.FindAnyObjectByType<ThiefSpawner>()?.Clear();
            GuardSystem.Current?.ResetToNewGame();
            CombatSystem.Current?.ResetToNewGame();
            EconomySystem.Current?.Wallet?.ResetToNewGame();
        }

        private static Mesh MeshOf(GameObject model) => model.GetComponentInChildren<SkinnedMeshRenderer>().sharedMesh;

        private static Bounds BoundsOf(GameObject model)
        {
            Renderer[] renderers = model.GetComponentsInChildren<Renderer>();
            Bounds b = renderers[0].bounds;
            foreach (Renderer r in renderers)
            {
                b.Encapsulate(r.bounds);
            }
            return b;
        }

        // the game stays paused (nobody walks off), so the person's own animation runs on real time and on screen or not
        private static CharacterMotion Animate(GameObject model)
        {
            var motion = model.GetComponent<CharacterMotion>();
            Assert.IsNotNull(motion, model.name + " is animated");
            motion.Animator.updateMode = AnimatorUpdateMode.UnscaledTime;
            motion.Animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            return motion;
        }

        private static IEnumerator RealSeconds(float seconds)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < end)
            {
                yield return null;
            }
        }

        private static float Height(CharacterMotion motion, HumanBodyBones bone, Transform ground) =>
            motion.Animator.GetBoneTransform(bone).position.y - ground.position.y;

        // fell on its back where it stood: hips and head low, the body close to its place
        private static void AssertLying(CharacterMotion motion, Transform place, string who)
        {
            Assert.AreEqual(CharacterAction.Down, motion.Action, who);
            Assert.Less(Height(motion, HumanBodyBones.Hips, place), 0.4f, who + " hips on the ground");
            Assert.Less(Height(motion, HumanBodyBones.Head, place), 0.45f, who + " head on the ground");
            Assert.Greater(Height(motion, HumanBodyBones.Head, place), -0.1f, who + " not sunk into the ground");
            Vector3 hips = motion.Animator.GetBoneTransform(HumanBodyBones.Hips).position;
            Assert.Less(Vector2.Distance(new Vector2(hips.x, hips.z), new Vector2(place.position.x, place.position.z)), 0.9f,
                who + " lies where it stood");
        }

        [Test]
        public void GuardModel_FollowsTheSexOfTheName()
        {
            Assert.IsNotNull(_guards.ManModel, "a man guard model in the scene");
            Assert.IsNotNull(_guards.WomanModel, "a woman guard model in the scene");
            Assert.AreNotSame(_guards.ManModel, _guards.WomanModel);
            WorkerNamesDefinition names = GuardSystem.Current.Names;
            Assert.IsNotNull(names);
            string woman = names.FirstNamesOf(true)[0] + " " + names.LastNames[0];
            string man = names.FirstNamesOf(false)[0] + " " + names.LastNames[0];
            Assert.AreSame(_guards.WomanModel, _guards.ModelFor(woman));
            Assert.AreSame(_guards.ManModel, _guards.ModelFor(man));
            Assert.AreSame(_guards.ManModel, _guards.ModelFor("Guard 3"), "a numbered name (no first name) gets the man");
        }

        [UnityTest]
        public IEnumerator HiredGuard_ShowsItsModel_HidesTheShapes_AndLiesOnTheGround()
        {
            Assert.AreEqual(GuardResult.Success, GuardSystem.Current.Hiring.TryHire(out GuardRecord guard));
            yield return null;
            Assert.IsTrue(_guards.TryGetGuard(guard.Id, out GuardView view));
            Assert.IsNotNull(view.Model, "the guard has a model");
            Assert.AreSame(MeshOf(_guards.ModelFor(guard.Name)), MeshOf(view.Model), "the model fits the name");
            Assert.AreEqual(3, view.PlainParts.Count);
            foreach (Renderer part in view.PlainParts)
            {
                Assert.IsFalse(part.enabled, part.name + " hidden");
                Assert.IsTrue(part.gameObject.activeInHierarchy, part.name + " stays (its collider is tapped)");
            }
            Assert.IsNotNull(view.GetComponentInChildren<Collider>(), "still tappable");
            Bounds standing = BoundsOf(view.Model);
            Assert.Greater(standing.size.y, 1.5f, "stands upright");
            CharacterMotion motion = Animate(view.Model);
            Assert.AreSame(motion, view.Motion);

            // knocked out in the combat data: the guard behaviour lays the body down (it stands bodies up that are not down)
            Assert.IsTrue(CombatSystem.Current.Roster.TryGet(guard.Id, out CombatUnit unit));
            unit.SetHealth(0);
            for (int i = 0; i < 10 && !view.IsLyingDown; i++)
            {
                yield return null;
            }
            Assert.IsTrue(view.IsLyingDown, "a guard with no health lies down");
            Assert.AreEqual(Quaternion.identity, view.Model.transform.localRotation, "the model is not tilted: it falls");
            yield return RealSeconds(3f);   // the fall takes about 2.6 s
            AssertLying(motion, view.transform, "guard");

            // healed: the guard behaviour stands bodies up that are not down
            unit.SetHealth(unit.MaxHealth);
            Assert.IsTrue(unit.TrySetState(CombatState.Idle));
            yield return RealSeconds(1.5f);
            Assert.IsFalse(view.IsLyingDown);
            Assert.AreEqual(CharacterAction.Move, motion.Action, "gets up");
            Assert.Greater(Height(motion, HumanBodyBones.Head, view.transform), 1.4f, "stands up again");
        }

        [UnityTest]
        public IEnumerator Thief_ShowsItsModel_WithTheGoldSackOnItsBack_AndLiesOnTheGround()
        {
            Assert.IsTrue(_thieves.TrySpawnAt(new Vector3(27f, 0f, 0f), out ThiefView thief));
            yield return null;
            Assert.IsNotNull(thief.Model, "the thief has a model");
            Assert.AreEqual(3, thief.PlainParts.Count);
            foreach (Renderer part in thief.PlainParts)
            {
                Assert.IsFalse(part.enabled, part.name + " hidden");
            }
            Assert.IsNotNull(thief.GoldSack);
            Assert.IsTrue(thief.GoldSack.GetComponent<Renderer>().enabled, "the gold sack is not one of the hidden shapes");

            thief.SetCarryingGold(true);
            yield return null;
            Bounds body = BoundsOf(thief.Model);
            Vector3 sack = thief.transform.InverseTransformPoint(thief.GoldSack.transform.position);
            Assert.Less(sack.z, -0.2f, "the sack is behind the thief");
            Assert.Greater(sack.y, 0.8f, "at back height");
            Assert.Less(sack.y, 1.5f);
            Assert.IsTrue(body.Intersects(thief.GoldSack.GetComponent<Renderer>().bounds) || sack.z > -0.6f, "close to the body");

            thief.SetCarryingGold(false);
            CharacterMotion motion = Animate(thief.Model);
            thief.SetLyingDown(true);
            Assert.IsTrue(thief.IsLyingDown);
            yield return RealSeconds(3f);
            AssertLying(motion, thief.transform, "caught thief");
        }
    }
}
