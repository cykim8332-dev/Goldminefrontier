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
    /// STEP 084 in the real scene (done criterion: gold comes out of crushed ore) — the gold plant prefab with its turning drum, 1 t of
    /// crushed ore per game minute from the crusher output with 85 % of its gold into the vault, the window's status line, feed, recovery,
    /// gold made and On/Off switch, and the whole chain: a truck on Auto haul → crusher → gold plant → vault.
    /// (금 가공 장면 통합: Prefab·통, 1분 1 t·85%, 창, 켜기/끄기, 트럭 → 쇄석기 → 금 가공 → 금 창고)
    /// </summary>
    public class GoldPlantSceneTests
    {
        private SelectionController _selection;
        private GoldPlantPanel _panel;
        private GoldPlantView _view;

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            yield return SceneManager.LoadSceneAsync("TestMine", LoadSceneMode.Single);
            yield return null;
            ResetGame();
            _selection = Object.FindAnyObjectByType<SelectionController>();
            _panel = Object.FindAnyObjectByType<GoldPlantPanel>();
            _view = Object.FindAnyObjectByType<GoldPlantView>();
            LogisticsSystem.Current.Requests.SetAutoEnabled(false); // no automatic requests unless a test wants them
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
        private static long Raw => Stock.GetAmount(CrusherStorageId, ResourceType.RawOre);
        private static long Crushed => Stock.GetAmount(CrusherStorageId, ResourceType.CrushedOre);

        private static void PutOre(GameId storage, ResourceType type, long kilograms, long goldMilligrams)
        {
            InventorySystem inventory = InventorySystem.Current;
            Assert.IsTrue(OreBatch.TryCreate(inventory.NewBatchId(), kilograms, goldMilligrams, GameId.None, out OreBatch batch));
            Assert.AreEqual(InventoryResult.Success, Stock.TryAddOre(inventory.NewTransactionId(), storage, type, batch, "test ore"));
        }

        private static IEnumerator WaitFor(System.Func<bool> done, float seconds)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (!done() && Time.realtimeSinceStartup < end)
            {
                yield return null;
            }
        }

        [Test]
        public void Setup_PlantPrefabWindowAndVault()
        {
            Assert.IsNotNull(Plant, "gold plant in the processing system");
            Assert.IsTrue(Plant.IsOn, "a new game starts with the plant on");
            Assert.AreEqual(1000, Plant.KilogramsPerMinute, "developer decision: 1 t per game minute");
            Assert.AreEqual(850, Plant.RecoveryPermille, "developer decision: 85 %");
            Assert.IsTrue(VaultId.IsValid, "the gold vault exists");
            Assert.IsNotNull(_view, "the gold plant prefab carries the view");
            Assert.IsNotNull(_view.Furnace, "STEP 118: the furnace that tilts");
            Assert.IsNotNull(_view.Molten, "and the molten metal");
            Assert.IsFalse(_view.Molten.activeSelf, "dark while nothing is processed");
            Assert.IsNotNull(_panel, "gold plant window in the HUD");
            Assert.IsNotNull(_panel.Plant);
            Assert.AreSame(_panel.Plant.gameObject, _view.gameObject, "the window opens for the gold plant");
            Assert.IsFalse(_panel.IsOpen, "closed until selected");
#if UNITY_EDITOR
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Processing/GoldPlant.prefab");
            Assert.IsNotNull(prefab, "gold plant prefab asset");
            GoldPlantView prefabView = prefab.GetComponent<GoldPlantView>();
            Assert.IsNotNull(prefabView, "the prefab carries the view");
            Assert.IsNotNull(prefabView.Furnace, "and its furnace");
            Assert.IsNotNull(prefabView.Molten, "and its molten metal");
            Assert.IsNotNull(prefab.GetComponent<SelectableObject>(), "the prefab can be selected");
            Assert.AreEqual(0, prefabView.Furnace.GetComponentsInChildren<Collider>(true).Length, "the furnace does not block taps");
#endif
        }

        [UnityTest]
        public IEnumerator HopperOre_IsCrushed_ThenTurnedInto85PercentGold()
        {
            long vaultBefore = Vault;
            PutOre(CrusherStorageId, ResourceType.RawOre, 3_000, 30_000); // 10 g/t
            _selection.SetSelection(_panel.Plant);
            yield return null;
            Assert.IsTrue(_panel.IsOpen);
            Assert.AreEqual("Recovery", _panel.RecoveryText.transform.parent.Find("Label").GetComponent<TMPro.TMP_Text>().text);
            Assert.AreEqual("85%", _panel.RecoveryText.text);
            Assert.AreEqual("Plant: On", _panel.SwitchText.text);
            bool sawProcessing = false, sawWorking = false, sawMolten = false;
            float mostTilt = 0f;
            float end = Time.realtimeSinceStartup + 40f;
            while (Plant.OreProcessed < 3_000 && Time.realtimeSinceStartup < end)
            {
                long oreGold = Stock.GetOreGold(CrusherStorageId, ResourceType.RawOre) + Stock.GetOreGold(CrusherStorageId, ResourceType.CrushedOre);
                Assert.AreEqual((30_000 - oreGold) * 850, (Vault - vaultBefore) * 1000 + Plant.Carry, "85 % of the processed gold, no more");
                sawProcessing |= _panel.StatusText.text == "Processing 1.00 t/min";
                sawWorking |= _view.IsWorking;
                sawMolten |= _view.Molten.activeSelf;
                mostTilt = Mathf.Max(mostTilt, _view.PourAngle);
                yield return null;
            }
            Assert.AreEqual(3_000, Plant.OreProcessed, "3 t processed by itself");
            Assert.AreEqual(0, Raw);
            Assert.AreEqual(0, Crushed);
            Assert.AreEqual(25_500, Vault - vaultBefore, "3 t x 10 g/t x 85 % = 25.50 g");
            Assert.IsTrue(sawProcessing, "status line while processing");
            Assert.IsTrue(sawWorking, "the plant shows it works while processing");
            Assert.IsTrue(sawMolten, "the molten metal glows while processing");
            Assert.Greater(mostTilt, 1f, "the furnace really tilted to pour");
            long minute = GameTimeSystem.Current.Clock.TotalMinutes;
            yield return WaitFor(() => GameTimeSystem.Current.Clock.TotalMinutes >= minute + 1, 10f);
            yield return null;
            Assert.AreEqual("Waiting: no crushed ore", _panel.StatusText.text, "a minute with nothing to do");
            Assert.AreEqual("0.00 t", _panel.FeedText.text);
            Assert.AreEqual("25.50 g", _panel.MadeText.text);
            Assert.IsFalse(_view.IsWorking);
            Assert.IsFalse(_view.Molten.activeSelf, "dark again with nothing to do");
        }

        [UnityTest]
        public IEnumerator OffButton_Stops_AndOnGoesOn()
        {
            ProcessingSystem.Current.Crusher.SetOn(false);
            PutOre(CrusherStorageId, ResourceType.CrushedOre, 5_000, 50_000);
            _selection.SetSelection(_panel.Plant);
            yield return null;
            Assert.AreEqual("5.00 t", _panel.FeedText.text);
            _panel.SwitchButton.onClick.Invoke();
            Assert.IsFalse(Plant.IsOn);
            Assert.AreEqual("Plant: Off", _panel.SwitchText.text);
            Assert.AreEqual("Off", _panel.StatusText.text);
            long vault = Vault;
            long crushed = Crushed; // a game minute may have passed just before the switch
            long minute = GameTimeSystem.Current.Clock.TotalMinutes;
            yield return WaitFor(() => GameTimeSystem.Current.Clock.TotalMinutes >= minute + 3, 10f);
            Assert.GreaterOrEqual(GameTimeSystem.Current.Clock.TotalMinutes, minute + 3);
            Assert.AreEqual(crushed, Crushed, "nothing processed while off");
            Assert.AreEqual(vault, Vault);
            Assert.IsFalse(_view.IsWorking);
            _panel.SwitchButton.onClick.Invoke();
            Assert.IsTrue(Plant.IsOn);
            yield return WaitFor(() => Vault > vault, 10f);
            Assert.AreEqual(vault + 8_500, Vault, "1 t x 10 g/t x 85 % after switching back on");
        }

        [UnityTest]
        public IEnumerator TruckLoad_GoesAllTheWayToTheVault()
        {
            WorkerSystem workers = WorkerSystem.Current;
            Assert.AreEqual(BuyResult.Success, VehicleSystem.Current.Purchase.TryBuy("equipment.dump_truck_basic", out GameId truck));
            Assert.AreEqual(HireResult.Success, workers.Hiring.TryHire(workers.Market.Candidates[0].Id, out GameId op));
            yield return null;
            yield return null;
            Assert.AreEqual(OperatorResult.Success, workers.Operators.TryAssign(truck, op));
            GameId source = LogisticsSystem.Current.SourceStorageId;
            long vaultBefore = Vault;
            PutOre(source, ResourceType.RawOre, 10_000, 90_000); // 9 g/t
            long startOreGold = Stock.TotalOreGold(ResourceType.RawOre) + Stock.TotalOreGold(ResourceType.CrushedOre);
            Assert.AreEqual(TransportResult.Success, LogisticsSystem.Current.Requests.TryCreate(source, CrusherStorageId, ResourceType.RawOre, 10_000,
                TransportPriority.Normal, GameTimeSystem.Current.Clock.TotalMinutes, out _));
            Assert.IsTrue(workers.TruckHauling.TrySetAuto(truck, true));
            float end = Time.realtimeSinceStartup + 180f;
            while (Plant.OreProcessed < 10_000 && Time.realtimeSinceStartup < end)
            {
                long oreGold = Stock.TotalOreGold(ResourceType.RawOre) + Stock.TotalOreGold(ResourceType.CrushedOre);
                Assert.AreEqual((startOreGold - oreGold) * 850, (Vault - vaultBefore) * 1000 + Plant.Carry, "gold in the vault is 85 % of what left the ore");
                Assert.LessOrEqual(Crushed, 20_000);
                yield return null;
            }
            Assert.AreEqual(10_000, Plant.OreProcessed, "the whole truck load was processed");
            Assert.AreEqual(76_500, Vault - vaultBefore, "10 t x 9 g/t x 85 % = 76.50 g in the vault");
            Assert.AreEqual(0, Raw + Crushed);
        }
    }
}
