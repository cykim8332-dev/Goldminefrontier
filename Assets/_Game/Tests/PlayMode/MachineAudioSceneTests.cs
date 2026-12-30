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
    /// STEP 125-B work sounds in the real scene: nothing plays in a new game; pickaxes while a miner digs (gone when the miner leaves, none
    /// at Sound 0%); the crusher thumps while it crushes; a truck's engine while it drives and not while it loads; an excavator hums while it
    /// digs; a work sound is quieter further from the listening point and silent far away; pausing stops the work sounds.
    /// (기계·채굴 소리 장면 테스트: 곡괭이·쇄석기·트럭·굴착기·거리·일시정지)
    /// </summary>
    public class MachineAudioSceneTests
    {
        private MachineAudio _audio;
        private bool _hadSound;
        private int _oldSound;

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            _hadSound = PlayerPrefs.HasKey(SoundSettings.SoundKey);
            _oldSound = PlayerPrefs.GetInt(SoundSettings.SoundKey, 100);
            SoundSettings.SetSound(100);
            yield return SceneManager.LoadSceneAsync("TestMine", LoadSceneMode.Single);
            yield return null;
            ResetGame();
            LogisticsSystem.Current.Requests.SetAutoEnabled(false);
            _audio = Object.FindAnyObjectByType<MachineAudio>();
            Assert.IsNotNull(_audio, "the work sounds are in the scene");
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
            LogisticsSystem.Current?.Requests?.SetAutoEnabled(true);
            ResetGame();
            if (_hadSound)
            {
                PlayerPrefs.SetInt(SoundSettings.SoundKey, _oldSound);
            }
            else
            {
                PlayerPrefs.DeleteKey(SoundSettings.SoundKey);
            }
            PlayerPrefs.Save();
            SoundSettings.Reload();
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
            EconomySystem.Current?.Wallet?.ResetToNewGame();
        }

        private static IEnumerator WaitFor(System.Func<bool> done, float seconds)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (!done() && Time.realtimeSinceStartup < end)
            {
                yield return null;
            }
        }

        private static void AddOre(GameId storage, ResourceType type, long kilograms)
        {
            InventorySystem inventory = InventorySystem.Current;
            Assert.IsTrue(OreBatch.TryCreate(inventory.NewBatchId(), kilograms, kilograms * 5, GameId.None, out OreBatch batch));
            Assert.AreEqual(InventoryResult.Success, inventory.Inventory.TryAddOre(inventory.NewTransactionId(), storage, type, batch, "test ore"));
        }

        private static OreVeinView VeinView(string site) =>
            System.Array.Find(Object.FindObjectsByType<OreVeinView>(FindObjectsSortMode.None), v => v.SiteKey == site);

        private static EquipmentView MachineView(GameId id) =>
            System.Array.Find(Object.FindObjectsByType<EquipmentView>(FindObjectsSortMode.None), v => v.EquipmentId == id);

        private void ListenNear(Component thing)
        {
            _audio.ListenAt = thing.transform.position;
            _audio.Rescan();
        }

        [UnityTest]
        public IEnumerator WorkSounds_AreWired_NothingPlaysWhenNothingWorks()
        {
            foreach (LoopSound sound in System.Enum.GetValues(typeof(LoopSound)))
            {
                AudioClip clip = _audio.ClipFor(sound);
                Assert.IsNotNull(clip, sound + " has a loop");
                Assert.AreEqual(1, clip.channels, sound + " is mono (small)");
                Assert.AreNotEqual(AudioClipLoadType.DecompressOnLoad, clip.loadType, sound + " stays compressed in memory");
            }
            _audio.Rescan();
            yield return null;
            yield return null;
            Assert.AreEqual(0, _audio.PlayingCount, "a new game is quiet");
        }

        [UnityTest]
        public IEnumerator Miners_DigWithPickaxes_SilentWhenTheyLeave_NoneAtSound0()
        {
            WorkerSystem workers = WorkerSystem.Current;
            Assert.AreEqual(HireResult.Success, workers.Hiring.TryHire(workers.Market.Candidates[0].Id, out GameId miner));
            yield return null;
            GameId vein = MiningSystem.Current.Veins.FindBySite("test_a");
            OreVeinView view = VeinView("test_a");
            Assert.IsNotNull(view, "the vein in the scene");
            ListenNear(view);
            Assert.AreEqual(AssignResult.Success, workers.Jobs.TryAssign(miner, vein));
            yield return null;
            Assert.IsFalse(_audio.IsPlaying(view, LoopSound.Pickaxe), "still walking there");
            yield return WaitFor(() => workers.Activities.Get(miner) == MinerActivity.Mining, 30f);
            Assert.AreEqual(MinerActivity.Mining, workers.Activities.Get(miner));
            yield return null;
            yield return null;
            Assert.IsTrue(_audio.IsPlaying(view, LoopSound.Pickaxe), "pickaxes while digging");
            Assert.Greater(_audio.VolumeOf(view), 0f);

            SoundSettings.SetSound(0);
            yield return null;
            Assert.IsFalse(_audio.IsPlaying(view, LoopSound.Pickaxe), "nothing at Sound 0%");
            SoundSettings.SetSound(100);
            yield return null;
            Assert.IsTrue(_audio.IsPlaying(view, LoopSound.Pickaxe));

            Assert.IsTrue(workers.Jobs.TryCancel(miner));
            yield return WaitFor(() => !_audio.IsPlaying(view, LoopSound.Pickaxe), 5f);
            Assert.IsFalse(_audio.IsPlaying(view, LoopSound.Pickaxe), "stops when the miner leaves");
        }

        [UnityTest]
        public IEnumerator Crusher_Thumps_WhileCrushing_QuieterFarAway_SilentBeyondFar()
        {
            CrusherWork crusher = ProcessingSystem.Current.Crusher;
            CrusherView view = Object.FindAnyObjectByType<CrusherView>();
            ListenNear(view);
            AddOre(ProcessingSystem.Current.CrusherStorageId(), ResourceType.RawOre, 10_000);
            crusher.SetOn(true);
            yield return WaitFor(() => crusher.State == CrusherState.Crushing, 10f);
            Assert.AreEqual(CrusherState.Crushing, crusher.State);
            yield return null;
            Assert.IsTrue(_audio.IsPlaying(view, LoopSound.Crusher), "thumping while crushing");
            float close = _audio.VolumeOf(view);
            Assert.Greater(close, 0f);

            // the listening point moves away along the ground
            _audio.ListenAt = view.transform.position + new Vector3(40f, 0f, 0f);
            _audio.Refresh();
            float far = _audio.VolumeOf(view);
            Assert.Greater(far, 0f, "still heard 40 m away");
            Assert.Less(far, close, "but quieter");
            _audio.ListenAt = view.transform.position + new Vector3(AudioRules.FarMeters + 5f, 0f, 0f);
            _audio.Refresh();
            Assert.IsFalse(_audio.IsPlaying(view, LoopSound.Crusher), "silent beyond " + AudioRules.FarMeters + " m");

            ListenNear(view);
            _audio.Refresh();
            Assert.IsTrue(_audio.IsPlaying(view, LoopSound.Crusher));
            crusher.SetOn(false);
            yield return null;
            yield return null;
            Assert.IsFalse(_audio.IsPlaying(view, LoopSound.Crusher), "switched off: quiet");
        }

        [UnityTest]
        public IEnumerator Truck_EngineWhileDriving_QuietWhileLoading()
        {
            WorkerSystem workers = WorkerSystem.Current;
            Assert.AreEqual(BuyResult.Success, VehicleSystem.Current.Purchase.TryBuy("equipment.dump_truck_basic", out GameId truck));
            Assert.AreEqual(HireResult.Success, workers.Hiring.TryHire(workers.Market.Candidates[0].Id, out GameId driver));
            yield return null;
            yield return null;
            Assert.AreEqual(OperatorResult.Success, workers.Operators.TryAssign(truck, driver));
            LogisticsSystem logistics = LogisticsSystem.Current;
            AddOre(logistics.SourceStorageId, ResourceType.RawOre, 30_000);
            Assert.AreEqual(TransportResult.Success, logistics.Requests.TryCreate(logistics.SourceStorageId, logistics.HopperStorageId,
                ResourceType.RawOre, 10_000, TransportPriority.Normal, GameTimeSystem.Current.Clock.TotalMinutes, out GameId _));
            EquipmentView view = MachineView(truck);
            Assert.IsNotNull(view);
            Assert.IsTrue(workers.TruckHauling.TrySetAuto(truck, true));
            Assert.IsTrue(VehicleSystem.Current.Fleet.TryGet(truck, out EquipmentState state));

            yield return WaitFor(() => state.WorkState == EquipmentWorkState.Moving, 60f);
            Assert.AreEqual(EquipmentWorkState.Moving, state.WorkState, "drives");
            ListenNear(view);
            _audio.Refresh();
            Assert.IsTrue(_audio.IsPlaying(view, LoopSound.Truck), "engine while driving");

            yield return WaitFor(() => workers.TruckHauling.StateOf(truck) == HaulState.Loading && state.WorkState != EquipmentWorkState.Moving, 60f);
            Assert.AreEqual(HaulState.Loading, workers.TruckHauling.StateOf(truck));
            ListenNear(view);
            _audio.Refresh();
            Assert.IsFalse(_audio.IsPlaying(view, LoopSound.Truck), "quiet while standing to load");
        }

        [UnityTest]
        public IEnumerator Excavator_HumsWhileItDigs()
        {
            WorkerSystem workers = WorkerSystem.Current;
            Assert.AreEqual(BuyResult.Success, VehicleSystem.Current.Purchase.TryBuy("equipment.excavator_basic", out GameId excavator));
            Assert.AreEqual(HireResult.Success, workers.Hiring.TryHire(workers.Market.Candidates[0].Id, out GameId op));
            yield return null;
            yield return null;
            GameId vein = MiningSystem.Current.Veins.FindBySite("test_b");
            Assert.AreEqual(EquipmentJobResult.Success, workers.EquipmentJobs.TrySend(vein, excavator));
            Assert.AreEqual(OperatorResult.Success, workers.Operators.TryAssign(excavator, op));
            Assert.IsTrue(VehicleSystem.Current.Fleet.TryGet(excavator, out EquipmentState state));
            EquipmentView view = MachineView(excavator);
            Assert.IsNotNull(view);

            yield return WaitFor(() => state.WorkState == EquipmentWorkState.Working, 60f);
            Assert.AreEqual(EquipmentWorkState.Working, state.WorkState, "digs");
            ListenNear(view);
            _audio.Refresh();
            Assert.IsTrue(_audio.IsPlaying(view, LoopSound.Excavator), "the hum while digging");

            Assert.AreEqual(EquipmentJobResult.Success, workers.EquipmentJobs.TryRecall(vein));
            yield return WaitFor(() => state.WorkState != EquipmentWorkState.Working, 10f);
            _audio.Refresh();
            Assert.IsFalse(_audio.IsPlaying(view, LoopSound.Excavator), "quiet when it stops digging");
        }

        [UnityTest]
        public IEnumerator Pausing_StopsTheWorkSounds()
        {
            CrusherWork crusher = ProcessingSystem.Current.Crusher;
            CrusherView view = Object.FindAnyObjectByType<CrusherView>();
            ListenNear(view);
            AddOre(ProcessingSystem.Current.CrusherStorageId(), ResourceType.RawOre, 10_000);
            crusher.SetOn(true);
            yield return WaitFor(() => _audio.IsPlaying(view, LoopSound.Crusher), 10f);
            Assert.IsTrue(_audio.IsPlaying(view, LoopSound.Crusher));
            GameTimeSystem.Current.Pause();
            yield return null;
            Assert.IsTrue(_audio.IsPaused, "the work sounds wait while paused");
            GameTimeSystem.Current.Resume();
            yield return null;
            Assert.IsFalse(_audio.IsPaused);
        }
    }
}
