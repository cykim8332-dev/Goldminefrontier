using System.Collections;
using GoldMineFrontier.Combat;
using GoldMineFrontier.Core;
using GoldMineFrontier.Data;
using NUnit.Framework;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GoldMineFrontier.Tests.PlayMode
{
    /// <summary>
    /// STEP 098: the combat system starts in the test mine with the checked guard and thief cards and an empty roster, and its
    /// characters get ids from the game's id generator.
    /// (전투 시스템이 시험 광산에서 경비원·도둑 카드와 빈 명단으로 시작하는지)
    /// </summary>
    public class CombatSystemTests
    {
        private CombatSystem _system;

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            yield return SceneManager.LoadSceneAsync("TestMine", LoadSceneMode.Single);
            yield return null;
            _system = CombatSystem.Current;
            Assert.IsNotNull(_system, "Combat started");
            _system.ResetToNewGame(); // the system outlives scene loads; start every test from a new game
        }

        [TearDown]
        public void TearDown()
        {
            CombatSystem.Current?.ResetToNewGame();
        }

        [Test]
        public void CombatSystem_IsSetUp_WithTheCards_AndNoCharacters()
        {
            Assert.AreSame(GameBootstrap.Instance.transform, _system.transform.parent, "child of GameBootstrap");
            Assert.AreEqual(SystemInitOrder.Domains + 30, _system.InitOrder, "starts with the domains");
            Assert.AreEqual("combatant.guard", _system.Guard.DefinitionId);
            Assert.AreEqual(CombatFaction.Ally, _system.Guard.Faction);
            Assert.AreEqual("combatant.thief", _system.Thief.DefinitionId);
            Assert.AreEqual(CombatFaction.Enemy, _system.Thief.Faction);
            Assert.AreEqual(0, _system.Roster.Count, "a new game has no guards or thieves (hiring: STEP 100, raids: STEP 102)");
        }

        [Test]
        public void Characters_GetIdsFromTheGame()
        {
            IdGenerator ids = GameBootstrap.Instance.Ids;
            long lastGuard = ids.LastIssued(EntityKind.Guard);
            long lastThief = ids.LastIssued(EntityKind.Thief);
            Assert.IsTrue(_system.Roster.TryAdd(_system.Guard, out CombatUnit guard));
            Assert.IsTrue(_system.Roster.TryAdd(_system.Thief, out CombatUnit thief));
            Assert.AreEqual(new GameId(EntityKind.Guard, lastGuard + 1), guard.Id);
            Assert.AreEqual(new GameId(EntityKind.Thief, lastThief + 1), thief.Id);
            Assert.IsTrue(guard.IsEnemyOf(thief));
            Assert.AreEqual(100, guard.Health);
            Assert.AreEqual(60, thief.Health);
        }

        [UnityTest]
        public IEnumerator Resolver_FollowsGameTime_AndMinutesStandTheGuardUp()
        {
            GameTimeSystem time = GameTimeSystem.Current;
            Assert.IsTrue(_system.Roster.TryAdd(_system.Guard, out CombatUnit guard));
            Assert.IsTrue(_system.Roster.TryAdd(_system.Thief, out CombatUnit thief));
            try
            {
                time.Pause();
                double before = _system.Resolver.Now;
                for (int i = 0; i < 5; i++)
                {
                    yield return null;
                }
                Assert.AreEqual(before, _system.Resolver.Now, 1e-9, "the combat clock stands still while paused");
                time.Resume();
                for (int i = 0; i < 5; i++)
                {
                    yield return null;
                }
                Assert.Greater(_system.Resolver.Now, before, "and runs with the game");

                guard.SetHealth(6);
                Assert.AreEqual(AttackResult.Success, _system.Resolver.TryAttack(thief.Id, guard.Id, 1f, 1, out _));
                Assert.IsTrue(guard.IsDown);
                long down = guard.DownSinceMinute;
                GameBootstrap.Instance.Events.Publish(new GameMinutePassedEvent(down + 59));
                Assert.IsTrue(guard.IsDown, "59 minutes");
                GameBootstrap.Instance.Events.Publish(new GameMinutePassedEvent(down + 60));
                Assert.IsFalse(guard.IsDown, "the system passes game minutes to the resolver");
                Assert.AreEqual(50, guard.Health);
            }
            finally
            {
                time.Resume();
            }
        }
    }
}
