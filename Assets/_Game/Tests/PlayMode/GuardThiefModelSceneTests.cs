using System.Collections;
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
    /// ground; the thief's gold sack sits on its back.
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

            // knocked out in the combat data: the guard behaviour lays the body down (it stands bodies up that are not down)
            Assert.IsTrue(CombatSystem.Current.Roster.TryGet(guard.Id, out CombatUnit unit));
            unit.SetHealth(0);
            for (int i = 0; i < 10 && !view.IsLyingDown; i++)
            {
                yield return null;
            }
            Assert.IsTrue(view.IsLyingDown, "a guard with no health lies down");
            Bounds lying = BoundsOf(view.Model);
            Assert.Less(lying.size.y, 0.9f, "lies flat");
            Assert.Greater(lying.size.z + lying.size.x, 1.5f, "the body lies along the ground");
            Assert.Less(Mathf.Abs(lying.min.y - view.transform.position.y), 0.15f, "rests on the ground, not floating or sunk");
            view.SetLyingDown(false);
            Assert.AreEqual(standing.size.y, BoundsOf(view.Model).size.y, 0.05f, "stands up again");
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
            thief.SetLyingDown(true);
            yield return null;
            Bounds lying = BoundsOf(thief.Model);
            Assert.Less(lying.size.y, 0.9f, "lies flat when caught");
            Assert.Less(Mathf.Abs(lying.min.y - thief.transform.position.y), 0.15f, "rests on the ground");
        }
    }
}
