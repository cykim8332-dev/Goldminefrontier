using System.Collections;
using GoldMineFrontier.Core;
using GoldMineFrontier.Economy;
using GoldMineFrontier.Logistics;
using GoldMineFrontier.Mining;
using GoldMineFrontier.Processing;
using GoldMineFrontier.UI;
using GoldMineFrontier.Vehicles;
using GoldMineFrontier.Workers;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GoldMineFrontier.Tests.PlayMode
{
    /// <summary>
    /// STEP 085 in the real scene (done criterion: produced gold never disappears when the vault is full) — the gold vault window
    /// (stored, capacity, filled %, bar, Full in red), the vault filling right up and the plant then waiting with the ore and its gold
    /// left in the crusher output, and going on by itself once gold is taken out.
    /// (금 창고 장면 통합: 창, 끝까지 채운 뒤 대기, 광석·금 보존, 자리가 생기면 다시 작동)
    /// </summary>
    public class GoldVaultSceneTests
    {
        private SelectionController _selection;
        private GoldVaultPanel _panel;

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            yield return SceneManager.LoadSceneAsync("TestMine", LoadSceneMode.Single);
            yield return null;
            ResetGame();
            _selection = Object.FindAnyObjectByType<SelectionController>();
            _panel = Object.FindAnyObjectByType<GoldVaultPanel>();
            LogisticsSystem.Current.Requests.SetAutoEnabled(false);
            GameTimeSystem.Current.SetSpeed(3f);
            GameTimeSystem.Current.Resume();
            yield return null;
        }

        [TearDown]
        public void TearDown()
        {
            if (GameTimeSystem.Current != null)
            {
                GameTimeSystem.Current.SetSpeed(1f);
                GameTimeSystem.Current.Resume();
            }
            Object.FindAnyObjectByType<SelectionController>()?.SetSelection(null);
            ResetGame();
        }

        private static void ResetGame()
        {
            InventorySystem.Current?.Inventory?.ResetToNewGame();
            ProcessingSystem.Current?.Crusher?.ResetToNewGame();
            ProcessingSystem.Current?.GoldPlant?.ResetToNewGame();
            LogisticsSystem.Current?.Requests?.ResetToNewGame();
            LogisticsSystem.Current?.Hauls?.ResetToNewGame();
            MiningSystem.Current?.Veins.ResetToNewGame();
            WorkerSystem.Current?.Jobs?.ResetToVeins();
            WorkerSystem.Current?.Roster.ResetToNewGame();
            WorkerSystem.Current?.Market.ResetToNewGame();
            WorkerSystem.Current?.Activities?.ResetToRoster();
            VehicleSystem.Current?.Fleet?.ResetToNewGame();
            WorkerSystem.Current?.EquipmentJobs?.ResetToVeins();
            WorkerSystem.Current?.TruckDrives?.Reset();
            WorkerSystem.Current?.TruckHauling?.Reset();
            WorkerSystem.Current?.Traffic?.Reset();
            EconomySystem.Current?.Wallet?.ResetToNewGame();
        }

        private static Inventory Stock => InventorySystem.Current.Inventory;
        private static GoldPlantWork Plant => ProcessingSystem.Current.GoldPlant;
        private static GameId CrusherStorageId => ProcessingSystem.Current.CrusherStorageId();
        private static GameId VaultId => InventorySystem.Current.FindStorageFor(ResourceType.Gold);
        private static long Vault => Stock.GetAmount(VaultId, ResourceType.Gold);
        private static long Capacity => Stock.GetCapacity(VaultId, ResourceType.Gold);
        private static long Crushed => Stock.GetAmount(CrusherStorageId, ResourceType.CrushedOre);
        private static long CrushedGold => Stock.GetOreGold(CrusherStorageId, ResourceType.CrushedOre);

        private static void PutCrushed(long kilograms, long goldMilligrams)
        {
            InventorySystem inventory = InventorySystem.Current;
            Assert.IsTrue(OreBatch.TryCreate(inventory.NewBatchId(), kilograms, goldMilligrams, GameId.None, out OreBatch batch));
            Assert.AreEqual(InventoryResult.Success,
                Stock.TryAddOre(inventory.NewTransactionId(), CrusherStorageId, ResourceType.CrushedOre, batch, "test ore"));
        }

        private static IEnumerator WaitFor(System.Func<bool> done, float seconds)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (!done() && Time.realtimeSinceStartup < end)
            {
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator Window_OpensForTheVault_AndShowsStoredAndCapacity()
        {
            Assert.IsNotNull(_panel, "gold vault window in the HUD");
            Assert.IsNotNull(_panel.Vault, "the gold vault building can be selected");
            Assert.AreEqual(5_000_000, Capacity, "developer decision: 5,000 g");
            Assert.IsFalse(_panel.IsOpen, "closed until selected");
            Assert.AreEqual(InventoryResult.Success,
                Stock.TryAdd(InventorySystem.Current.NewTransactionId(), VaultId, ResourceType.Gold, 153_000 - Vault, "test gold"));
            _selection.SetSelection(_panel.Vault);
            yield return null;
            Assert.IsTrue(_panel.IsOpen);
            Assert.AreEqual("Storing gold", _panel.StatusText.text);
            Assert.AreEqual("153.00 g", _panel.StoredText.text);
            Assert.AreEqual("5,000.00 g", _panel.CapacityText.text);
            Assert.AreEqual("3%", _panel.PercentText.text);
            Assert.AreEqual(0.0306f, _panel.BarFill.anchorMax.x, 1e-4f, "bar follows how full the vault is");
            Assert.AreEqual("Stored", _panel.StoredText.transform.parent.Find("Label").GetComponent<TMPro.TMP_Text>().text);
            _selection.SetSelection(null);
            yield return null;
            Assert.IsFalse(_panel.IsOpen);
        }

        [UnityTest]
        public IEnumerator DevFillButton_TopsTheVaultUpTo10GramsBelowCapacity_InDevelopmentBuilds()
        {
            Assert.IsNotNull(_panel.DevFillButton, "development fill button wired");
            _selection.SetSelection(_panel.Vault);
            yield return null;
            Assert.AreEqual(Debug.isDebugBuild, _panel.DevFillButton.gameObject.activeSelf, "shown only in development builds");
            _panel.DevFillButton.onClick.Invoke();
            Assert.AreEqual(Capacity - GoldVaultPanel.DevFillRoom, Vault, "4,990 g");
            _panel.DevFillButton.onClick.Invoke();
            Assert.AreEqual(Capacity - GoldVaultPanel.DevFillRoom, Vault, "pressing again adds nothing");
            yield return null;
            Assert.AreEqual("4,990.00 g", _panel.StoredText.text);
        }

        [UnityTest]
        public IEnumerator AlmostFullVault_FillsRightUp_ThenWaitsWithoutLosingGold_AndGoesOnWhenGoldIsTakenOut()
        {
            ProcessingSystem.Current.Crusher.SetOn(false);
            Assert.AreEqual(InventoryResult.Success,
                Stock.TryAdd(InventorySystem.Current.NewTransactionId(), VaultId, ResourceType.Gold, Capacity - 5_000 - Vault, "test gold"));
            PutCrushed(10_000, 90_000); // 9 g/t → 7.65 mg a kg; 5 g of room takes 653 kg
            long vaultStart = Vault;
            _selection.SetSelection(_panel.Vault);
            yield return null;
            Assert.AreEqual("Storing gold", _panel.StatusText.text);

            yield return WaitFor(() => Plant.State == GoldPlantState.VaultFull, 20f);
            Assert.AreEqual(GoldPlantState.VaultFull, Plant.State, "the plant waits for room");
            Assert.AreEqual(Capacity - 5, Vault, "filled right up (653 kg x 7.65 mg = 4,995.45 mg)");
            Assert.AreEqual(10_000 - 653, Crushed, "the rest of the ore waits in the crusher output");
            Assert.AreEqual((90_000 - CrushedGold) * 850, (Vault - vaultStart) * 1000 + Plant.Carry,
                "the vault got exactly 85 % of the gold that left the ore; the rest of the gold stays in the ore");
            yield return null;
            Assert.AreEqual("Full: sell gold to make room", _panel.StatusText.text);
            Assert.AreEqual("99%", _panel.PercentText.text);

            long minute = GameTimeSystem.Current.Clock.TotalMinutes;
            yield return WaitFor(() => GameTimeSystem.Current.Clock.TotalMinutes >= minute + 3, 10f);
            Assert.AreEqual(10_000 - 653, Crushed, "nothing taken while full");
            Assert.AreEqual(Capacity - 5, Vault);

            Assert.AreEqual(InventoryResult.Success,
                Stock.TryRemove(InventorySystem.Current.NewTransactionId(), VaultId, ResourceType.Gold, 1_000_000, "test sale"));
            long vaultAfterSale = Vault;
            yield return WaitFor(() => Vault > vaultAfterSale, 10f);
            Assert.Greater(Vault, vaultAfterSale, "the plant goes on by itself once there is room");
            yield return null;
            Assert.AreEqual("Storing gold", _panel.StatusText.text);
        }
    }
}
