using System.Collections;
using System.IO;
using System.Text;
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
    /// STEP 133 raid report (not a pass/fail test: [Explicit], run by name). For each defence it runs <see cref="Raids"/> raids in the
    /// real scene at 3x, each one fresh: the vault holds <see cref="VaultGrams"/> g with a whole door, the guards are hired anew at the
    /// post (so none is still hurt from the last raid), the raid starts with its warning and the clock jumps to the arrival. It prints
    /// thieves caught and escaped, gold stolen, brought back and lost, and the loss per raid next to what the guards cost.
    /// Saving goes to a temporary folder. (습격 비교표: 경비원 수·명령마다 습격을 여러 번 돌려 잡은 수·도난·회수·손실·경비 비용 출력)
    /// </summary>
    [Explicit("STEP 133 raid report: slow, prints a table")]
    [Timeout(1_800_000)]
    public class RaidReportTests
    {
        private const int Raids = 5;
        private const long VaultGrams = 500;
        private const float RaidSpeed = 3f;
        private static readonly StringBuilder Report = new StringBuilder();

        private RaidDirector _director;
        private RaidTarget _vault;
        private string _folder;
        private long _startMinute;

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            yield return SceneManager.LoadSceneAsync("TestMine", LoadSceneMode.Single);
            yield return null;
            _folder = Path.Combine(Path.GetTempPath(), "gmf_raid_report_" + System.Guid.NewGuid().ToString("N"));
            SaveSystem.Current.UseStore(new SaveFileStore(_folder));
            MineSetup.ResetGame();
            GuardSystem.Current.ResetToNewGame();
            CombatSystem.Current.ResetToNewGame();
            _director = Object.FindAnyObjectByType<RaidDirector>();
            _vault = Object.FindAnyObjectByType<RaidTarget>();
            _director.ResetToNewGame();
            _vault.ResetToNewGame();
            _startMinute = GameTimeSystem.Current.Clock.TotalMinutes;
            Assert.AreEqual(MoneyResult.Success, EconomySystem.Current.TryEarn(100_000, "dev.raid_report", out _), "money for the guards");
            yield return null;
        }

        [TearDown]
        public void TearDown()
        {
            Object.FindAnyObjectByType<SelectionController>()?.SetSelection(null);
            Object.FindAnyObjectByType<RaidResultPanel>()?.Close();
            Object.FindAnyObjectByType<ThiefSpawner>()?.Clear();
            Object.FindAnyObjectByType<RaidDirector>()?.ResetToNewGame();
            Object.FindAnyObjectByType<RaidTarget>()?.ResetToNewGame();
            GameTimeSystem.Current?.SetSpeed(1f);
            GameTimeSystem.Current?.Resume();
            GameTimeSystem.Current?.Clock?.SetTime(_startMinute);
            GuardSystem.Current?.ResetToNewGame();
            CombatSystem.Current?.ResetToNewGame();
            MineSetup.ResetGame();
            if (_folder != null && Directory.Exists(_folder))
            {
                Directory.Delete(_folder, true); // the test's own temporary folder
            }
        }

        [UnityTest]
        public IEnumerator A_NoGuards() => Run("A no guards", 0, GuardCommandKind.Auto);

        [UnityTest]
        public IEnumerator B_OneGuardOnPatrol() => Run("B 1 guard, Auto", 1, GuardCommandKind.Auto);

        [UnityTest]
        public IEnumerator C_TwoGuardsOnPatrol() => Run("C 2 guards, Auto", 2, GuardCommandKind.Auto);

        [UnityTest]
        public IEnumerator D_TwoGuardsDefendTheVault() => Run("D 2 guards, Defend vault", 2, GuardCommandKind.DefendVault);

        [UnityTest]
        public IEnumerator E_FourGuardsOnPatrol() => Run("E 4 guards, Auto", 4, GuardCommandKind.Auto);

        [UnityTest]
        public IEnumerator F_Day15_TwoGuardsOnPatrol() => Run("F day 15, 2 guards, Auto", 2, GuardCommandKind.Auto, 15);

        [UnityTest]
        public IEnumerator G_Day15_FourGuardsOnPatrol() => Run("G day 15, 4 guards, Auto", 4, GuardCommandKind.Auto, 15);

        [UnityTest]
        public IEnumerator H_Day15_FourGuardsDefendTheVault() => Run("H day 15, 4 guards, Defend vault", 4, GuardCommandKind.DefendVault, 15);

        [Test]
        public void Z_PrintReport()
        {
            Debug.Log("[RaidReport] STEP 133 defence comparison\n" + Report);
            TestContext.WriteLine(Report.ToString());
        }

        private IEnumerator Run(string defence, int guards, GuardCommandKind command, int day = 0)
        {
            int thieves = 0, caught = 0, escaped = 0, done = 0;
            long stolen = 0, recovered = 0, lost = 0;
            var perRaid = new StringBuilder();
            for (int raid = 0; raid < Raids; raid++)
            {
                // a fresh start for every raid
                Object.FindAnyObjectByType<RaidResultPanel>()?.Close();
                Object.FindAnyObjectByType<ThiefSpawner>()?.Clear();
                GuardSystem.Current.ResetToNewGame();
                CombatSystem.Current.ResetToNewGame();
                _vault.ResetToNewGame();
                if (day > 0)
                {
                    GameTimeSystem.Current.Clock.SetTime(GameClock.ToTotalMinutes(day, 8, 0)); // raids grow with the day (STEP 133)
                }
                FillVault();
                for (int g = 0; g < guards; g++)
                {
                    Assert.AreEqual(GuardResult.Success, GuardSystem.Current.Hiring.TryHire(out _));
                }
                yield return null;
                if (command != GuardCommandKind.Auto)
                {
                    GuardPostPanel post = Object.FindAnyObjectByType<GuardPostPanel>();
                    SelectionController selection = Object.FindAnyObjectByType<SelectionController>();
                    selection.SetSelection(post.Post);
                    post.Refresh();
                    Assert.IsTrue(post.OnCommandClicked(command), "the command was given");
                    selection.SetSelection(null);
                }

                int ended = _director.RaidsEnded;
                Assert.IsTrue(GameTimeSystem.Current.SetSpeed(RaidSpeed));
                GameTimeSystem.Current.Resume();
                Assert.IsTrue(_director.StartNow(), "a raid is planned");
                float walk = Time.realtimeSinceStartup + 4f; // the guards take their places during the warning
                while (Time.realtimeSinceStartup < walk)
                {
                    yield return null;
                }
                GameTimeSystem.Current.Clock.SetTime(_director.Plan.ArriveMinute);
                float end = Time.realtimeSinceStartup + 240f;
                while (_director.RaidsEnded == ended && Time.realtimeSinceStartup < end)
                {
                    yield return null;
                }
                GameTimeSystem.Current.Pause();
                if (_director.RaidsEnded == ended)
                {
                    perRaid.Append("[raid " + (raid + 1) + " did not end in 240 s] ");
                    continue;
                }
                RaidSummary s = _director.LastSummary;
                done++;
                thieves += s.Thieves;
                caught += s.Caught;
                escaped += s.Escaped;
                stolen += s.Stolen;
                recovered += s.Recovered;
                lost += s.Lost;
                perRaid.Append(s.Side + " " + s.Caught + "/" + s.Thieves + " lost " + (s.Lost / 1000f).ToString("0.0") + " g; ");
            }

            long price = EconomySystem.Current.GoldSale.PricePerGram;
            float lostPerRaid = done > 0 ? lost / 1000f / done : 0f;
            long guardCost = guards * GuardSystem.Current.Rules.DailyWage;
            string line = defence + " | raids " + done + "/" + Raids + " | thieves " + thieves + ": caught " + caught + ", escaped " + escaped
                + " | stolen " + (stolen / 1000f).ToString("0.0") + " g, recovered " + (recovered / 1000f).ToString("0.0") + " g, lost "
                + (lost / 1000f).ToString("0.0") + " g | lost per raid " + lostPerRaid.ToString("0.0") + " g = $" + (long)(lostPerRaid * price)
                + " | guard wages $" + guardCost + " / day | " + perRaid;
            Report.AppendLine(line);
            Debug.Log("[RaidReport] " + line);
            Assert.Greater(done, 0, "at least one raid ended");
        }

        private static void FillVault()
        {
            InventorySystem inventory = InventorySystem.Current;
            GameId vault = inventory.FindStorageFor(ResourceType.Gold);
            long have = inventory.Inventory.GetAmount(vault, ResourceType.Gold);
            long want = VaultGrams * 1000;
            if (have < want)
            {
                Assert.AreEqual(InventoryResult.Success,
                    inventory.Inventory.TryAdd(inventory.NewTransactionId(), vault, ResourceType.Gold, want - have, "dev.raid_report"));
            }
        }
    }
}
