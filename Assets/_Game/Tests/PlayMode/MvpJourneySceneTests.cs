using System.Collections;
using System.IO;
using System.Reflection;
using GoldMineFrontier.Combat;
using GoldMineFrontier.Construction;
using GoldMineFrontier.Core;
using GoldMineFrontier.Data;
using GoldMineFrontier.Economy;
using GoldMineFrontier.Mining;
using GoldMineFrontier.Processing;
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
    /// STEP 110 the whole MVP in one run, the way a player goes through it (a temporary save folder): a new game, hiring a hand miner
    /// and an excavator driver, an excavator and a truck on Auto haul, mining, hauling, crushing and the gold plant by themselves, selling
    /// gold, building a fuel tank and upgrading the gold vault, two guards defending the vault against a real raid (they fight; every
    /// gram stolen is either back in the vault or counted lost), and saving and loading with everything back and the mine working on.
    /// (최초 MVP 전체 흐름: 새 게임 → 채용·장비 → 자동 채굴·운송·가공 → 판매 → 건설·업그레이드 → 습격·경비원 전투·도난·회수 → 저장·복원)
    /// </summary>
    public class MvpJourneySceneTests
    {
        private const float FastSpeed = 10f;
        private const long Gram = 1000;
        private const long KeepForThieves = 80 * Gram;

        private SaveSystem _saver;
        private DevSaveButtons _buttons;
        private RaidDirector _director;
        private ThiefController _thieves;
        private string _folder;
        private long _startMinute;

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            yield return SceneManager.LoadSceneAsync("TestMine", LoadSceneMode.Single);
            yield return null;
            _saver = SaveSystem.Current;
            _buttons = Object.FindAnyObjectByType<DevSaveButtons>();
            _director = Object.FindAnyObjectByType<RaidDirector>();
            _thieves = Object.FindAnyObjectByType<ThiefController>();
            _folder = Path.Combine(Path.GetTempPath(), "gmf_mvp_test_" + System.Guid.NewGuid().ToString("N"));
            _saver.UseStore(new SaveFileStore(_folder));
            _startMinute = GameTimeSystem.Current.Clock.TotalMinutes;
            yield return null;
        }

        [TearDown]
        public void TearDown()
        {
            Object.FindAnyObjectByType<SelectionController>()?.SetSelection(null);
            Object.FindAnyObjectByType<RaidResultPanel>()?.Close();
            Object.FindAnyObjectByType<ThiefSpawner>()?.Clear();
            if (GameTimeSystem.Current != null)
            {
                SetSpeedOptions(new[] { 1f, 2f, 3f });
                GameTimeSystem.Current.SetSpeed(1f);
                GameTimeSystem.Current.Resume();
            }
            SaveSystem.Current?.StartNewGame(); // everything back to the start, saved into the temporary folder
            GameTimeSystem.Current?.Clock?.SetTime(_startMinute);
            SaveSystem.Current?.UseStore(null);
            if (_folder != null && Directory.Exists(_folder))
            {
                Directory.Delete(_folder, true);
            }
        }

        private static void SetSpeedOptions(float[] options)
        {
            FieldInfo field = typeof(GameTimeSystem).GetField("_speedOptions", BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsNotNull(field, "GameTimeSystem._speedOptions");
            field.SetValue(GameTimeSystem.Current, options);
        }

        private static IEnumerator WaitFor(System.Func<bool> done, float seconds)
        {
            for (float t = 0f; t < seconds && !done(); t += Time.unscaledDeltaTime)
            {
                yield return null;
            }
        }

        private static long Money => EconomySystem.Current.Wallet.Balance;

        private static long MinedEverywhere()
        {
            long total = 0;
            OreVeins veins = MiningSystem.Current.Veins;
            foreach (GameId id in veins.VeinIds)
            {
                Assert.IsTrue(veins.TryGet(id, out OreVeinState v));
                total += v.ProducedKilograms;
            }
            return total;
        }

        private static void AssertOreAndGoldAddUp(long goldSold, long goldLost, string when)
        {
            GoldPlantWork plant = ProcessingSystem.Current.GoldPlant;
            Assert.AreEqual(MinedEverywhere(), MineSetup.RawOreEverywhere() + MineSetup.CrushedOreEverywhere() + plant.OreProcessed,
                when + ": every kilogram dug is in a storage, a truck, the crusher or went through the plant");
            Assert.AreEqual(plant.GoldMade, MineSetup.VaultGold() + goldSold + goldLost, when + ": gold made = in the vault + sold + lost to thieves");
        }

        private static BuildingState Starting(BuildingCategory category)
        {
            foreach (BuildingState b in ConstructionSystem.Current.Buildings.Buildings)
            {
                if (b.Card.Category == category && ConstructionSystem.Current.Buildings.IsStarting(b.Id))
                {
                    return b;
                }
            }
            Assert.Fail("no starting " + category);
            return null;
        }

        private static Vector2Int FreeCell(BuildingDefinition card)
        {
            for (int x = -13; x <= 13; x++)
            {
                for (int z = -13; z <= 13; z++)
                {
                    Vector2Int cell = new Vector2Int(x, z);
                    if (ConstructionSystem.Current.CheckPlacement(card, cell, BuildingRotation.Deg0).IsOk)
                    {
                        return cell;
                    }
                }
            }
            Assert.Fail("no free place for " + card.DisplayName);
            return default;
        }

        [UnityTest]
        [Timeout(900_000)]
        public IEnumerator WholeMvp_NewGameToSaveAndLoad()
        {
            // 1. New game
            Assert.IsTrue(_saver.StartNewGame(), "new game");
            yield return null;
            long startMoney = Money;
            Assert.AreEqual(0, WorkerSystem.Current.Roster.Count, "nobody hired yet");
            Assert.AreEqual(0, MineSetup.VaultGold(), "no gold yet");
            Assert.AreEqual(0, GuardSystem.Current.Hiring.Count);

            // 2. Hiring, a job, machines
            GameId miner = MineSetup.Miner(MineSetup.VeinA);
            yield return MineSetup.ExcavatorAt(MineSetup.VeinB);
            yield return MineSetup.HaulingTruck();
            Assert.AreEqual(3, WorkerSystem.Current.Roster.Count, "a hand miner and two drivers");
            Assert.Less(Money, startMoney, "hiring and machines cost money");
            Assert.GreaterOrEqual(Money, 0);

            // 3. Mining, hauling, crushing and the gold plant run by themselves
            SetSpeedOptions(new[] { 1f, 2f, 3f, FastSpeed });
            Assert.IsTrue(GameTimeSystem.Current.SetSpeed(FastSpeed));
            GameTimeSystem.Current.Resume();
            GoldPlantWork plant = ProcessingSystem.Current.GoldPlant;
            yield return WaitFor(() => plant.OreProcessed >= 20_000, 360f);
            GameTimeSystem.Current.Pause();
            Assert.GreaterOrEqual(plant.OreProcessed, 20_000, "two truck loads went through the plant");
            Assert.Greater(MiningSystem.Current.Veins.TryGet(MineSetup.VeinA, out OreVeinState a) ? a.ProducedKilograms : 0, 0, "the hand miner dug");
            Assert.IsTrue(WorkerSystem.Current.Jobs.TryGetJob(miner, out _, out _), "the miner keeps the vein job");
            AssertOreAndGoldAddUp(0, 0, "after mining");
            Assert.Greater(MineSetup.VaultGold(), KeepForThieves, "enough gold to sell and to keep some");

            // 4. Selling gold
            long sellable = EconomySystem.Current.GoldSale.SellableMilligrams(MineSetup.VaultGold() - KeepForThieves);
            long before = Money;
            Assert.AreEqual(GoldSaleResult.Success, EconomySystem.Current.GoldSale.TrySell(InventorySystem.Current.NewTransactionId(), sellable, out long dollars));
            Assert.AreEqual(sellable * 25 / 1000, dollars, "$25 a gram (STEP 132)");
            Assert.AreEqual(before + dollars, Money, "the sale is paid once");
            long goldSold = sellable;
            AssertOreAndGoldAddUp(goldSold, 0, "after the sale");

            // 5. Building and upgrading
            ConstructionSystem construction = ConstructionSystem.Current;
            BuildingDefinition tank = construction.Cards["building.fuel_tank_basic"];
            int buildings = construction.Buildings.Count;
            before = Money;
            Assert.AreEqual(BuildResult.Success, construction.TryBuild(tank, FreeCell(tank), BuildingRotation.Deg0, out GameId built, out PlacementCheck check), check.ToString());
            Assert.AreEqual(before - tank.BuildCost, Money, "paid for the fuel tank once");
            Assert.AreEqual(buildings + 1, construction.Buildings.Count);
            Assert.IsNotNull(construction.FindPlaced(built), "the fuel tank stands");
            BuildingState vaultBuilding = Starting(BuildingCategory.GoldVault);
            before = Money;
            Assert.AreEqual(BuildingUpgradeResult.Success, construction.TryUpgrade(vaultBuilding.Id, out long upgradeCost));
            Assert.AreEqual(before - upgradeCost, Money);
            Assert.AreEqual(1, vaultBuilding.UpgradeLevel);

            // 6. A raid against two guards defending the vault
            GuardPostPanel post = Object.FindAnyObjectByType<GuardPostPanel>();
            // STEP 133: two guards cost $1,600 now; this short journey has not earned that much yet, so the test adds the money
            // ("dev." is left out of the statistics and out of the ore-and-gold sums)
            Assert.AreEqual(MoneyResult.Success, EconomySystem.Current.TryEarn(2_000, "dev.mvp_journey", out _));
            Assert.AreEqual(GuardResult.Success, GuardSystem.Current.Hiring.TryHire(out GuardRecord g1));
            Assert.AreEqual(GuardResult.Success, GuardSystem.Current.Hiring.TryHire(out GuardRecord g2));
            Object.FindAnyObjectByType<SelectionController>().SetSelection(post.Post);
            post.Refresh();
            Assert.IsTrue(post.OnCommandClicked(GuardCommandKind.DefendVault));
            Object.FindAnyObjectByType<SelectionController>().SetSelection(null);
            Assert.GreaterOrEqual(Money, 0);

            long vaultBefore = MineSetup.VaultGold();
            long madeBefore = plant.GoldMade; // the plant keeps working while the thieves are there
            long lostBefore = _thieves.Ledger.TotalLost;
            int raidsBefore = _director.RaidsEnded;
            Assert.IsTrue(GameTimeSystem.Current.SetSpeed(3f));
            GameTimeSystem.Current.Resume();
            Assert.IsTrue(_director.StartNow(), "a raid is planned");
            Assert.AreEqual(RaidState.Warning, _director.State);
            yield return WaitFor(() => false, 3f); // the guards walk to the vault
            GameTimeSystem.Current.Clock.SetTime(_director.Plan.ArriveMinute);
            bool fought = false;
            for (float t = 0f; t < 150f && _director.RaidsEnded == raidsBefore; t += Time.unscaledDeltaTime)
            {
                yield return null;
                GuardMode m1 = GuardSystem.Current.Tactics.ModeOf(g1.Id);
                GuardMode m2 = GuardSystem.Current.Tactics.ModeOf(g2.Id);
                fought |= m1 == GuardMode.Fighting || m2 == GuardMode.Fighting;
            }
            GameTimeSystem.Current.Pause();
            Assert.AreEqual(raidsBefore + 1, _director.RaidsEnded, "the raid ended");
            RaidSummary raid = _director.LastSummary;
            Assert.Greater(raid.Thieves, 0);
            Assert.AreEqual(raid.Thieves, raid.Caught + raid.Escaped, "every thief was caught or got away");
            Assert.IsTrue(fought, "the guards fought");
            Assert.Greater(raid.Caught, 0, "two guards at the vault caught at least one thief");
            Assert.IsTrue(_thieves.Ledger.IsBalanced, "the stolen gold ledger adds up");
            Assert.AreEqual(0, _thieves.Ledger.TotalCarried, "no gold left in a sack");
            Assert.AreEqual(0, _thieves.Ledger.TotalReturning, "no gold waiting to go back");
            long goldLost = _thieves.Ledger.TotalLost - lostBefore;
            Assert.AreEqual(vaultBefore + (plant.GoldMade - madeBefore) - goldLost, MineSetup.VaultGold(),
                "the vault lost exactly what got away (the plant made " + (plant.GoldMade - madeBefore) + " mg meanwhile)");
            Debug.Log("[MvpJourney] raid: plant made " + (plant.GoldMade - madeBefore) + " mg, lost " + goldLost + " mg, caught " + raid.Caught + ", escaped " + raid.Escaped);
            AssertOreAndGoldAddUp(goldSold, goldLost, "after the raid");
            Object.FindAnyObjectByType<RaidResultPanel>()?.Close();

            // 7. Saving and loading
            long money = Money;
            long vault = MineSetup.VaultGold();
            long mined = MinedEverywhere();
            int workers = WorkerSystem.Current.Roster.Count;
            int guards = GuardSystem.Current.Hiring.Count;
            int buildingCount = construction.Buildings.Count;
            long day = GameTimeSystem.Current.Clock.TotalMinutes;
            Assert.AreEqual(SaveWriteResult.Success, _saver.SaveNow("test"));

            Assert.AreEqual(MoneyResult.Success, EconomySystem.Current.TryEarn(500, "test", out _)); // change the money after the save (STEP 132: little cash is left here, so earn instead of spend)
            Assert.AreEqual(BuildingChangeResult.Success, construction.TryDemolish(built, out _));
            yield return null;
            Assert.IsTrue(_buttons.LoadNow(), _buttons.LastError);
            yield return null;
            Assert.AreEqual(money, Money, "money as saved");
            Assert.AreEqual(vault, MineSetup.VaultGold(), "gold as saved");
            Assert.AreEqual(mined, MinedEverywhere());
            Assert.AreEqual(workers, WorkerSystem.Current.Roster.Count);
            Assert.AreEqual(guards, GuardSystem.Current.Hiring.Count);
            Assert.AreEqual(buildingCount, construction.Buildings.Count);
            Assert.IsNotNull(construction.FindPlaced(built), "the fuel tank is back");
            Assert.AreEqual(1, Starting(BuildingCategory.GoldVault).UpgradeLevel, "the upgrade is kept");
            Assert.AreEqual(day, GameTimeSystem.Current.Clock.TotalMinutes, "the time as saved");
            AssertOreAndGoldAddUp(goldSold, goldLost, "after loading");

            // 8. The mine works on after loading
            Assert.IsTrue(GameTimeSystem.Current.SetSpeed(FastSpeed));
            GameTimeSystem.Current.Resume();
            yield return WaitFor(() => MinedEverywhere() > mined, 60f);
            GameTimeSystem.Current.Pause();
            Assert.Greater(MinedEverywhere(), mined, "mining carries on after loading");
            Assert.GreaterOrEqual(Money, 0);
        }
    }
}
