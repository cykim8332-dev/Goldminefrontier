using System.Collections;
using GoldMineFrontier.AI;
using GoldMineFrontier.Combat;
using GoldMineFrontier.Core;
using GoldMineFrontier.Economy;
using GoldMineFrontier.Mining;
using GoldMineFrontier.Raid;
using GoldMineFrontier.Workers;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GoldMineFrontier.Tests.PlayMode
{
    /// <summary>
    /// STEP 117: work and combat animation. A miner walks without its pickaxe, digs with it at its spot and stands catching its
    /// breath (pickaxe away) while resting; a guard shoots its rifle while fighting (a muzzle flash for each hit), the thief flinches when hit and falls when
    /// caught; with every animation switched off the same fight ends the same way (the look only reads the game). Runs at 3x.
    /// (채굴·휴식·공격·맞기·쓰러짐 동작, 곡괭이는 채굴 중에만, 동작을 꺼도 같은 결과)
    /// </summary>
    public class CharacterActionSceneTests
    {
        private WorkerSystem _workers;
        private MinerSpawner _miners;
        private GuardSpawner _guards;
        private ThiefSpawner _thieves;
        private GuardBehaviourController _guardBehaviour;

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            yield return SceneManager.LoadSceneAsync("TestMine", LoadSceneMode.Single);
            yield return null;
            ResetGame();
            // a thief at an empty vault runs at once — gold in the vault keeps it there (as in GuardBehaviourSceneTests)
            InventorySystem inventory = InventorySystem.Current;
            Assert.AreEqual(InventoryResult.Success, inventory.Inventory.TryAdd(inventory.NewTransactionId(),
                inventory.FindStorageFor(ResourceType.Gold), ResourceType.Gold, 1_000_000, "test"));
            _workers = WorkerSystem.Current;
            _miners = Object.FindAnyObjectByType<MinerSpawner>();
            _guards = Object.FindAnyObjectByType<GuardSpawner>();
            _thieves = Object.FindAnyObjectByType<ThiefSpawner>();
            _guardBehaviour = Object.FindAnyObjectByType<GuardBehaviourController>();
            GameTimeSystem.Current.Resume();
            GameTimeSystem.Current.SetSpeed(3f);
            yield return null;
        }

        [TearDown]
        public void TearDown()
        {
            GameTimeSystem.Current?.SetSpeed(1f);
            GameTimeSystem.Current?.Resume();
            Object.FindAnyObjectByType<ThiefSpawner>()?.Clear();
            ResetGame();
        }

        private static void ResetGame()
        {
            MiningSystem.Current?.Veins.ResetToNewGame();
            WorkerSystem.Current?.Jobs?.ResetToVeins();
            WorkerSystem.Current?.Roster.ResetToNewGame();
            WorkerSystem.Current?.Activities?.ResetToRoster();
            WorkerSystem.Current?.Market.ResetToNewGame();
            WorkerSystem.Current?.Payroll.ResetToNewGame();
            GuardSystem.Current?.ResetToNewGame();
            CombatSystem.Current?.ResetToNewGame();
            EconomySystem.Current?.Wallet?.ResetToNewGame();
            InventorySystem.Current?.Inventory?.ResetToNewGame();
            GameTimeSystem.Current?.Clock?.ResetToNewGame(); // the fights and digging use hours of game time: later tests expect day 1
        }

        private static IEnumerator WaitFor(System.Func<bool> condition, float realSeconds)
        {
            float deadline = Time.realtimeSinceStartup + realSeconds;
            while (!condition() && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }
        }

        private static string StateOf(CharacterMotion motion)
        {
            AnimatorStateInfo info = motion.Animator.GetCurrentAnimatorStateInfo(0);
            foreach (string name in new[] { "Move", "Mine", "Rest", "ShootRifle", "ShootPistol", "Down", "Hit" })
            {
                if (info.IsName(name))
                {
                    return name;
                }
            }
            return "?";
        }

        private static CharacterMotion Watched(GameObject model)
        {
            Assert.IsNotNull(model);
            var motion = model.GetComponent<CharacterMotion>();
            Assert.IsNotNull(motion, model.name);
            motion.Animator.cullingMode = AnimatorCullingMode.AlwaysAnimate; // works off screen too
            return motion;
        }

        [UnityTest]
        public IEnumerator Miner_WalksEmptyHanded_DigsWithThePickaxe_RestsWithoutIt()
        {
            Assert.AreEqual(HireResult.Success, _workers.Hiring.TryHire(_workers.Market.Candidates[0].Id, out GameId id));
            yield return null;
            yield return null;
            Assert.IsTrue(_miners.TryGetMiner(id, out MinerView miner));
            CharacterMotion motion = Watched(miner.Model);
            Assert.AreSame(motion, miner.Motion);
            Assert.IsNotNull(motion.Tool, "a pickaxe in the hand");
            Assert.IsFalse(motion.Tool.activeSelf, "put away while not mining");

            GameId veinId = MiningSystem.Current.Veins.FindBySite("test_a");
            Assert.AreEqual(AssignResult.Success, _workers.Jobs.TryAssign(id, veinId));
            yield return null;
            yield return null;
            Assert.AreEqual(MinerActivity.Moving, _workers.Activities.Get(id));
            Assert.AreEqual(CharacterAction.Move, motion.Action, "walks");
            Assert.IsFalse(motion.Tool.activeSelf, "walks without the pickaxe out");

            yield return WaitFor(() => _workers.Activities.Get(id) == MinerActivity.Mining, 30f);
            Assert.AreEqual(MinerActivity.Mining, _workers.Activities.Get(id));
            yield return null;
            Assert.AreEqual(CharacterAction.Mine, motion.Action, "digs at its spot");
            Assert.IsTrue(motion.Tool.activeSelf, "with the pickaxe");
            yield return WaitFor(() => StateOf(motion) == "Mine", 3f);
            Assert.AreEqual("Mine", StateOf(motion), "the digging clip plays");
            OreVeinView vein = System.Array.Find(Object.FindObjectsByType<OreVeinView>(FindObjectsSortMode.None), v => v.VeinId == veinId);
            Assert.IsNotNull(vein);
            Vector3 toVein = vein.transform.position - miner.transform.position;
            toVein.y = 0f;
            Assert.Greater(Vector3.Dot(miner.transform.forward, toVein.normalized), 0.95f, "digs facing its vein (seen on the phone)");
            Transform hand = motion.Animator.GetBoneTransform(HumanBodyBones.RightHand);
            Assert.AreSame(hand, motion.Tool.transform.parent, "held in the right hand");
            Vector3 towards = motion.OtherHand.position - motion.Tool.transform.position;
            Assert.Greater(Vector3.Dot(motion.Tool.transform.up, towards.normalized), 0.95f, "the handle runs through both hands");

            // paused, so a fresh miner is not sent back to work on the next game minute; its animation runs on real time
            GameTimeSystem.Current.Pause();
            motion.Animator.updateMode = AnimatorUpdateMode.UnscaledTime;
            Assert.AreEqual(MinerActivityResult.Success, _workers.Activities.TryChange(id, MinerActivity.Resting));
            yield return null;
            Assert.AreEqual(CharacterAction.Rest, motion.Action, "rests standing");
            Assert.IsFalse(motion.Tool.activeSelf, "the pickaxe is put away");
            yield return WaitFor(() => StateOf(motion) == "Rest", 3f);
            Assert.AreEqual("Rest", StateOf(motion));
        }

        // a guard and a thief in its zone, until the thief is caught and gone; returns the guard's hits
        private IEnumerator Fight(bool animated, System.Action<int> hits, System.Action<string> seen)
        {
            Assert.AreEqual(GuardResult.Success, GuardSystem.Current.Hiring.TryHire(out GuardRecord guard));
            yield return null;
            Assert.IsTrue(_guards.TryGetGuard(guard.Id, out GuardView guardView));
            Assert.IsTrue(_thieves.TrySpawnAt(_guards.ZoneCenter + new Vector3(0f, 0f, _guards.ZoneRadius - 1f), out ThiefView thief));
            GameId thiefId = thief.UnitId;
            CharacterMotion guardMotion = Watched(guardView.Model), thiefMotion = Watched(thief.Model);
            Assert.IsTrue(guardMotion.Tool != null && guardMotion.Tool.activeSelf, "the guard holds its rifle");
            Assert.IsTrue(thiefMotion.Tool != null && thiefMotion.Tool.activeSelf, "the thief holds its revolver");
            if (!animated)
            {
                foreach (CharacterMotion m in new[] { guardMotion, thiefMotion })
                {
                    m.Animator.enabled = false;
                    m.enabled = false;
                }
            }
            int landedBefore = _guardBehaviour.AttacksLanded;
            bool strike = false, flinch = false, fell = false, far = false;
            for (float t = 0f; t < 40f && CombatSystem.Current.Roster.Contains(thiefId); t += Time.unscaledDeltaTime)
            {
                yield return null;
                strike |= guardMotion.Action == CharacterAction.ShootRifle;
                far |= thief != null && guardMotion.Action == CharacterAction.ShootRifle
                    && CombatPositions.FlatDistance(guardView.transform.position, thief.transform.position) > 4f;
                flinch |= thief != null && thiefMotion.Hits > 0;
                fell |= thief != null && thiefMotion.Action == CharacterAction.Down && thief.IsLyingDown;
            }
            Assert.IsFalse(CombatSystem.Current.Roster.Contains(thiefId), "the thief was caught and taken away");
            hits(_guardBehaviour.AttacksLanded - landedBefore);
            if (animated)
            {
                Assert.AreEqual(_guardBehaviour.AttacksLanded - landedBefore, guardMotion.Shots, "one muzzle flash for each hit");
            }
            seen((strike ? "strike " : "") + (far ? "far " : "") + (flinch ? "flinch " : "") + (fell ? "fell" : ""));
        }

        [UnityTest]
        public IEnumerator Fight_ShowsShotsFlinchAndFall_AndEndsTheSameWithTheAnimationOff()
        {
            int animatedHits = 0, plainHits = 0;
            string seen = "";
            yield return Fight(true, h => animatedHits = h, s => seen = s);
            Assert.AreEqual("strike far flinch fell", seen, "the guard shot its rifle from afar, the thief flinched and fell");

            ResetGame();
            InventorySystem inventory = InventorySystem.Current;
            Assert.AreEqual(InventoryResult.Success, inventory.Inventory.TryAdd(inventory.NewTransactionId(),
                inventory.FindStorageFor(ResourceType.Gold), ResourceType.Gold, 1_000_000, "test"));
            yield return null;
            yield return Fight(false, h => plainHits = h, s => { });
            Assert.AreEqual(animatedHits, plainHits, "the same number of hits catches the thief: the look changes no fight");
            Assert.GreaterOrEqual(plainHits, 6, "60 health / 10 a hit");
        }
    }
}
