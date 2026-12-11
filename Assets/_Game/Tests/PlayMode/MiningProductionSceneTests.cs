using System.Collections;
using GoldMineFrontier.Core;
using GoldMineFrontier.Economy;
using GoldMineFrontier.Mining;
using NUnit.Framework;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GoldMineFrontier.Tests.PlayMode
{
    /// <summary>
    /// STEP 051: in the real scene, game minutes from the game clock mine veins with workers into the ore storage —
    /// the vein loses exactly what the storage gains (with its gold), at every speed, and nothing happens without workers.
    /// (실제 장면: 게임 시계의 1분마다 광부가 있는 광맥 → 광석 저장소, 배속 무관, 광부 없으면 그대로)
    /// </summary>
    public class MiningProductionSceneTests
    {
        private MiningSystem _mining;
        private Inventory _inventory;
        private GameClock _clock;
        private long _nextWorker = 900_000;

        private System.Func<GameId, bool> _savedFilter;
        private System.Func<GameId, MinerPower> _savedPower;

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            yield return SceneManager.LoadSceneAsync("TestMine", LoadSceneMode.Single);
            yield return null;
            _mining = MiningSystem.Current;
            Assert.IsNotNull(_mining, "Mining started");
            _inventory = InventorySystem.Current.Inventory;
            _clock = GameTimeSystem.Current.Clock;
            _mining.Veins.ResetToNewGame();
            _inventory.ResetToNewGame();
            _mining.Production.Reset(_clock.TotalMinutes);
            // STEP 064: production counts only miners standing at the vein in Mining. These tests list fake workers
            // straight on the vein, so the filter is switched off here and put back after.
            _savedFilter = _mining.Production.IsWorkerWorking;
            _mining.Production.IsWorkerWorking = null;
            _savedPower = _mining.Production.WorkerPower; // STEP 065: fake workers have no stats, so they mine as plain miners
            _mining.Production.WorkerPower = null;
        }

        [TearDown]
        public void TearDown()
        {
            if (MiningSystem.Current != null)
            {
                MiningSystem.Current.Production.IsWorkerWorking = _savedFilter;
                MiningSystem.Current.Production.WorkerPower = _savedPower;
            }
            if (GameTimeSystem.Current != null)
            {
                GameTimeSystem.Current.SetSpeed(1f);
                GameTimeSystem.Current.Resume();
            }
            MiningSystem.Current?.Veins.ResetToNewGame();
            InventorySystem.Current?.Inventory.ResetToNewGame();
        }

        private GameId AddWorkers(int veinIndex, int count)
        {
            GameId vein = _mining.Veins.VeinIds[veinIndex];
            for (int i = 0; i < count; i++)
            {
                Assert.AreEqual(VeinResult.Success, _mining.Veins.TryAddWorker(vein, new GameId(EntityKind.Worker, ++_nextWorker)));
            }
            return vein;
        }

        [Test]
        public void Production_IsConnected_ToTheOreStorage()
        {
            MiningProduction production = _mining.Production;
            Assert.IsNotNull(production, "mining production runs with the mining system");
            Assert.AreEqual(InventorySystem.Current.FindStorageFor(ResourceType.RawOre), production.OreStorageId, "mined ore goes to the ore storage");
            Assert.LessOrEqual(production.LastMinute, _clock.TotalMinutes, "follows the game clock");
        }

        [Test]
        public void WithoutWorkers_GameMinutesChangeNothing()
        {
            GameId store = _mining.Production.OreStorageId;
            long before = _inventory.GetAmount(store, ResourceType.RawOre);
            long left = _mining.Veins.TotalRemainingKilograms;
            for (int i = 0; i < 20; i++)
            {
                _clock.Advance(GameClock.MaxRealSecondsPerStep);
            }
            Assert.AreEqual(before, _inventory.GetAmount(store, ResourceType.RawOre));
            Assert.AreEqual(left, _mining.Veins.TotalRemainingKilograms, "the test veins have no miners yet (assigned from STEP 064)");
        }

        [UnityTest]
        public IEnumerator GameMinutes_MoveOreFromVeinToStorage_AtEverySpeed()
        {
            GameId store = _mining.Production.OreStorageId;
            GameId veinId = AddWorkers(0, 3);
            Assert.IsTrue(_mining.Veins.TryGet(veinId, out OreVeinState vein));
            long startMinute = _clock.TotalMinutes;
            long initial = vein.InitialReserveKilograms;
            long stockStart = _inventory.GetAmount(store, ResourceType.RawOre);
            long goldStart = _inventory.GetOreGold(store, ResourceType.RawOre);

            foreach (float speed in new[] { 1f, 2f, 3f })
            {
                Assert.IsTrue(GameTimeSystem.Current.SetSpeed(speed));
                for (int i = 0; i < 30; i++)
                {
                    yield return null; // the game clock runs on its own
                }
                Assert.AreEqual(initial, vein.RemainingKilograms + _inventory.GetAmount(store, ResourceType.RawOre) - stockStart, speed + "x: ore left + stored = start");
                Assert.AreEqual(vein.ProducedGoldMilligrams, _inventory.GetOreGold(store, ResourceType.RawOre) - goldStart, speed + "x: the storage holds the mined gold");
            }

            // Make sure some game minutes really passed, then compare with the calculator.
            for (int i = 0; i < 20; i++)
            {
                _clock.Advance(GameClock.MaxRealSecondsPerStep);
            }
            long minutes = _clock.TotalMinutes - startMinute;
            Assert.Greater(minutes, 0, "game minutes passed");
            Assert.AreEqual(MiningCalculator.Kilograms(_mining.Rates, vein.RockHardness, 3, minutes), vein.ProducedKilograms,
                "mined exactly the calculator's amount for the game minutes that passed");
            Assert.AreEqual(_clock.TotalMinutes, _mining.Production.LastMinute, "every minute produced");
        }

        [UnityTest]
        public IEnumerator Paused_MinesNothing()
        {
            GameId veinId = AddWorkers(0, 3);
            Assert.IsTrue(_mining.Veins.TryGet(veinId, out OreVeinState vein));
            GameTimeSystem.Current.Pause();
            long produced = vein.ProducedKilograms;
            for (int i = 0; i < 30; i++)
            {
                yield return null;
            }
            Assert.AreEqual(produced, vein.ProducedKilograms, "paused game time: no mining");
        }
    }
}
