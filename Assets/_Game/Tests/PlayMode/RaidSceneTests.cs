using System.Collections;
using GoldMineFrontier.Combat;
using GoldMineFrontier.Construction;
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
    /// STEP 106 in the test mine (3x game speed, no guards): the development raid shows the red warning and the marker, an hour later
    /// 2 to 3 thieves come in on that side, once all are caught the result window opens; a raid that gets away shows the loss, breaks
    /// the vault door and the vault window repairs it for $200; a reinforced vault (level 2) keeps a thief 20 minutes; thieves never
    /// come in inside the guard zone (KI-032).
    /// (습격 통합: 경고 → 등장 → 종료·결과 창, 도주 손실·문 피해·수리, 강화 금 창고, 경비 구역 밖 등장)
    /// </summary>
    public class RaidSceneTests
    {
        private const long Gram = 1000;
        private static readonly Vector3 EastEdge = new Vector3(28.5f, 0f, 0f);

        private RaidDirector _director;
        private ThiefSpawner _spawner;
        private ThiefController _controller;
        private RaidTarget _vault;
        private SelectionController _selection;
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
            _director = Object.FindAnyObjectByType<RaidDirector>();
            _spawner = Object.FindAnyObjectByType<ThiefSpawner>();
            _controller = Object.FindAnyObjectByType<ThiefController>();
            _vault = Object.FindAnyObjectByType<RaidTarget>();
            _selection = Object.FindAnyObjectByType<SelectionController>();
            _director.ResetToNewGame();
            _vault.ResetToNewGame();
            _startMinute = GameTimeSystem.Current.Clock.TotalMinutes;
            GameTimeSystem.Current.Resume();
            GameTimeSystem.Current.SetSpeed(3f);
            yield return null;
        }

        [TearDown]
        public void TearDown()
        {
            Object.FindAnyObjectByType<SelectionController>()?.SetSelection(null);
            Object.FindAnyObjectByType<RaidDirector>()?.ResetToNewGame();
            RaidTarget vault = Object.FindAnyObjectByType<RaidTarget>();
            if (vault != null)
            {
                vault.ResetToNewGame();
                SetVaultLevel(vault, 0);
                vault.SetUpgradeLevel(0);
            }
            Object.FindAnyObjectByType<RaidResultPanel>()?.Close();
            GameTimeSystem.Current?.SetSpeed(1f);
            GameTimeSystem.Current?.Clock?.SetTime(_startMinute);
            Object.FindAnyObjectByType<ThiefSpawner>()?.Clear();
            GuardSystem.Current?.ResetToNewGame();
            CombatSystem.Current?.ResetToNewGame();
            EconomySystem.Current?.Wallet?.ResetToNewGame();
            InventorySystem.Current?.Inventory?.ResetToNewGame();
        }

        private static void SetVaultLevel(RaidTarget vault, int level)
        {
            PlacedBuilding building = vault.GetComponent<PlacedBuilding>();
            Assert.IsNotNull(building, "the vault is a placed building");
            Assert.AreEqual(BuildingResult.Success, ConstructionSystem.Current.Buildings.TrySetLevel(building.Id, level));
        }

        private GameId VaultId => _inventory.FindStorageFor(ResourceType.Gold);

        private void PutGold(long mg) => Assert.AreEqual(InventoryResult.Success,
            _inventory.Inventory.TryAdd(_inventory.NewTransactionId(), VaultId, ResourceType.Gold, mg, "test"));

        private IEnumerator WaitFor(System.Func<bool> done, float seconds)
        {
            for (float t = 0f; t < seconds && !done(); t += Time.unscaledDeltaTime)
            {
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator DevRaid_WarningThenThieves_AllCaught_ResultWindow()
        {
            GuardPostPanel post = Object.FindAnyObjectByType<GuardPostPanel>();
            _selection.SetSelection(post.Post);
            yield return null;
            Assert.IsTrue(post.DevRaidButton.gameObject.activeSelf, "development button shows in the editor");
            Assert.IsTrue(post.DevRaidButton.interactable);
            Assert.IsTrue(post.OnDevRaidClicked());
            Assert.AreEqual(RaidState.Warning, _director.State);
            Assert.IsFalse(post.OnDevRaidClicked(), "one raid at a time");
            yield return null;
            Assert.IsFalse(post.DevRaidButton.interactable);
            RaidBanner banner = Object.FindAnyObjectByType<RaidBanner>();
            Assert.IsTrue(banner.IsShowing);
            Assert.AreEqual(RaidFormat.WarningText(_director.Plan.Side), banner.Text.text);
            Assert.IsTrue(_director.WarningMarker.activeSelf, "red marker on that side");
            _selection.SetSelection(null);

            GameTimeSystem.Current.Clock.SetTime(_director.Plan.ArriveMinute);
            yield return WaitFor(() => _director.State == RaidState.Active, 10f);
            Assert.AreEqual(RaidState.Active, _director.State);
            int n = _director.RaidThieves.Count;
            RaidRules.Default.ThievesOn(_director.Plan.Day, out int fewest, out int most); // 2-3, more on later days (STEP 133)
            Assert.That(n, Is.InRange(fewest, most));
            Assert.AreEqual(_director.Plan.Thieves, n);
            Assert.IsFalse(_director.WarningMarker.activeSelf);
            yield return null;
            Assert.AreEqual(RaidFormat.ActiveText(_director.Plan.Side), banner.Text.text);

            foreach (GameId id in _director.RaidThieves)
            {
                Assert.IsTrue(CombatSystem.Current.Roster.TryGet(id, out CombatUnit unit));
                unit.SetHealth(0);
            }
            yield return WaitFor(() => _director.RaidsEnded > 0, 10f);
            Assert.AreEqual(1, _director.RaidsEnded, "the raid is over");
            Assert.AreEqual(RaidState.Idle, _director.State);
            Assert.AreEqual(n, _director.LastSummary.Caught);
            Assert.AreEqual(0, _director.LastSummary.Escaped);
            Assert.AreEqual(_director.Plan.Day, _director.Schedule.LastRaidDay, "tomorrow is a rest day");
            RaidResultPanel result = Object.FindAnyObjectByType<RaidResultPanel>();
            Assert.IsTrue(result.IsOpen);
            StringAssert.StartsWith("Thieves: " + n + " (" + n + " caught, 0 got away)", Plain(result.BodyText.text)); // STEP 123-B: numbers are coloured
            yield return null;
            Assert.IsFalse(banner.IsShowing);
            result.OkButton.onClick.Invoke();
            Assert.IsFalse(result.IsOpen);
        }

        // the result text without its colour tags
        private static string Plain(string text) => System.Text.RegularExpressions.Regex.Replace(text, "<[^>]+>", "");

        [UnityTest]
        public IEnumerator RaidThatGetsAway_ShowsTheLoss_BreaksTheDoor_RepairFor200()
        {
            PutGold(500 * Gram);
            Assert.IsTrue(_director.StartNow());
            GameTimeSystem.Current.Clock.SetTime(_director.Plan.ArriveMinute);
            yield return WaitFor(() => _director.RaidsEnded > 0, 90f);
            Assert.AreEqual(1, _director.RaidsEnded, "every thief got away");
            RaidSummary s = _director.LastSummary;
            Assert.AreEqual(s.Thieves, s.Escaped);
            Assert.AreEqual(s.Thieves * 50 * Gram, s.Stolen, "each took 50 g");
            Assert.AreEqual(s.Stolen, s.Lost);
            Assert.AreEqual(0, s.Recovered);
            StringAssert.Contains("Lost: " + ResourceUnits.Format(ResourceType.Gold, s.Lost), Plain(Object.FindAnyObjectByType<RaidResultPanel>().BodyText.text));
            Assert.IsTrue(_vault.DoorBroken, "a theft broke the door");

            GoldVaultPanel panel = Object.FindAnyObjectByType<GoldVaultPanel>();
            _selection.SetSelection(panel.Vault);
            yield return null;
            Assert.IsTrue(panel.IsOpen);
            Assert.AreEqual("Door broken: thieves steal in 5 min", panel.DoorText.text);
            Assert.IsTrue(panel.RepairRow.activeSelf);
            Assert.IsTrue(panel.RepairButton.gameObject.activeSelf);
            Assert.IsTrue(panel.RepairButton.interactable);
            Assert.AreEqual("Repair $200", panel.RepairText.text);
            long before = EconomySystem.Current.Wallet.Balance;
            Assert.AreEqual(VaultRepairResult.Success, panel.OnRepairClicked());
            Assert.AreEqual(before - 200, EconomySystem.Current.Wallet.Balance);
            Assert.IsFalse(_vault.DoorBroken);
            Assert.IsFalse(panel.RepairButton.gameObject.activeSelf);
            Assert.IsFalse(panel.RepairRow.activeSelf, "no empty gap while the door is fine");
            Assert.AreEqual("Door: thieves need 10 min", panel.DoorText.text);
        }

        [UnityTest]
        public IEnumerator ReinforcedVault_KeepsAThief20Minutes()
        {
            PutGold(120 * Gram);
            SetVaultLevel(_vault, 2);
            yield return null;
            Assert.AreEqual(2, _vault.UpgradeLevel, "the UI link copies the level");
            Assert.IsTrue(_spawner.TrySpawnAt(EastEdge, out ThiefView thief));
            GameId id = thief.UnitId;
            yield return WaitFor(() => _controller.Tactics.ModeOf(id) == ThiefMode.Stealing, 20f);
            Assert.AreEqual(ThiefMode.Stealing, _controller.Tactics.ModeOf(id));
            long start = GameTimeSystem.Current.Clock.TotalMinutes;
            yield return WaitFor(() => _controller.Thefts > 0, 20f);
            long took = GameTimeSystem.Current.Clock.TotalMinutes - start;
            Assert.AreEqual(1, _controller.Thefts);
            Assert.That(took, Is.InRange(19, 22), "10 + 2 x 5 minutes");
        }

        [UnityTest]
        public IEnumerator Thieves_NeverComeIn_InsideTheGuardZone()
        {
            yield return null;
            GuardSpawner guards = Object.FindAnyObjectByType<GuardSpawner>();
            Vector3 center = guards.ZoneCenter;
            float radius = guards.ZoneRadius;
            Assert.Greater(radius, 0f);
            Assert.IsFalse(_spawner.IsOutsideSafeZone(center));
            Assert.IsFalse(_spawner.IsOutsideSafeZone(new Vector3(center.x, 0f, -28.5f)), "the south wall by the post");
            for (int round = 0; round < 5; round++)
            {
                for (int i = 0; i < 3; i++)
                {
                    Assert.IsTrue(_spawner.TrySpawn(out ThiefView thief));
                    Assert.Greater(CombatPositions.FlatDistance(thief.transform.position, center), radius + 1.5f, "outside the guard zone");
                }
                _spawner.Clear();
                yield return null;
            }
            _director.OnDayStarted(new GameDayStartedEvent(1, 0));
            Assert.AreEqual(RaidState.Idle, _director.State, "no raid on day 1");
        }
    }
}
