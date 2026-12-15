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
    /// STEP 105: settling stolen gold in the test mine (no guards) — a thief with the sack that falls gives the 50 g back at once (the
    /// vault is whole again, the sack goes, a green "Recovered 50.00 g!" notice); one that gets away makes the loss final (a red
    /// "Thief escaped with 50.00 g!" notice); with the vault full the gold waits and goes in once there is room. Runs at 3x game speed.
    /// (금 회수·손실 확정: 쓰러지면 즉시 회수, 도주하면 손실, 창고 꽉 차면 대기 후 입고)
    /// </summary>
    public class GoldRecoverySceneTests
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

        private void TakeGold(long mg) => Assert.AreEqual(InventoryResult.Success,
            _inventory.Inventory.TryRemove(_inventory.NewTransactionId(), VaultId, ResourceType.Gold, mg, "test"));

        // Brings a thief in from the east edge and waits until it stole.
        private IEnumerator SpawnAndWaitForTheft(System.Action<ThiefView> got)
        {
            Assert.IsTrue(_spawner.TrySpawnAt(EastEdge, out ThiefView thief));
            for (float t = 0f; t < 40f && _controller.Thefts == 0; t += Time.unscaledDeltaTime)
            {
                yield return null;
            }
            Assert.AreEqual(1, _controller.Thefts, "it stole");
            Assert.IsTrue(thief.IsCarryingGold);
            got(thief);
        }

        private static void KnockDown(GameId id)
        {
            Assert.IsTrue(CombatSystem.Current.Roster.TryGet(id, out CombatUnit unit));
            unit.SetHealth(0);
        }

        [UnityTest]
        public IEnumerator ThiefWithGoldFalls_TheGoldGoesBackAtOnce_SackGone_GreenNotice()
        {
            PutGold(120 * Gram);
            ThiefView thief = null;
            yield return SpawnAndWaitForTheft(v => thief = v);
            GameId id = thief.UnitId;
            Assert.AreEqual(70 * Gram, Vault);
            KnockDown(id);
            for (int i = 0; i < 5 && _controller.Ledger.CarriedBy(id) > 0; i++)
            {
                yield return null;
            }
            Assert.IsTrue(CombatSystem.Current.Roster.Contains(id), "still lying on the ground");
            Assert.AreEqual(120 * Gram, Vault, "the vault is whole again");
            Assert.IsFalse(thief.IsCarryingGold, "the sack is gone");
            Assert.IsTrue(_controller.Ledger.TryGetRecord(id, out TheftRecord record));
            Assert.AreEqual(StolenGoldOutcome.Recovered, record.Outcome);
            Assert.AreEqual(50 * Gram, record.Recovered);
            Assert.IsTrue(_controller.Ledger.IsBalanced);
            BuildNotice notice = Object.FindAnyObjectByType<BuildNotice>();
            Assert.IsTrue(notice.IsShowing);
            Assert.AreEqual("Recovered 50.00 g!", notice.Text.text);
            Assert.AreNotEqual(BuildNotice.AlarmColor, notice.Text.color, "green, not the alarm red");
            for (float t = 0f; t < 5f && CombatSystem.Current.Roster.Contains(id); t += Time.unscaledDeltaTime)
            {
                yield return null;
            }
            Assert.AreEqual(1, _controller.Caught);
            Assert.AreEqual(120 * Gram, Vault, "given back once, not twice");
            Assert.AreEqual(50 * Gram, _controller.Ledger.TotalRecovered);
        }

        [UnityTest]
        public IEnumerator ThiefGetsAwayWithGold_TheLossIsFinal_RedNotice()
        {
            PutGold(120 * Gram);
            ThiefView thief = null;
            yield return SpawnAndWaitForTheft(v => thief = v);
            GameId id = thief.UnitId;
            for (float t = 0f; t < 40f && _controller.Escaped == 0; t += Time.unscaledDeltaTime)
            {
                yield return null;
            }
            Assert.AreEqual(1, _controller.Escaped, "it got away");
            Assert.AreEqual(70 * Gram, Vault, "the 50 g stay gone");
            Assert.IsTrue(_controller.Ledger.TryGetRecord(id, out TheftRecord record));
            Assert.AreEqual(StolenGoldOutcome.Lost, record.Outcome);
            Assert.AreEqual(50 * Gram, _controller.Ledger.TotalLost);
            Assert.AreEqual(0, _controller.Ledger.TotalCarried);
            Assert.IsTrue(_controller.Ledger.IsBalanced);
            BuildNotice notice = Object.FindAnyObjectByType<BuildNotice>();
            Assert.IsTrue(notice.IsShowing);
            Assert.AreEqual("Thief escaped with 50.00 g!", notice.Text.text);
            Assert.AreEqual(BuildNotice.AlarmColor, notice.Text.color);
        }

        [UnityTest]
        public IEnumerator VaultFull_GoldWaits_ThenGoesInWhenThereIsRoom()
        {
            PutGold(120 * Gram);
            ThiefView thief = null;
            yield return SpawnAndWaitForTheft(v => thief = v);
            GameId id = thief.UnitId;
            long room = _inventory.Inventory.GetFreeSpace(VaultId, ResourceType.Gold);
            PutGold(room - 20 * Gram);
            long full = Vault + 20 * Gram;
            KnockDown(id);
            for (int i = 0; i < 5 && _controller.Ledger.CarriedBy(id) > 0; i++)
            {
                yield return null;
            }
            Assert.AreEqual(full, Vault, "only what fits went in");
            Assert.AreEqual(30 * Gram, _controller.Ledger.TotalReturning, "the rest waits");
            Assert.IsTrue(_controller.Ledger.IsBalanced);
            TakeGold(100 * Gram);
            yield return null;
            yield return null;
            Assert.AreEqual(0, _controller.Ledger.TotalReturning, "put in once there was room");
            Assert.AreEqual(full - 100 * Gram + 30 * Gram, Vault);
            Assert.IsTrue(_controller.Ledger.TryGetRecord(id, out TheftRecord record));
            Assert.AreEqual(StolenGoldOutcome.Recovered, record.Outcome);
            Assert.AreEqual(50 * Gram, record.Recovered);
        }
    }
}
