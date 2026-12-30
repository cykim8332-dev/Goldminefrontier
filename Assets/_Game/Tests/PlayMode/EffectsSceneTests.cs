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
    /// STEP 124-A production effects in the real scene: the Effects object is wired; a vein's dust comes on while a miner digs it; the
    /// crusher's dust follows the crusher crushing; a truck throws stone chips when it starts loading; the gold plant sparkles when it makes
    /// gold (fewer bits at Low, none at Off, no steady dust at Low); the Stats window's grey Effects button goes High → Low → Off and the
    /// choice is remembered. (생산 효과 장면 테스트: 연결, 채굴 먼지, 쇄석기 먼지, 적재 부스러기, 금 반짝임, 품질, 통계 창 버튼)
    /// </summary>
    public class EffectsSceneTests
    {
        private GameEffects _effects;
        private bool _hadKey;
        private int _oldValue;

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            _hadKey = PlayerPrefs.HasKey(EffectSettings.Key);
            _oldValue = PlayerPrefs.GetInt(EffectSettings.Key, 0);
            EffectSettings.Set(EffectQuality.High);
            yield return SceneManager.LoadSceneAsync("TestMine", LoadSceneMode.Single);
            yield return null;
            ResetGame();
            LogisticsSystem.Current.Requests.SetAutoEnabled(false);
            _effects = Object.FindAnyObjectByType<GameEffects>();
            Assert.IsNotNull(_effects, "the Effects object is in the scene");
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
            if (_hadKey)
            {
                PlayerPrefs.SetInt(EffectSettings.Key, _oldValue);
            }
            else
            {
                PlayerPrefs.DeleteKey(EffectSettings.Key);
            }
            PlayerPrefs.Save();
            EffectSettings.Reload();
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

        private static Inventory Stock => InventorySystem.Current.Inventory;

        private static void AddOre(GameId storage, ResourceType type, long kilograms)
        {
            InventorySystem inventory = InventorySystem.Current;
            Assert.IsTrue(OreBatch.TryCreate(inventory.NewBatchId(), kilograms, kilograms * 5, GameId.None, out OreBatch batch));
            Assert.AreEqual(InventoryResult.Success, Stock.TryAddOre(inventory.NewTransactionId(), storage, type, batch, "test ore"));
        }

        [Test]
        public void EffectsObject_IsWired_NothingShowsWhenNothingWorks()
        {
            Assert.IsNotNull(_effects.MiningDustPrefab);
            Assert.IsNotNull(_effects.CrusherDustPrefab);
            Assert.IsNotNull(_effects.OreChipsPrefab);
            Assert.IsNotNull(_effects.GoldSparklePrefab);
            Assert.AreEqual(2, _effects.ChipPool.Count, "made ahead of time");
            Assert.AreEqual(2, _effects.SparklePool.Count);
            foreach (GameId vein in MiningSystem.Current.Veins.VeinIds)
            {
                Assert.IsFalse(_effects.IsVeinDustOn(vein), "nobody digs in a new game");
            }
            Assert.IsFalse(_effects.IsCrusherDustOn, "the crusher has no ore");
            foreach (ParticleSystem prefab in new[] { _effects.OreChipsPrefab, _effects.GoldSparklePrefab, _effects.MiningDustPrefab })
            {
                Assert.LessOrEqual(prefab.main.maxParticles, 40, prefab.name + " stays small for the phone");
                Assert.IsFalse(prefab.main.useUnscaledTime, "game time: stops when paused");
            }
        }

        [UnityTest]
        public IEnumerator VeinDust_ComesOnWhileAMinerDigs()
        {
            WorkerSystem workers = WorkerSystem.Current;
            Assert.AreEqual(HireResult.Success, workers.Hiring.TryHire(workers.Market.Candidates[0].Id, out GameId miner));
            yield return null;
            GameId vein = MiningSystem.Current.Veins.FindBySite("test_a");
            Assert.AreEqual(AssignResult.Success, workers.Jobs.TryAssign(miner, vein));
            yield return null;
            Assert.IsFalse(_effects.IsVeinDustOn(vein), "still walking there");
            yield return WaitFor(() => workers.Activities.Get(miner) == MinerActivity.Mining, 30f);
            Assert.AreEqual(MinerActivity.Mining, workers.Activities.Get(miner));
            yield return null;
            yield return null;
            Assert.IsTrue(_effects.IsVeinDustOn(vein), "dust while digging");
            EffectSettings.Set(EffectQuality.Low);
            yield return null;
            Assert.IsFalse(_effects.IsVeinDustOn(vein), "no steady dust at Low");
            EffectSettings.Set(EffectQuality.High);
            yield return null;
            Assert.IsTrue(_effects.IsVeinDustOn(vein));
            Assert.IsTrue(workers.Jobs.TryCancel(miner));
            yield return WaitFor(() => !_effects.IsVeinDustOn(vein), 5f);
            Assert.IsFalse(_effects.IsVeinDustOn(vein), "stops when the miner leaves");
        }

        [UnityTest]
        public IEnumerator CrusherDust_FollowsTheCrusherCrushing()
        {
            CrusherWork crusher = ProcessingSystem.Current.Crusher;
            AddOre(ProcessingSystem.Current.CrusherStorageId(), ResourceType.RawOre, 10_000);
            crusher.SetOn(true);
            yield return WaitFor(() => crusher.State == CrusherState.Crushing, 10f);
            Assert.AreEqual(CrusherState.Crushing, crusher.State);
            yield return null;
            Assert.IsTrue(_effects.IsCrusherDustOn, "dust while crushing");
            crusher.SetOn(false);
            yield return null;
            yield return null;
            Assert.IsFalse(_effects.IsCrusherDustOn, "switched off: no dust");
            crusher.SetOn(true);
            EffectSettings.Set(EffectQuality.Low);
            yield return WaitFor(() => crusher.State == CrusherState.Crushing, 10f);
            yield return null;
            Assert.IsFalse(_effects.IsCrusherDustOn, "no steady dust at Low");
        }

        [UnityTest]
        public IEnumerator Truck_ThrowsChips_WhenItStartsLoading()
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
            _effects.Rescan(); // the new truck is seen at once
            int before = _effects.ChipBursts;
            Assert.IsTrue(workers.TruckHauling.TrySetAuto(truck, true));
            yield return WaitFor(() => workers.TruckHauling.StateOf(truck) == HaulState.Loading, 60f);
            Assert.AreEqual(HaulState.Loading, workers.TruckHauling.StateOf(truck));
            yield return null;
            Assert.AreEqual(before + 1, _effects.ChipBursts, "one burst when loading starts");
            Assert.AreEqual(_effects.ChipCount, _effects.LastBurstBits);
            yield return null;
            Assert.AreEqual(before + 1, _effects.ChipBursts, "not again while it keeps loading");
            Assert.LessOrEqual(_effects.ChipPool.Count, _effects.ChipPool.Max);
        }

        [UnityTest]
        public IEnumerator GoldPlant_Sparkles_WhenItMakesGold_FewerAtLow_NoneAtOff()
        {
            GoldPlantWork plant = ProcessingSystem.Current.GoldPlant;
            GameId feed = ProcessingSystem.Current.CrusherStorageId();
            AddOre(feed, ResourceType.CrushedOre, 5_000);
            long made = plant.GoldMade;
            int before = _effects.SparkleBursts;
            yield return WaitFor(() => plant.GoldMade > made, 10f);
            Assert.Greater(plant.GoldMade, made, "the plant made gold");
            yield return null;
            Assert.Greater(_effects.SparkleBursts, before, "a sparkle");
            Assert.AreEqual(_effects.SparkleCount, _effects.LastBurstBits, "all of it at High");

            EffectSettings.Set(EffectQuality.Low);
            before = _effects.SparkleBursts;
            made = plant.GoldMade;
            yield return WaitFor(() => plant.GoldMade > made, 10f);
            yield return null;
            Assert.Greater(_effects.SparkleBursts, before);
            Assert.AreEqual(EffectRules.BurstCount(_effects.SparkleCount, EffectQuality.Low), _effects.LastBurstBits, "half at Low");

            EffectSettings.Set(EffectQuality.Off);
            before = _effects.SparkleBursts;
            made = plant.GoldMade;
            yield return WaitFor(() => plant.GoldMade > made, 10f);
            Assert.Greater(plant.GoldMade, made, "the plant still works");
            yield return null;
            Assert.AreEqual(before, _effects.SparkleBursts, "no sparkle at Off");
            Assert.LessOrEqual(_effects.SparklePool.Count, _effects.SparklePool.Max);
        }

        [UnityTest]
        public IEnumerator StatsButton_GoesHighLowOff_AndIsRemembered()
        {
            var stats = Object.FindAnyObjectByType<StatsPanel>();
            stats.Open();
            yield return null;
            Assert.IsNotNull(stats.EffectsButton, "the Effects button is wired");
            var themed = stats.EffectsButton.GetComponent<ThemedButton>();
            Assert.IsNotNull(themed);
            Assert.AreEqual(ButtonRole.Secondary, themed.Role, "grey");
            Assert.GreaterOrEqual(((RectTransform)stats.EffectsButton.transform).rect.height, 96f, "easy to touch");
            Assert.IsTrue(stats.EffectsButton.gameObject.activeInHierarchy);
            Assert.AreEqual("Effects: High", stats.EffectsText.text);
            stats.EffectsButton.onClick.Invoke();
            Assert.AreEqual("Effects: Low", stats.EffectsText.text);
            Assert.AreEqual(EffectQuality.Low, EffectSettings.Quality);
            stats.EffectsButton.onClick.Invoke();
            Assert.AreEqual("Effects: Off", stats.EffectsText.text);
            EffectSettings.Reload();
            Assert.AreEqual(EffectQuality.Off, EffectSettings.Quality, "kept on the phone");
            stats.EffectsButton.onClick.Invoke();
            Assert.AreEqual("Effects: High", stats.EffectsText.text);
            stats.Close();
        }
    }
}
