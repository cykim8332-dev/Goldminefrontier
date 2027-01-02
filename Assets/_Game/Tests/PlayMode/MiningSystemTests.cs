using System.Collections;
using GoldMineFrontier.Core;
using GoldMineFrontier.Mining;
using NUnit.Framework;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GoldMineFrontier.Tests.PlayMode
{
    /// <summary>
    /// STEP 046: the mining system in the real scene — under GameBootstrap with the domains, creates test veins A and B
    /// with their own OreVein ids from the game's id generator, and announces vein changes on the game's EventBus.
    /// (채굴 시스템: 장면의 GameBootstrap 아래, 시험 광맥 A·B 상태와 고유 ID, 게임 버스 알림)
    /// </summary>
    public class MiningSystemTests
    {
        private MiningSystem _system;
        private int _veinEvents;
        private VeinChangedEvent _lastEvent;

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            yield return SceneManager.LoadSceneAsync("TestMine", LoadSceneMode.Single);
            yield return null;
            _system = MiningSystem.Current;
            Assert.IsNotNull(_system, "Mining started");
            _system.Veins.ResetToNewGame(); // the system outlives scene loads; start every test from a new game
            _veinEvents = 0;
            GameBootstrap.Instance.Events.Subscribe<VeinChangedEvent>(OnVein);
        }

        [TearDown]
        public void TearDown()
        {
            if (GameBootstrap.Instance != null)
            {
                GameBootstrap.Instance.Events.Unsubscribe<VeinChangedEvent>(OnVein);
            }
            if (MiningSystem.Current != null)
            {
                MiningSystem.Current.Veins.ResetToNewGame();
            }
        }

        private void OnVein(VeinChangedEvent e)
        {
            _veinEvents++;
            _lastEvent = e;
        }

        [Test]
        public void MiningSystem_IsSetUp_WithTwoTestVeins()
        {
            Assert.AreSame(GameBootstrap.Instance.transform, _system.transform.parent, "child of GameBootstrap");
            Assert.AreEqual(SystemInitOrder.Domains, _system.InitOrder, "starts with the domains, after the economy");

            OreVeins veins = _system.Veins;
            Assert.AreEqual(2, veins.Count);
            Assert.IsTrue(veins.TryGet(veins.VeinIds[0], out OreVeinState a));
            Assert.IsTrue(veins.TryGet(veins.VeinIds[1], out OreVeinState b));
            Assert.AreEqual(EntityKind.OreVein, a.Id.Kind);
            Assert.AreNotEqual(a.Id, b.Id, "each vein has its own id");
            Assert.AreEqual("vein.test_a", a.DefinitionId);
            Assert.AreEqual("vein.test_b", b.DefinitionId);
            Assert.AreEqual(3_200_000, a.RemainingKilograms, "3,200 t (STEP 133)");
            Assert.AreEqual(2_000_000, b.RemainingKilograms, "2,000 t (STEP 133)");
            Assert.IsTrue(a.CanMine);
            Assert.IsTrue(b.CanMine);

            Assert.IsNotNull(_system.Rules, "mining rules card connected (STEP 049)");
            Assert.AreEqual("mining.default", _system.Rules.DefinitionId);
            Assert.IsTrue(_system.Rates.IsValid);
            Assert.AreEqual(500, _system.Rates.BaseKilogramsPerWorkerHour);
            Assert.AreEqual(1_300, MiningCalculator.KilogramsFromVein(_system.Rates, a, 3, 60), "vein A, 3 workers, 1 game hour");
        }

        [Test]
        public void NewVeinIds_ComeFromTheGameIdGenerator()
        {
            GameId first = _system.Veins.VeinIds[0];
            _system.Veins.ResetToNewGame();
            GameId again = _system.Veins.VeinIds[0];
            Assert.Greater(again.Value, first.Value, "ids are never reused");
            Assert.AreEqual(again.Value + 1, _system.Veins.VeinIds[1].Value);
        }

        [Test]
        public void VeinChanges_AreAnnouncedOnTheGameBus()
        {
            GameId a = _system.Veins.VeinIds[0];
            GameId b = _system.Veins.VeinIds[1];
            Assert.AreEqual(VeinResult.Success, _system.Veins.TryTakeOre(a, 2_000, out long taken));
            Assert.AreEqual(2_000, taken);
            Assert.AreEqual(1, _veinEvents);
            Assert.AreEqual(a, _lastEvent.VeinId);
            Assert.AreEqual(3_198_000, _lastEvent.RemainingKilograms);

            Assert.AreEqual(VeinResult.Success, _system.Veins.TrySetStopped(b, true));
            Assert.AreEqual(VeinChange.Stopped, _lastEvent.Change);
            Assert.AreEqual(VeinResult.Stopped, _system.Veins.TryTakeOre(b, 100, out _));
            Assert.IsTrue(_system.Veins.TryGet(b, out OreVeinState vein));
            Assert.AreEqual(2_000_000, vein.RemainingKilograms, "stopped vein unchanged");
        }
    }
}
