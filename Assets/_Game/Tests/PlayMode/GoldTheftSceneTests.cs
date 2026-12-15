using System.Collections;
using GoldMineFrontier.Combat;
using GoldMineFrontier.Core;
using GoldMineFrontier.Economy;
using GoldMineFrontier.Raid;
using GoldMineFrontier.UI;
using GoldMineFrontier.Workers;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GoldMineFrontier.Tests.PlayMode
{
    /// <summary>
    /// STEP 104: gold theft in the test mine (no guards) — with 120 g in the vault a thief takes 50 g when its steal time is over (the
    /// vault and the HUD drop by exactly that, it carries the gold sack, a red "Thief stole 50.00 g!" notice), runs with it; caught on
    /// the way in it takes nothing; at an empty vault it runs at once. Runs at 3x game speed.
    /// (금 탈취: 50 g 차감·자루·알림, 도착 전 제압 시 0, 빈 창고 즉시 도주)
    /// </summary>
    public class GoldTheftSceneTests
    {
        private const long Gram = 1000;
        private static readonly Vector3 EastEdge = new Vector3(28.5f, 0f, 0f);

        private ThiefSpawner _spawner;
        private ThiefController _controller;
        private InventorySystem _inventory;
        private long _startMinute;

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            yield return SceneManager.LoadSceneAsync("TestMine", LoadSceneMode.Single);
            yield return null;
            GuardSystem.Current.ResetToNewGame();
            CombatSystem.Current.ResetToNewGame();
            EconomySystem.Current.Wallet.ResetToNewGame();
            _inventory = InventorySystem.Current;
            _inventory.Inventory.ResetToNewGame();
            _spawner = Object.FindAnyObjectByType<ThiefSpawner>();
            _controller = Object.FindAnyObjectByType<ThiefController>();
            _startMinute = GameTimeSystem.Current.Clock.TotalMinutes;
            GameTimeSystem.Current.Resume();
            GameTimeSystem.Current.SetSpeed(3f);
            yield return null;
            Assert.IsNotNull(_controller.Ledger, "the theft ledger is ready");
            Assert.AreEqual(50 * Gram, _controller.Ledger.MaxPerThief, "up to 50 g a thief");
        }

        [TearDown]
        public void TearDown()
        {
            GameTimeSystem.Current?.SetSpeed(1f);
            GameTimeSystem.Current?.Clock?.SetTime(_startMinute);
            Object.FindAnyObjectByType<ThiefSpawner>()?.Clear();
            GuardSystem.Current?.ResetToNewGame();
            CombatSystem.Current?.ResetToNewGame();
            EconomySystem.Current?.Wallet?.ResetToNewGame();
            InventorySystem.Current?.Inventory?.ResetToNewGame();
        }

        private GameId VaultId => _inventory.FindStorageFor(ResourceType.Gold);

        private long Vault => _inventory.Inventory.GetAmount(VaultId, ResourceType.Gold);

        private void PutGold(long mg) => Assert.AreEqual(InventoryResult.Success,
            _inventory.Inventory.TryAdd(_inventory.NewTransactionId(), VaultId, ResourceType.Gold, mg, "test"));

        private ThiefMode Mode(GameId id) => _controller.Tactics.ModeOf(id);

        [UnityTest]
        public IEnumerator Thief_Takes50gWhenItsTimeIsOver_VaultDropsExactly_SackAndNotice()
        {
            PutGold(120 * Gram);
            Assert.IsTrue(_spawner.TrySpawnAt(EastEdge, out ThiefView thief));
            GameId id = thief.UnitId;
            bool sawStealing = false;
            for (float t = 0f; t < 40f && _controller.Thefts == 0; t += Time.unscaledDeltaTime)
            {
                yield return null;
                if (Mode(id) == ThiefMode.Stealing)
                {
                    sawStealing = true;
                    Assert.AreEqual(120 * Gram, Vault, "nothing taken while it waits");
                    Assert.IsFalse(thief.IsCarryingGold);
                }
            }
            Assert.IsTrue(sawStealing, "it waited at the vault");
            Assert.AreEqual(1, _controller.Thefts, "it stole");
            Assert.AreEqual(70 * Gram, Vault, "the vault lost exactly 50 g");
            Assert.AreEqual(50 * Gram, _controller.Ledger.CarriedBy(id), "written down for this thief");
            Assert.AreEqual(120 * Gram, Vault + _controller.Ledger.TotalCarried, "no gold made or lost");
            Assert.IsTrue(thief.IsCarryingGold, "gold sack on its back");
            BuildNotice notice = Object.FindAnyObjectByType<BuildNotice>();
            Assert.IsTrue(notice.IsShowing);
            Assert.AreEqual("Thief stole 50.00 g!", notice.Text.text);
            Assert.AreEqual(BuildNotice.AlarmColor, notice.Text.color);
            yield return null;
            Assert.AreEqual(HudFormat.GoldText(70 * Gram), Object.FindAnyObjectByType<HudController>().GoldText.text, "the HUD shows the loss");
            Assert.AreEqual(ThiefMode.Fleeing, Mode(id), "runs with the gold");
            for (int i = 0; i < 30; i++)
            {
                yield return null;
            }
            Assert.AreEqual(1, _controller.Thefts, "it steals once");
            Assert.AreEqual(70 * Gram, Vault);
        }

        [UnityTest]
        public IEnumerator ThiefCaughtOnTheWayIn_TakesNothing()
        {
            PutGold(120 * Gram);
            Assert.IsTrue(_spawner.TrySpawnAt(EastEdge, out ThiefView thief));
            GameId id = thief.UnitId;
            yield return null;
            Assert.IsTrue(CombatSystem.Current.Roster.TryGet(id, out CombatUnit unit));
            unit.SetHealth(0);
            for (float t = 0f; t < 5f && CombatSystem.Current.Roster.Contains(id); t += Time.unscaledDeltaTime)
            {
                yield return null;
            }
            Assert.AreEqual(0, _controller.Thefts);
            Assert.AreEqual(120 * Gram, Vault, "the vault keeps its gold");
            Assert.AreEqual(0, _controller.Ledger.Count);
        }

        [UnityTest]
        public IEnumerator EmptyVault_ThiefRunsAtOnce_EmptyHanded()
        {
            Assert.AreEqual(0, Vault);
            Assert.IsTrue(_spawner.TrySpawnAt(EastEdge, out ThiefView thief));
            GameId id = thief.UnitId;
            Vector3 entrance = RaidTarget.All[0].Entrance;
            bool atVault = false;
            for (float t = 0f; t < 20f && !atVault; t += Time.unscaledDeltaTime)
            {
                yield return null;
                atVault = CombatPositions.FlatDistance(thief.transform.position, entrance) <= 1.5f || Mode(id) != ThiefMode.Approaching;
            }
            Assert.IsTrue(atVault, "it got to the vault");
            long arrived = GameTimeSystem.Current.Clock.TotalMinutes;
            for (int i = 0; i < 5; i++)
            {
                yield return null;
            }
            Assert.AreEqual(ThiefMode.Fleeing, Mode(id), "nothing to steal: it does not wait");
            Assert.LessOrEqual(GameTimeSystem.Current.Clock.TotalMinutes - arrived, 2, "not 10 minutes");
            Assert.IsFalse(_controller.Tactics.StealOrdered(id));
            Assert.AreEqual(0, _controller.Thefts);
            Assert.IsFalse(thief.IsCarryingGold);
        }
    }
}
