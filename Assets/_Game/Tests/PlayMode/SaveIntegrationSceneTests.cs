using System.Collections;
using GoldMineFrontier.Combat;
using GoldMineFrontier.Core;
using GoldMineFrontier.Economy;
using GoldMineFrontier.Raid;
using GoldMineFrontier.Save;
using GoldMineFrontier.UI;
using GoldMineFrontier.Workers;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GoldMineFrontier.Tests.PlayMode
{
    /// <summary>
    /// STEP 107 in the test mine: every system is on the save list; the development Save keeps money, gold, time, guards (with their
    /// order), the planned raid with its warning and the broken vault door, and Load brings all of it back after they were changed —
    /// guards stand again by the post, thieves are gone and the gold a thief carried counts as lost. A broken save changes nothing.
    /// (전체 저장 통합: 개발용 저장 → 바꾸기 → 불러오기 → 원래대로, 잘못된 저장은 아무것도 바꾸지 않음)
    /// </summary>
    public class SaveIntegrationSceneTests
    {
        private const long Gram = 1000;

        private DevSaveButtons _buttons;
        private RaidDirector _director;
        private RaidTarget _vault;
        private InventorySystem _inventory;
        private long _startMinute;
        private string _folder;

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
            _buttons = Object.FindAnyObjectByType<DevSaveButtons>();
            _folder = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "gmf_save_test_" + System.Guid.NewGuid().ToString("N"));
            SaveSystem.Current.UseStore(new SaveFileStore(_folder)); // never the player's save
            SaveSystem.Current.AutoSave = false;
            _director = Object.FindAnyObjectByType<RaidDirector>();
            _vault = Object.FindAnyObjectByType<RaidTarget>();
            _director.ResetToNewGame();
            _vault.ResetToNewGame();
            _startMinute = GameTimeSystem.Current.Clock.TotalMinutes;
            GameTimeSystem.Current.Resume();
            yield return null;
        }

        [TearDown]
        public void TearDown()
        {
            if (SaveSystem.Current != null)
            {
                SaveSystem.Current.UseStore(null);
                SaveSystem.Current.AutoSave = false; // test mode (STEP 109)
            }
            if (_folder != null && System.IO.Directory.Exists(_folder))
            {
                System.IO.Directory.Delete(_folder, true);
            }
            Object.FindAnyObjectByType<RaidDirector>()?.ResetToNewGame();
            Object.FindAnyObjectByType<RaidTarget>()?.ResetToNewGame();
            Object.FindAnyObjectByType<ThiefSpawner>()?.Clear();
            GameTimeSystem.Current?.SetSpeed(1f);
            GameTimeSystem.Current?.Clock?.SetTime(_startMinute);
            GuardSystem.Current?.ResetToNewGame();
            CombatSystem.Current?.ResetToNewGame();
            EconomySystem.Current?.Wallet?.ResetToNewGame();
            InventorySystem.Current?.Inventory?.ResetToNewGame();
        }

        private GameId VaultId => _inventory.FindStorageFor(ResourceType.Gold);

        private long Gold => _inventory.Inventory.GetAmount(VaultId, ResourceType.Gold);

        [UnityTest]
        public IEnumerator EverySystem_IsOnTheSaveList()
        {
            SaveRegistry saves = GameBootstrap.Instance.Saves;
            foreach (string key in new[]
            {
                "construction.buildings", "core.time", "core.ids", "economy.inventory", "economy.operating_costs", "economy.wallet",
                "logistics.requests", "logistics.hauls", "mining.veins", "processing.crusher", "processing.gold_plant", "processing.power",
                "stats.daily", "vehicles.fleet", "workers.payroll", "workers.recruitment", "workers.roster", "workers.guards", "raid.state",
                "tutorial.progress", // STEP 126-A
            })
            {
                Assert.IsTrue(saves.Contains(key), key + " is saved");
            }
            Assert.AreEqual(20, saves.Count);
            Assert.IsTrue(_buttons.SaveButton.gameObject.activeSelf, "development buttons show in the editor");
            Assert.IsTrue(_buttons.LoadButton.gameObject.activeSelf);
            yield return null;
            Assert.IsFalse(_buttons.LoadButton.interactable, "nothing to load before the first save");
        }

        [UnityTest]
        public IEnumerator Save_ChangeEverything_Load_BringsItBack()
        {
            GuardSystem guards = GuardSystem.Current;
            Assert.AreEqual(GuardResult.Success, guards.Hiring.TryHire(out GuardRecord g1));
            Assert.AreEqual(GuardResult.Success, guards.Hiring.TryHire(out GuardRecord g2));
            Assert.IsTrue(guards.Tactics.SetCommand(GuardCommand.DefendVault(_vault.Entrance)));
            Assert.AreEqual(InventoryResult.Success, _inventory.Inventory.TryAdd(_inventory.NewTransactionId(), VaultId, ResourceType.Gold, 120 * Gram, "test"));
            _vault.BreakDoor();
            Assert.IsTrue(_director.StartNow());
            RaidPlan plan = _director.Plan;
            yield return null;
            GuardSpawner guardViews = Object.FindAnyObjectByType<GuardSpawner>();
            Assert.AreEqual(2, guardViews.Count);
            long money = EconomySystem.Current.Wallet.Balance;
            long minute = GameTimeSystem.Current.Clock.TotalMinutes;

            Assert.IsTrue(_buttons.SaveNow(), _buttons.LastError);
            Assert.IsTrue(System.IO.File.Exists(SaveSystem.Current.Store.MainPath), "written to the save file");
            StringAssert.StartsWith("Saved", _buttons.StatusText.text);

            // change everything
            guards.ResetToNewGame();
            _director.ResetToNewGame();
            _vault.ResetToNewGame();
            Assert.AreEqual(InventoryResult.Success, _inventory.Inventory.TryRemove(_inventory.NewTransactionId(), VaultId, ResourceType.Gold, 70 * Gram, "test"));
            Assert.AreEqual(MoneyResult.Success, EconomySystem.Current.TrySpend(300, "test", out _));
            GameTimeSystem.Current.Clock.SetTime(minute + 600);
            ThiefSpawner thieves = Object.FindAnyObjectByType<ThiefSpawner>();
            Assert.IsTrue(thieves.TrySpawn(out _), "a thief that is not in the save");
            yield return null;
            Assert.AreEqual(0, guardViews.Count);

            Assert.IsTrue(_buttons.LoadNow(), _buttons.LastError);
            StringAssert.StartsWith("Loaded", _buttons.StatusText.text);
            Assert.AreEqual(money, EconomySystem.Current.Wallet.Balance);
            Assert.AreEqual(120 * Gram, Gold);
            Assert.AreEqual(minute, GameTimeSystem.Current.Clock.TotalMinutes);
            Assert.AreEqual(2, guards.Hiring.Count);
            Assert.AreEqual(g1.Id, guards.Hiring.Guards[0].Id);
            Assert.AreEqual(g2.Name, guards.Hiring.Guards[1].Name);
            Assert.AreEqual(GuardCommandKind.DefendVault, guards.Tactics.Command.Kind);
            Assert.IsTrue(_vault.DoorBroken);
            VaultDoorView door = _vault.GetComponentInChildren<VaultDoorView>(); // STEP 113: the model shows the loaded door
            Assert.AreEqual(0, thieves.Count, "thieves are not saved");
            Assert.AreEqual(RaidState.Planned, _director.State);
            Assert.AreEqual(plan.ArriveMinute, _director.Plan.ArriveMinute);
            Assert.AreEqual(plan.Thieves, _director.Plan.Thieves);
            yield return null;
            for (float t = 0f; t < 3f && door.Angle < door.OpenAngle; t += Time.unscaledDeltaTime)
            {
                yield return null;
            }
            Assert.AreEqual(door.OpenAngle, door.Angle, 0.01f, "the loaded broken door stands open");
            yield return null;
            Assert.AreEqual(2, guardViews.Count, "guards stand again by the post");
            Assert.AreEqual(RaidState.Warning, _director.State, "the warning shows again at once");
            Assert.IsTrue(Object.FindAnyObjectByType<RaidBanner>().IsShowing);
        }

        [UnityTest]
        public IEnumerator Load_GoldCarriedByAThief_CountsAsLost()
        {
            Assert.AreEqual(InventoryResult.Success, _inventory.Inventory.TryAdd(_inventory.NewTransactionId(), VaultId, ResourceType.Gold, 100 * Gram, "test"));
            ThiefController controller = Object.FindAnyObjectByType<ThiefController>();
            StolenGoldLedger ledger = controller.PrepareLedger();
            Assert.IsNotNull(ledger);
            var thief = new GameId(EntityKind.Thief, 777);
            Assert.IsTrue(ledger.TrySteal(thief, VaultId, out long taken));
            Assert.AreEqual(50 * Gram, taken);
            Assert.IsTrue(_buttons.SaveNow(), _buttons.LastError);

            Assert.IsTrue(_buttons.LoadNow(), _buttons.LastError);
            Assert.AreEqual(50 * Gram, Gold, "the vault keeps what was left");
            Assert.AreEqual(0, ledger.Count, "nobody carries gold after loading");
            Assert.IsTrue(ledger.TryGetRecord(thief, out TheftRecord r));
            Assert.AreEqual(StolenGoldOutcome.Lost, r.Outcome);
            Assert.AreEqual(50 * Gram, r.Lost);
            Assert.IsTrue(ledger.IsBalanced);
            yield return null;
        }

        [UnityTest]
        public IEnumerator BrokenSave_ChangesNothing()
        {
            Assert.IsTrue(_buttons.SaveNow(), _buttons.LastError);
            string text = System.IO.File.ReadAllText(SaveSystem.Current.Store.MainPath);
            long money = EconomySystem.Current.Wallet.Balance;
            Assert.AreEqual(GuardResult.Success, GuardSystem.Current.Hiring.TryHire(out _));
            long after = EconomySystem.Current.Wallet.Balance;

            Assert.IsFalse(_buttons.LoadText(text.Substring(0, text.Length / 2)), "cut in half");
            Assert.IsFalse(_buttons.LoadText(text.Replace("command\\\":", "command\\\":9")), "a bad guard order");
            Assert.IsFalse(_buttons.LoadText(""));
            StringAssert.StartsWith("Failed", _buttons.StatusText.text);
            Assert.IsNotNull(_buttons.LastError);
            Assert.AreEqual(after, EconomySystem.Current.Wallet.Balance, "nothing changed");
            Assert.AreEqual(1, GuardSystem.Current.Hiring.Count);
            Assert.AreNotEqual(money, after);
            yield return null;
        }
    }
}
