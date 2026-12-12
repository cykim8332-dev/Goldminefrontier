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
    /// STEP 083 in the real scene (done criterion: raw ore is crushed by itself) — the crusher prefab with its turning rotor, 1 t per game
    /// minute from the hopper into the 20 t output with the gold kept, the window's status line, output and On/Off switch, a full output
    /// stopping it, and a truck on Auto haul delivering ore that the crusher then crushes.
    /// (쇄석기 장면 통합: Prefab·롤러, 1분 1 t·금 보존, 창 상태·출구·켜기/끄기, 출구 가득 멈춤, 트럭 운송 → 가공)
    /// </summary>
    public class CrusherSceneTests
    {
        private SelectionController _selection;
        private CrusherPanel _panel;
        private CrusherView _view;

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            yield return SceneManager.LoadSceneAsync("TestMine", LoadSceneMode.Single);
            yield return null;
            ResetGame();
            ProcessingSystem.Current.GoldPlant.SetOn(false); // STEP 084: keep the crushed ore in the output for these checks
            _selection = Object.FindAnyObjectByType<SelectionController>();
            _panel = Object.FindAnyObjectByType<CrusherPanel>();
            _view = Object.FindAnyObjectByType<CrusherView>();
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
        private static CrusherWork Crusher => ProcessingSystem.Current.Crusher;
        private static GameId CrusherStorageId => ProcessingSystem.Current.CrusherStorageId();

        private static void PutOre(GameId storage, long kilograms, long goldMilligrams)
        {
            InventorySystem inventory = InventorySystem.Current;
            Assert.IsTrue(OreBatch.TryCreate(inventory.NewBatchId(), kilograms, goldMilligrams, GameId.None, out OreBatch batch));
            Assert.AreEqual(InventoryResult.Success, Stock.TryAddOre(inventory.NewTransactionId(), storage, ResourceType.RawOre, batch, "test ore"));
        }

        private static long Raw => Stock.GetAmount(CrusherStorageId, ResourceType.RawOre);
        private static long Crushed => Stock.GetAmount(CrusherStorageId, ResourceType.CrushedOre);

        private static IEnumerator WaitFor(System.Func<bool> done, float seconds)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (!done() && Time.realtimeSinceStartup < end)
            {
                yield return null;
            }
        }

        [Test]
        public void Setup_ProcessingSystem_PrefabAndStorage()
        {
            Assert.IsNotNull(ProcessingSystem.Current, "processing system in the scene");
            Assert.IsNotNull(Crusher);
            Assert.IsTrue(Crusher.IsOn, "a new game starts with the crusher on");
            Assert.AreEqual(1000, Crusher.KilogramsPerMinute, "developer decision: 1 t per game minute");
            Assert.AreEqual(LogisticsSystem.Current.HopperStorageId, CrusherStorageId, "the hopper trucks fill is the crusher's storage");
            Assert.AreEqual(20_000, Stock.GetCapacity(CrusherStorageId, ResourceType.RawOre), "hopper 20 t");
            Assert.AreEqual(20_000, Stock.GetCapacity(CrusherStorageId, ResourceType.CrushedOre), "developer decision: output 20 t");
            Assert.IsNotNull(_view, "the crusher prefab carries the view");
            Assert.IsNotNull(_view.Rotor);
            Assert.AreSame(_panel.Crusher.gameObject, _view.gameObject, "the window still opens for the crusher");
#if UNITY_EDITOR
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Processing/Crusher.prefab");
            Assert.IsNotNull(prefab, "crusher prefab asset");
            CrusherView prefabView = prefab.GetComponent<CrusherView>();
            Assert.IsNotNull(prefabView, "the prefab carries the view");
            Assert.IsNotNull(prefabView.Rotor, "and its rotor");
            Assert.IsNotNull(prefab.GetComponent<SelectableObject>(), "the prefab can be selected");
#endif
        }

        [UnityTest]
        public IEnumerator CrushesTheHopper_TurnsTheRotor_AndShowsIt()
        {
            PutOre(CrusherStorageId, 3_000, 18_000); // 6 g/t
            long gold = Stock.GetOreGold(CrusherStorageId, ResourceType.RawOre);
            _selection.SetSelection(_panel.Crusher);
            yield return null;
            Assert.IsTrue(_panel.IsOpen);
            Assert.AreEqual("Crusher: On", _panel.CrusherText.text);
            Quaternion before = _view.Rotor.localRotation;
            bool sawCrushingText = false, sawTurning = false;
            float end = Time.realtimeSinceStartup + 30f;
            while (Crushed < 3_000 && Time.realtimeSinceStartup < end)
            {
                Assert.AreEqual(3_000, Raw + Crushed, "ore is only turned, never made or lost");
                Assert.AreEqual(gold, Stock.GetOreGold(CrusherStorageId, ResourceType.RawOre) + Stock.GetOreGold(CrusherStorageId, ResourceType.CrushedOre), "gold kept");
                sawCrushingText |= _panel.StatusText.text == "Crushing 1.00 t/min";
                sawTurning |= _view.IsTurning;
                yield return null;
            }
            Assert.AreEqual(3_000, Crushed, "3 t crushed by itself");
            Assert.AreEqual(0, Raw);
            Assert.AreEqual(18_000, Stock.GetOreGold(CrusherStorageId, ResourceType.CrushedOre));
            Assert.IsTrue(sawCrushingText, "status line while crushing");
            Assert.IsTrue(sawTurning, "the rotor turns while crushing");
            Assert.AreNotEqual(before, _view.Rotor.localRotation, "it really turned");
            yield return null;
            Assert.AreEqual("Waiting: no ore", _panel.StatusText.text);
            Assert.AreEqual("Output 3.00 / 20.00 t", _panel.OutputText.text);
            Assert.IsFalse(_view.IsTurning, "still with nothing to crush");
            Quaternion stopped = _view.Rotor.localRotation;
            yield return null;
            Assert.AreEqual(stopped, _view.Rotor.localRotation);
        }

        [UnityTest]
        public IEnumerator OffButton_Stops_AndOnGoesOn()
        {
            PutOre(CrusherStorageId, 5_000, 0);
            _selection.SetSelection(_panel.Crusher);
            yield return null;
            _panel.CrusherButton.onClick.Invoke();
            Assert.IsFalse(Crusher.IsOn);
            Assert.AreEqual("Crusher: Off", _panel.CrusherText.text);
            Assert.AreEqual("Off", _panel.StatusText.text);
            long minute = GameTimeSystem.Current.Clock.TotalMinutes;
            long crushed = Crushed;
            yield return WaitFor(() => GameTimeSystem.Current.Clock.TotalMinutes >= minute + 3, 10f);
            Assert.GreaterOrEqual(GameTimeSystem.Current.Clock.TotalMinutes, minute + 3);
            Assert.AreEqual(crushed, Crushed, "nothing crushed while off");
            Assert.IsFalse(_view.IsTurning);
            _panel.CrusherButton.onClick.Invoke();
            Assert.IsTrue(Crusher.IsOn);
            yield return WaitFor(() => Crushed > crushed, 10f);
            Assert.Greater(Crushed, crushed, "goes on after switching back on");
        }

        [UnityTest]
        public IEnumerator FullOutput_StopsTheCrusher_UntilThereIsRoom()
        {
            InventorySystem inventory = InventorySystem.Current;
            Assert.AreEqual(InventoryResult.Success, Stock.TryAdd(inventory.NewTransactionId(), CrusherStorageId, ResourceType.CrushedOre, 19_500, "test fill"));
            PutOre(CrusherStorageId, 4_000, 0);
            _selection.SetSelection(_panel.Crusher);
            yield return WaitFor(() => Crushed >= 20_000, 10f);
            Assert.AreEqual(20_000, Crushed, "only the room left is used");
            Assert.AreEqual(3_500, Raw, "the rest waits in the hopper");
            yield return null;
            Assert.AreEqual(CrusherState.OutputFull, Crusher.State);
            Assert.AreEqual("Stopped: output full", _panel.StatusText.text);
            long minute = GameTimeSystem.Current.Clock.TotalMinutes;
            yield return WaitFor(() => GameTimeSystem.Current.Clock.TotalMinutes >= minute + 2, 10f);
            Assert.AreEqual(3_500, Raw, "still waiting");
            Assert.IsFalse(_view.IsTurning);
            Assert.AreEqual(InventoryResult.Success, Stock.TryRemove(inventory.NewTransactionId(), CrusherStorageId, ResourceType.CrushedOre, 5_000, "test take"));
            yield return WaitFor(() => Raw < 3_500, 10f);
            Assert.Less(Raw, 3_500, "crushes again once there is room");
        }

        [UnityTest]
        public IEnumerator TruckDelivers_ThenTheCrusherCrushesIt()
        {
            WorkerSystem workers = WorkerSystem.Current;
            Assert.AreEqual(BuyResult.Success, VehicleSystem.Current.Purchase.TryBuy("equipment.dump_truck_basic", out GameId truck));
            Assert.AreEqual(HireResult.Success, workers.Hiring.TryHire(workers.Market.Candidates[0].Id, out GameId op));
            yield return null;
            yield return null;
            Assert.AreEqual(OperatorResult.Success, workers.Operators.TryAssign(truck, op));
            GameId source = LogisticsSystem.Current.SourceStorageId;
            PutOre(source, 10_000, 50_000); // 5 g/t
            long totalKg = Stock.TotalAmount(ResourceType.RawOre) + Stock.TotalAmount(ResourceType.CrushedOre);
            long totalGold = Stock.TotalOreGold(ResourceType.RawOre) + Stock.TotalOreGold(ResourceType.CrushedOre);
            Assert.AreEqual(TransportResult.Success, LogisticsSystem.Current.Requests.TryCreate(source, CrusherStorageId, ResourceType.RawOre, 10_000,
                TransportPriority.Normal, GameTimeSystem.Current.Clock.TotalMinutes, out _));
            Assert.IsTrue(workers.TruckHauling.TrySetAuto(truck, true));
            bool sawBothAtOnce = false;
            float end = Time.realtimeSinceStartup + 150f;
            while (Crushed < 10_000 && Time.realtimeSinceStartup < end)
            {
                Assert.AreEqual(totalKg, Stock.TotalAmount(ResourceType.RawOre) + Stock.TotalAmount(ResourceType.CrushedOre), "ore total");
                Assert.AreEqual(totalGold, Stock.TotalOreGold(ResourceType.RawOre) + Stock.TotalOreGold(ResourceType.CrushedOre), "gold total");
                sawBothAtOnce |= Raw > 0 && Crushed > 0;
                yield return null;
            }
            Assert.AreEqual(10_000, Crushed, "the whole truck load ends up crushed");
            Assert.AreEqual(0, Raw);
            Assert.AreEqual(50_000, Stock.GetOreGold(CrusherStorageId, ResourceType.CrushedOre), "with all its gold");
            Assert.IsTrue(sawBothAtOnce, "crushing starts while ore is still in the hopper");
        }
    }
}
