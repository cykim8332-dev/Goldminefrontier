using System.Collections;
using System.IO;
using System.Reflection;
using GoldMineFrontier.Construction;
using GoldMineFrontier.Core;
using GoldMineFrontier.Data;
using GoldMineFrontier.Economy;
using GoldMineFrontier.Mining;
using GoldMineFrontier.Save;
using GoldMineFrontier.Stats;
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
    /// STEP 109 in the test mine (a temporary save folder): after loading, the building objects follow the saved list (built ones come
    /// back, later ones go), mining and hauling carry on with the truck's load, the app start carries on from the save (or the backup;
    /// both broken → a new game, a red notice and the broken files kept aside), and the development New game button (two taps) starts
    /// everything again. (불러오기 복원: 건물 모양·작업·짐 이어짐·앱 시작 이어하기·둘 다 망가짐·새 게임)
    /// </summary>
    public class SaveRestoreSceneTests
    {
        private const float FastSpeed = 10f;
        private static readonly Vector2Int SouthWest = new Vector2Int(-13, -13);

        private SaveSystem _saver;
        private DevSaveButtons _buttons;
        private string _folder;
        private long _startMinute;

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            yield return SceneManager.LoadSceneAsync("TestMine", LoadSceneMode.Single);
            yield return null;
            MineSetup.ResetGame();
            GuardSystem.Current?.ResetToNewGame();
            _saver = SaveSystem.Current;
            _buttons = Object.FindAnyObjectByType<DevSaveButtons>();
            _folder = Path.Combine(Path.GetTempPath(), "gmf_restore_test_" + System.Guid.NewGuid().ToString("N"));
            _saver.UseStore(new SaveFileStore(_folder));
            _startMinute = GameTimeSystem.Current.Clock.TotalMinutes;
            ConstructionSystem.Current.SyncObjects();
            yield return null;
        }

        [TearDown]
        public void TearDown()
        {
            if (GameTimeSystem.Current != null)
            {
                SetSpeedOptions(new[] { 1f, 2f, 3f });
                GameTimeSystem.Current.SetSpeed(1f);
                GameTimeSystem.Current.Resume();
                GameTimeSystem.Current.Clock.SetTime(_startMinute);
            }
            MineSetup.ResetGame();
            GuardSystem.Current?.ResetToNewGame();
            WorkerSystem.Current?.RebuildAfterLoad();
            ConstructionSystem.Current?.SyncObjects();
            SaveSystem.Current?.UseStore(null);
            if (_folder != null && Directory.Exists(_folder))
            {
                Directory.Delete(_folder, true);
            }
        }

        private static BuildingDefinition Plant => ConstructionSystem.Current.Cards["building.gold_plant_basic"];

        private static void SetSpeedOptions(float[] options)
        {
            FieldInfo field = typeof(GameTimeSystem).GetField("_speedOptions", BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsNotNull(field, "GameTimeSystem._speedOptions");
            field.SetValue(GameTimeSystem.Current, options);
        }

        [UnityTest]
        public IEnumerator Load_BuildingObjects_FollowTheSave()
        {
            ConstructionSystem construction = ConstructionSystem.Current;
            int starting = construction.Buildings.Count;
            Assert.AreEqual(SaveWriteResult.Success, _saver.SaveNow("test")); // nothing built yet

            Assert.AreEqual(BuildResult.Success, construction.TryBuild(Plant, SouthWest, BuildingRotation.Deg0, out GameId later, out PlacementCheck check), check.ToString());
            Assert.IsNotNull(construction.FindPlaced(later));
            Assert.IsTrue(_buttons.LoadNow(), _buttons.LastError);
            Assert.AreEqual(starting, construction.Buildings.Count);
            Assert.IsNull(construction.FindPlaced(later), "a building built after the save goes");
            yield return null;
            Assert.IsTrue(construction.CheckPlacement(Plant, SouthWest, BuildingRotation.Deg0).IsOk, "its cells are free again");

            Assert.AreEqual(BuildResult.Success, construction.TryBuild(Plant, SouthWest, BuildingRotation.Deg0, out GameId kept, out check), check.ToString());
            Assert.AreEqual(SaveWriteResult.Success, _saver.SaveNow("test"));
            Assert.AreEqual(BuildingChangeResult.Success, construction.TryDemolish(kept, out _));
            yield return null;
            Assert.IsNull(construction.FindPlaced(kept));

            Assert.IsTrue(_buttons.LoadNow(), _buttons.LastError);
            PlacedBuilding back = construction.FindPlaced(kept);
            Assert.IsNotNull(back, "a building demolished after the save comes back");
            Assert.AreEqual(SouthWest, back.OriginCell);
            Assert.AreEqual(starting + 1, construction.Buildings.Count);
            Assert.IsFalse(construction.CheckPlacement(Plant, SouthWest, BuildingRotation.Deg0).IsOk, "its cells are taken");
            foreach (BuildingState b in construction.Buildings.Buildings)
            {
                Assert.IsNotNull(construction.FindPlaced(b.Id), b + " has its object");
            }
        }

        [UnityTest]
        public IEnumerator Load_MiningAndHauling_CarryOnWithTheTruckLoad()
        {
            GameId vein = MineSetup.VeinB;
            yield return MineSetup.ExcavatorAt(vein);
            yield return MineSetup.HaulingTruck();
            GameId miner = MineSetup.Miner(vein);
            GameId truck = GameId.None;
            foreach (GameId id in VehicleSystem.Current.Fleet.EquipmentIds)
            {
                if (VehicleSystem.Current.Fleet.TryGet(id, out EquipmentState e) && e.Model.Category == EquipmentCategory.DumpTruck)
                {
                    truck = id;
                }
            }
            Assert.IsTrue(truck.IsValid);
            SetSpeedOptions(new[] { 1f, 2f, 3f, FastSpeed });
            Assert.IsTrue(GameTimeSystem.Current.SetSpeed(FastSpeed));
            GameTimeSystem.Current.Resume();
            float end = Time.realtimeSinceStartup + 90f;
            while (VehicleSystem.Current.Fleet.LoadKilograms(truck) <= 0 && Time.realtimeSinceStartup < end)
            {
                yield return null;
            }
            long load = VehicleSystem.Current.Fleet.LoadKilograms(truck);
            Assert.Greater(load, 0, "the truck has ore aboard");
            GameTimeSystem.Current.Pause();
            Assert.AreEqual(SaveWriteResult.Success, _saver.SaveNow("test"));
            long produced = Produced(vein);
            long hauled = Hauled();

            Assert.IsTrue(_buttons.LoadNow(), _buttons.LastError);
            Assert.AreEqual(load, VehicleSystem.Current.Fleet.LoadKilograms(truck), "the ore aboard is still aboard");
            Assert.AreEqual(produced, Produced(vein));
            Assert.IsTrue(WorkerSystem.Current.Jobs.TryGetJob(miner, out _, out _), "the miner keeps its vein job");

            GameTimeSystem.Current.Resume();
            end = Time.realtimeSinceStartup + 120f;
            while ((Produced(vein) <= produced || Hauled() <= hauled) && Time.realtimeSinceStartup < end)
            {
                yield return null;
            }
            Assert.Greater(Produced(vein), produced, "mining carries on");
            Assert.Greater(Hauled(), hauled, "the truck delivers after loading");
            Assert.AreNotEqual(MinerActivity.Idle, WorkerSystem.Current.Activities.Get(miner), "the miner went back to work");
        }

        private static long Produced(GameId vein) => MiningSystem.Current.Veins.TryGet(vein, out OreVeinState v) ? v.ProducedKilograms : 0;

        private static long Hauled()
        {
            StatsBook book = StatsSystem.Current.Book;
            return (book.Yesterday != null ? book.Yesterday.hauledKg : 0) + book.Today.hauledKg;
        }

        [UnityTest]
        public IEnumerator AppStart_CarriesOnFromTheSave_OrTheBackup()
        {
            Assert.AreEqual(StartLoadResult.NoSave, _saver.LoadOnStart(), "no save: a new game");
            long money = EconomySystem.Current.Wallet.Balance;
            Assert.AreEqual(SaveWriteResult.Success, _saver.SaveNow("test"));
            Assert.AreEqual(MoneyResult.Success, EconomySystem.Current.TrySpend(700, "test", out _));
            Assert.AreEqual(SaveWriteResult.Success, _saver.SaveNow("test"));
            Assert.AreEqual(MoneyResult.Success, EconomySystem.Current.TrySpend(300, "test", out _));

            Assert.AreEqual(StartLoadResult.Loaded, _saver.LoadOnStart());
            Assert.AreEqual(money - 700, EconomySystem.Current.Wallet.Balance, "carried on from the save file");

            File.WriteAllText(_saver.Store.MainPath, "not a save");
            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("loaded the backup"));
            Assert.AreEqual(StartLoadResult.FromBackup, _saver.LoadOnStart());
            Assert.AreEqual(money, EconomySystem.Current.Wallet.Balance, "carried on from the backup");
            yield return null;
        }

        [UnityTest]
        public IEnumerator AppStart_BothBroken_NewGame_RedNotice_BrokenFilesKept()
        {
            Assert.AreEqual(SaveWriteResult.Success, _saver.SaveNow("test"));
            Assert.AreEqual(SaveWriteResult.Success, _saver.SaveNow("test"));
            File.WriteAllText(_saver.Store.MainPath, "broken one");
            File.WriteAllText(_saver.Store.BackupPath, "broken two");
            Assert.AreEqual(MoneyResult.Success, EconomySystem.Current.TrySpend(100, "test", out _));
            long money = EconomySystem.Current.Wallet.Balance;

            LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("could not be loaded"));
            Assert.AreEqual(StartLoadResult.Failed, _saver.LoadOnStart());
            Assert.AreEqual(money, EconomySystem.Current.Wallet.Balance, "nothing was changed");
            Assert.IsFalse(_saver.Store.HasSave, "the broken files are moved aside");
            Assert.AreEqual("broken one", File.ReadAllText(_saver.Store.BrokenPath));
            Assert.AreEqual("broken two", File.ReadAllText(_saver.Store.BrokenBackupPath));
            BuildNotice notice = Object.FindAnyObjectByType<BuildNotice>();
            Assert.IsTrue(notice.IsShowing);
            Assert.AreEqual(BuildNotice.LoadFailedText, notice.Text.text);
            Assert.AreEqual(SaveWriteResult.Success, _saver.SaveNow("test"), "the next save is a new file");
            Assert.AreEqual("broken one", File.ReadAllText(_saver.Store.BrokenPath), "and does not touch the broken ones");
            yield return null;
        }

        [UnityTest]
        public IEnumerator NewGameButton_TwoTaps_StartsAgainAndSaves()
        {
            long start = EconomySystem.Current.Wallet.Balance;
            Assert.AreEqual(GuardResult.Success, GuardSystem.Current.Hiring.TryHire(out _));
            Assert.AreEqual(BuildResult.Success, ConstructionSystem.Current.TryBuild(Plant, SouthWest, BuildingRotation.Deg0, out GameId built, out PlacementCheck check), check.ToString());
            Assert.IsTrue(_buttons.NewGameButton.gameObject.activeSelf, "development button shows in the editor");

            Assert.IsFalse(_buttons.NewGamePressed(), "the first tap only asks");
            Assert.IsTrue(_buttons.AskingNewGame);
            Assert.AreEqual("Sure?", _buttons.NewGameButton.GetComponentInChildren<TMPro.TMP_Text>().text);
            StringAssert.StartsWith("Start a new game?", _buttons.StatusText.text);
            Assert.AreEqual(1, GuardSystem.Current.Hiring.Count, "nothing changed yet");

            Assert.IsTrue(_buttons.NewGamePressed());
            Assert.AreEqual(start, EconomySystem.Current.Wallet.Balance);
            Assert.AreEqual(0, GuardSystem.Current.Hiring.Count);
            Assert.IsNull(ConstructionSystem.Current.FindPlaced(built), "the built plant is gone");
            Assert.IsTrue(File.Exists(_saver.Store.MainPath), "the new game is saved");
            Assert.AreEqual("New game", _buttons.NewGameButton.GetComponentInChildren<TMPro.TMP_Text>().text);
            Assert.AreEqual(BuildResult.Success, ConstructionSystem.Current.TryBuild(Plant, SouthWest, BuildingRotation.Deg0, out GameId again, out check),
                "building works after a new game (ids never repeat): " + check);
            Assert.AreNotEqual(built, again);
            yield return null;
        }

        // STEP 110 fix: a new game (and a load) makes the veins again with new ids; the vein objects link to them again, so a tap opens
        // the vein window and a miner sent there finds the vein and digs.
        [UnityTest]
        public IEnumerator NewGameAndLoad_VeinObjectsLinkAgain_WindowOpens_MinerDigs()
        {
            Assert.IsTrue(_saver.StartNewGame());
            Assert.AreEqual(SaveWriteResult.Success, _saver.SaveNow("test"));
            Assert.IsTrue(_saver.StartNewGame(), "a second new game: ids differ from the save's");
            Assert.IsTrue(_buttons.LoadNow(), _buttons.LastError);
            yield return null;
            foreach (OreVeinView view in Object.FindObjectsByType<OreVeinView>(FindObjectsSortMode.None))
            {
                GameId current = MiningSystem.Current.Veins.FindBySite(view.SiteKey);
                Assert.IsTrue(current.IsValid);
                Assert.AreEqual(current, view.VeinId, view.name + " follows the loaded vein");
            }

            OreVeinView veinA = null;
            foreach (OreVeinView view in Object.FindObjectsByType<OreVeinView>(FindObjectsSortMode.None))
            {
                if (view.VeinId == MineSetup.VeinA)
                {
                    veinA = view;
                }
            }
            Assert.IsNotNull(veinA);
            VeinInfoPanel panel = Object.FindAnyObjectByType<VeinInfoPanel>();
            Object.FindAnyObjectByType<SelectionController>().SetSelection(veinA.GetComponent<SelectableObject>());
            panel.Refresh();
            Assert.IsTrue(panel.IsOpen, "the vein window opens");
            Assert.AreEqual(MineSetup.VeinA, panel.ShownVeinId);
            Object.FindAnyObjectByType<SelectionController>().SetSelection(null);

            MineSetup.Miner(MineSetup.VeinA);
            SetSpeedOptions(new[] { 1f, 2f, 3f, FastSpeed });
            Assert.IsTrue(GameTimeSystem.Current.SetSpeed(FastSpeed));
            GameTimeSystem.Current.Resume();
            float end = Time.realtimeSinceStartup + 60f;
            while (Produced(MineSetup.VeinA) == 0 && Time.realtimeSinceStartup < end)
            {
                yield return null;
            }
            Assert.Greater(Produced(MineSetup.VeinA), 0, "the miner found the vein and dug");
        }

        [UnityTest]
        public IEnumerator NewGameButton_AskExpires()
        {
            Assert.IsFalse(_buttons.NewGamePressed());
            for (float t = 0f; t < DevSaveButtons.ConfirmSeconds + 1f; t += Time.unscaledDeltaTime)
            {
                yield return null;
            }
            Assert.IsFalse(_buttons.AskingNewGame);
            Assert.AreEqual("New game", _buttons.NewGameButton.GetComponentInChildren<TMPro.TMP_Text>().text);
            Assert.IsFalse(_buttons.NewGamePressed(), "after waiting it asks again");
        }
    }
}
