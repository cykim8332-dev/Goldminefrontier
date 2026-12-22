using System.Collections;
using GoldMineFrontier.AI;
using GoldMineFrontier.Combat;
using GoldMineFrontier.Core;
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
    /// STEP 116: people stand, walk and run as fast as they really move. A model standing still plays Idle; moved at the miners'
    /// speed it shows that speed and its feet step; a pause stops the steps; 2x speed keeps the steps matched; a jump is not
    /// walking; hired miners and guards and a thief all have the animation.
    /// (실제 이동 속도에 맞는 대기·걷기·달리기, 일시정지·배속, 순간 이동, 고용된 사람들)
    /// </summary>
    public class CharacterAnimationSceneTests
    {
        private const string GuardModelPath = "GuardManModel";
        private GameObject _person;

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            yield return SceneManager.LoadSceneAsync("TestMine", LoadSceneMode.Single);
            yield return null;
            ResetGame();
            yield return null;
        }

        [TearDown]
        public void TearDown()
        {
            if (_person != null)
            {
                Object.Destroy(_person);
            }
            GameTimeSystem.Current?.Resume();
            GameTimeSystem.Current?.SetSpeed(1f);
            Object.FindAnyObjectByType<ThiefSpawner>()?.Clear();
            ResetGame();
        }

        private static void ResetGame()
        {
            WorkerSystem.Current?.Roster.ResetToNewGame();
            WorkerSystem.Current?.Market.ResetToNewGame();
            WorkerSystem.Current?.Payroll.ResetToNewGame();
            GuardSystem.Current?.ResetToNewGame();
            CombatSystem.Current?.ResetToNewGame();
            EconomySystem.Current?.Wallet?.ResetToNewGame();
        }

        // A guard model on its own (no game logic) in the middle of the view, so the Animator works as on screen.
        private CharacterMotion MakePerson()
        {
            GuardSpawner guards = Object.FindAnyObjectByType<GuardSpawner>();
            Assert.IsNotNull(guards);
            Assert.AreEqual(GuardModelPath, guards.ManModel.name);
            Ray middle = Camera.main.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            Assert.IsTrue(new Plane(Vector3.up, Vector3.zero).Raycast(middle, out float distance));
            Vector3 ground = middle.GetPoint(distance);
            _person = Object.Instantiate(guards.ManModel, ground + Vector3.up * 0.01f, Quaternion.Euler(0f, 90f, 0f));
            var motion = _person.GetComponent<CharacterMotion>();
            Assert.IsNotNull(motion);
            return motion;
        }

        private static float Shown(CharacterMotion motion) => motion.Animator.GetFloat(CharacterMotion.SpeedParameter);

        private IEnumerator Walk(float metresPerGameSecond, float gameSeconds)
        {
            float walked = 0f;
            while (walked < gameSeconds)
            {
                yield return null;
                _person.transform.position += Vector3.right * metresPerGameSecond * Time.deltaTime;
                walked += Time.deltaTime;
            }
        }

        [UnityTest]
        public IEnumerator StandingStill_PlaysIdle()
        {
            CharacterMotion motion = MakePerson();
            for (int i = 0; i < 20; i++)
            {
                yield return null;
            }
            Assert.IsTrue(motion.Animator.isHuman, "the human skeleton");
            Assert.IsFalse(motion.Animator.applyRootMotion);
            Assert.AreEqual(0f, motion.Speed);
            Assert.AreEqual(0f, Shown(motion));
            Assert.IsTrue(motion.Animator.GetCurrentAnimatorStateInfo(0).IsName("Move"));
        }

        [UnityTest]
        public IEnumerator MovedAtTheMinersSpeed_ShowsThatSpeed_AndTheFeetStep()
        {
            CharacterMotion motion = MakePerson();
            Transform foot = motion.Animator.GetBoneTransform(HumanBodyBones.LeftFoot);
            yield return Walk(WorldScale.MinerWalkSpeed, 1f);
            Assert.AreEqual(WorldScale.MinerWalkSpeed, motion.Speed, 0.3f, "measured speed");
            Assert.AreEqual(motion.Speed, Shown(motion), 0.001f, "the animation is told");
            float back = 10f, front = -10f;
            float walked = 0f;
            while (walked < 1.2f)
            {
                yield return Walk(WorldScale.MinerWalkSpeed, 0.05f);
                walked += 0.05f;
                float along = _person.transform.InverseTransformPoint(foot.position).z;
                back = Mathf.Min(back, along);
                front = Mathf.Max(front, along);
            }
            Assert.Greater(front - back, 0.4f, "the foot steps forwards and back");

            for (int i = 0; i < 30; i++)
            {
                yield return null;
            }
            Assert.Less(motion.Speed, 0.05f, "stopping goes back to Idle");
        }

        [UnityTest]
        public IEnumerator Paused_TheStepsStop()
        {
            CharacterMotion motion = MakePerson();
            yield return Walk(WorldScale.MinerWalkSpeed, 0.8f);
            GameTimeSystem.Current.Pause();
            yield return null;
            float time = motion.Animator.GetCurrentAnimatorStateInfo(0).normalizedTime;
            float speed = motion.Speed;
            for (int i = 0; i < 10; i++)
            {
                yield return null;
            }
            Assert.AreEqual(time, motion.Animator.GetCurrentAnimatorStateInfo(0).normalizedTime, 0.0001f, "the pose holds");
            Assert.AreEqual(speed, motion.Speed, 0.0001f, "the speed is kept for afterwards");
        }

        [UnityTest]
        public IEnumerator DoubleSpeed_KeepsTheStepsMatched()
        {
            Assert.IsTrue(GameTimeSystem.Current.SetSpeed(2f));
            CharacterMotion motion = MakePerson();
            yield return Walk(WorldScale.MinerWalkSpeed, 1.5f);  // twice as far per real second
            Assert.AreEqual(2f, Time.timeScale, 0.001f);
            Assert.AreEqual(WorldScale.MinerWalkSpeed, motion.Speed, 0.3f, "same speed per game second, the clip plays twice as fast too");
        }

        [UnityTest]
        public IEnumerator AJump_IsNotWalking()
        {
            CharacterMotion motion = MakePerson();
            yield return null;
            yield return null;
            _person.transform.position += Vector3.right * 30f;
            yield return null;
            yield return null;
            Assert.Less(motion.Speed, 0.1f, "placing or loading does not start a run");
        }

        [UnityTest]
        public IEnumerator HiredPeople_AllHaveTheAnimation()
        {
            WorkerSystem workers = WorkerSystem.Current;
            Assert.AreEqual(HireResult.Success, workers.Hiring.TryHire(workers.Market.Candidates[0].Id, out GameId worker));
            Assert.AreEqual(GuardResult.Success, GuardSystem.Current.Hiring.TryHire(out GuardRecord guard));
            Assert.IsTrue(Object.FindAnyObjectByType<ThiefSpawner>().TrySpawnAt(new Vector3(27f, 0f, 0f), out ThiefView thief));
            yield return null;
            yield return null;
            Assert.IsTrue(Object.FindAnyObjectByType<MinerSpawner>().TryGetMiner(worker, out MinerView miner));
            Assert.IsTrue(Object.FindAnyObjectByType<GuardSpawner>().TryGetGuard(guard.Id, out GuardView guardView));
            foreach (GameObject model in new[] { miner.Model, guardView.Model, thief.Model })
            {
                Assert.IsNotNull(model);
                var motion = model.GetComponent<CharacterMotion>();
                Assert.IsNotNull(motion, model.name);
                Assert.IsNotNull(motion.Animator.runtimeAnimatorController, model.name);
                Assert.IsTrue(motion.Animator.isHuman, model.name);
                Assert.IsFalse(motion.Animator.applyRootMotion, model.name);
            }
        }
    }
}
