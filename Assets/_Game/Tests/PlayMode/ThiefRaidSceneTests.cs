using System.Collections;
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
    /// STEP 102: thieves in the test mine (no guards) — a thief from the map edge walks to the gold vault, stays there, runs to the nearest
    /// edge and leaves (escape event); a caught thief lies down and disappears; a hurt thief runs away slower; with no vault to go for it
    /// runs at once. Runs at 3x game speed.
    /// (도둑: 창고 접근·훔치기·도주 성공, 제압 후 사라짐, 다친 도주 느림, 목표 없으면 도주)
    /// </summary>
    public class ThiefRaidSceneTests
    {
        private static readonly Vector3 EastEdge = new Vector3(28.5f, 0f, 0f);

        private ThiefSpawner _spawner;
        private ThiefController _controller;
        private int _escapes;
        private EventBus _events;

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            yield return SceneManager.LoadSceneAsync("TestMine", LoadSceneMode.Single);
            yield return null;
            GuardSystem.Current.ResetToNewGame();
            CombatSystem.Current.ResetToNewGame();
            EconomySystem.Current.Wallet.ResetToNewGame();
            _spawner = Object.FindAnyObjectByType<ThiefSpawner>();
            _controller = Object.FindAnyObjectByType<ThiefController>();
            Assert.IsNotNull(_spawner, "thief spawner in the scene");
            Assert.IsNotNull(_controller, "thief controller in the scene");
            Assert.AreEqual(1, RaidTarget.All.Count, "the gold vault is a thief target");
            Assert.IsTrue(RaidTarget.HoldsGold);
            _escapes = 0;
            _events = GameBootstrap.Instance.Events;
            _events.Subscribe<ThiefEscapedEvent>(OnEscaped);
            GameTimeSystem.Current.Resume();
            GameTimeSystem.Current.SetSpeed(3f);
            yield return null;
        }

        [TearDown]
        public void TearDown()
        {
            _events?.Unsubscribe<ThiefEscapedEvent>(OnEscaped);
            GameTimeSystem.Current?.SetSpeed(1f);
            Object.FindAnyObjectByType<ThiefSpawner>()?.Clear();
            GuardSystem.Current?.ResetToNewGame();
            CombatSystem.Current?.ResetToNewGame();
            EconomySystem.Current?.Wallet?.ResetToNewGame();
            InventorySystem.Current?.Inventory?.ResetToNewGame();
        }

        private void OnEscaped(ThiefEscapedEvent e) => _escapes++;

        private ThiefMode Mode(GameId id) => _controller.Tactics.ModeOf(id);

        private ThiefView Spawn()
        {
            Assert.IsTrue(_spawner.TrySpawnAt(EastEdge, out ThiefView thief));
            Assert.AreEqual(3.0f, thief.Mover.Speed, 0.001f, "the thief card's speed");
            return thief;
        }

        [UnityTest]
        public IEnumerator Thief_WalksToTheVault_Steals_RunsToTheEdge_AndLeaves()
        {
            // STEP 104: a thief at an empty vault runs at once, so put gold in to see it stay the steal time
            InventorySystem inventory = InventorySystem.Current;
            Assert.AreEqual(InventoryResult.Success, inventory.Inventory.TryAdd(inventory.NewTransactionId(),
                inventory.FindStorageFor(ResourceType.Gold), ResourceType.Gold, 10_000, "test"));
            ThiefView thief = Spawn();
            GameId id = thief.UnitId;
            Vector3 entrance = RaidTarget.All[0].Entrance;
            yield return null;
            Assert.AreEqual(ThiefMode.Approaching, Mode(id));
            bool stole = false;
            for (float t = 0f; t < 20f && !stole; t += Time.unscaledDeltaTime)
            {
                yield return null;
                stole = Mode(id) == ThiefMode.Stealing;
            }
            Assert.IsTrue(stole, "reached the vault");
            Assert.LessOrEqual(CombatPositions.FlatDistance(thief.transform.position, entrance), 1.5f, "in front of the vault");
            bool fled = false;
            for (float t = 0f; t < 20f && !fled; t += Time.unscaledDeltaTime)
            {
                yield return null;
                fled = Mode(id) == ThiefMode.Fleeing;
            }
            Assert.IsTrue(fled, "runs after the steal time");
            Assert.IsFalse(_controller.Tactics.IsWounded(id), "not hurt");
            for (float t = 0f; t < 20f && CombatSystem.Current.Roster.Contains(id); t += Time.unscaledDeltaTime)
            {
                yield return null;
            }
            Assert.IsFalse(CombatSystem.Current.Roster.Contains(id), "left the map");
            Assert.AreEqual(0, _spawner.Count);
            Assert.AreEqual(1, _escapes, "one escape event");
            Assert.AreEqual(1, _controller.Escaped);
        }

        [UnityTest]
        public IEnumerator CaughtThief_LiesDown_AndDisappears()
        {
            ThiefView thief = Spawn();
            GameId id = thief.UnitId;
            yield return null;
            Assert.IsTrue(CombatSystem.Current.Roster.TryGet(id, out CombatUnit unit));
            unit.SetHealth(0);
            yield return null;
            Assert.AreEqual(ThiefMode.Down, Mode(id));
            Assert.IsTrue(thief.IsLyingDown, "lies on the ground");
            for (float t = 0f; t < 5f && CombatSystem.Current.Roster.Contains(id); t += Time.unscaledDeltaTime)
            {
                yield return null;
            }
            Assert.IsFalse(CombatSystem.Current.Roster.Contains(id), "taken away after a few seconds");
            Assert.AreEqual(1, _controller.Caught);
            Assert.AreEqual(0, _escapes, "caught is not an escape");
        }

        [UnityTest]
        public IEnumerator HurtThief_RunsAwaySlower()
        {
            ThiefView thief = Spawn();
            GameId id = thief.UnitId;
            for (int i = 0; i < 20; i++)
            {
                yield return null; // walk in a little
            }
            Assert.IsTrue(CombatSystem.Current.Roster.TryGet(id, out CombatUnit unit));
            unit.SetHealth(15);
            yield return null;
            Assert.AreEqual(ThiefMode.Fleeing, Mode(id));
            Assert.IsTrue(thief.IsWounded);
            Assert.AreEqual(2.0f, thief.Mover.Speed, 0.001f, "hurt: 2.0 m/s, slower than a guard");
            for (float t = 0f; t < 20f && CombatSystem.Current.Roster.Contains(id); t += Time.unscaledDeltaTime)
            {
                yield return null;
            }
            Assert.AreEqual(1, _escapes, "got away at the edge");
        }

        [UnityTest]
        public IEnumerator NoVaultToGoFor_RunsAtOnce()
        {
            RaidTarget vault = RaidTarget.All[0];
            vault.enabled = false;
            try
            {
                Assert.IsTrue(_spawner.TrySpawnAt(new Vector3(20f, 0f, 0f), out ThiefView thief));
                yield return null;
                Assert.AreEqual(ThiefMode.Fleeing, Mode(thief.UnitId), "nothing to steal: leaves");
            }
            finally
            {
                vault.enabled = true;
            }
        }
    }
}
