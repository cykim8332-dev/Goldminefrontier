using System.Collections;
using GoldMineFrontier.Combat;
using GoldMineFrontier.Core;
using GoldMineFrontier.Economy;
using GoldMineFrontier.Raid;
using GoldMineFrontier.UI;
using GoldMineFrontier.Workers;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GoldMineFrontier.Tests.PlayMode
{
    /// <summary>
    /// STEP 101: guards in the test mine — a hired guard walks around inside the zone, chases and catches a thief in the zone (STEP 102:
    /// a real thief; the window's Dev button sends one in from the map edge), leaves a thief far outside the zone alone, walks back to
    /// the post at low health and rests there to 70, and stands still while unpaid. Runs at 3x game speed.
    /// (경비원 행동: 순찰, 도둑 추적·제압, 먼 도둑 무시, 후퇴·회복, 미지급 정지)
    /// </summary>
    public class GuardBehaviourSceneTests
    {
        private GuardPostPanel _window;
        private GuardSpawner _spawner;
        private GuardBehaviourController _controller;
        private ThiefSpawner _thieves;
        private SelectionController _selection;

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            yield return SceneManager.LoadSceneAsync("TestMine", LoadSceneMode.Single);
            yield return null;
            GuardSystem.Current.ResetToNewGame();
            CombatSystem.Current.ResetToNewGame();
            EconomySystem.Current.Wallet.ResetToNewGame();
            // STEP 104: a thief at an empty vault runs at once — gold in the vault keeps it there the steal time, as these tests expect
            InventorySystem inventory = InventorySystem.Current;
            inventory.Inventory.ResetToNewGame();
            Assert.AreEqual(InventoryResult.Success, inventory.Inventory.TryAdd(inventory.NewTransactionId(),
                inventory.FindStorageFor(ResourceType.Gold), ResourceType.Gold, 1_000_000, "test"));
            _window = Object.FindAnyObjectByType<GuardPostPanel>();
            _spawner = Object.FindAnyObjectByType<GuardSpawner>();
            _controller = Object.FindAnyObjectByType<GuardBehaviourController>();
            _thieves = Object.FindAnyObjectByType<ThiefSpawner>();
            _selection = Object.FindAnyObjectByType<SelectionController>();
            Assert.IsNotNull(_controller, "guard behaviour in the scene");
            Assert.IsNotNull(_thieves, "thief spawner in the scene");
            Assert.AreSame(_thieves, _window.ThiefSpawner, "the Dev button sends thieves");
            GameTimeSystem.Current.Resume();
            GameTimeSystem.Current.SetSpeed(3f);
            yield return null;
        }

        [TearDown]
        public void TearDown()
        {
            GameTimeSystem.Current?.SetSpeed(1f);
            Object.FindAnyObjectByType<SelectionController>()?.SetSelection(null);
            Object.FindAnyObjectByType<ThiefSpawner>()?.Clear();
            GuardSystem.Current?.ResetToNewGame();
            CombatSystem.Current?.ResetToNewGame();
            EconomySystem.Current?.Wallet?.ResetToNewGame();
            InventorySystem.Current?.Inventory?.ResetToNewGame();
        }

        private GuardRecord Hire()
        {
            Assert.AreEqual(GuardResult.Success, GuardSystem.Current.Hiring.TryHire(out GuardRecord guard));
            return guard;
        }

        private static CombatUnit Unit(GameId id)
        {
            Assert.IsTrue(CombatSystem.Current.Roster.TryGet(id, out CombatUnit unit));
            return unit;
        }

        private static GuardMode Mode(GameId id) => GuardSystem.Current.Tactics.ModeOf(id);

        [UnityTest]
        public IEnumerator HiredGuard_PatrolsInsideTheZone()
        {
            GuardRecord guard = Hire();
            yield return null;
            Assert.IsTrue(_spawner.TryGetGuard(guard.Id, out GuardView body));
            Vector3 start = body.transform.position;
            float moved = 0f;
            for (float t = 0f; t < 8f; t += Time.unscaledDeltaTime)
            {
                yield return null;
                Assert.AreEqual(GuardMode.Patrolling, Mode(guard.Id));
                Assert.LessOrEqual(CombatPositions.FlatDistance(body.transform.position, _spawner.ZoneCenter), _spawner.ZoneRadius + 2f,
                    "stays in the zone (a path may bend around a building)");
                moved = Mathf.Max(moved, CombatPositions.FlatDistance(body.transform.position, start));
            }
            Assert.Greater(moved, 2f, "walked to a patrol spot");
        }

        [UnityTest]
        public IEnumerator ThiefInTheZone_IsChasedAttackedAndCaught_ThenDisappears()
        {
            GuardRecord guard = Hire();
            yield return null;
            // STEP 102: a real thief, put at the north edge of the guard zone; it walks to the gold vault inside the zone
            Assert.IsTrue(_thieves.TrySpawnAt(_spawner.ZoneCenter + new Vector3(0f, 0f, _spawner.ZoneRadius - 1f), out ThiefView thief));
            GameId thiefId = thief.UnitId;

            bool chased = false;
            bool fought = false;
            bool lay = false;
            for (float t = 0f; t < 40f && CombatSystem.Current.Roster.Contains(thiefId); t += Time.unscaledDeltaTime)
            {
                yield return null;
                chased |= Mode(guard.Id) == GuardMode.Chasing;
                fought |= Mode(guard.Id) == GuardMode.Fighting;
                lay |= thief != null && thief.IsLyingDown;
            }
            Assert.IsTrue(chased, "chased");
            Assert.IsTrue(fought, "fought");
            Assert.IsTrue(lay, "the caught thief lay down");
            Assert.IsFalse(CombatSystem.Current.Roster.Contains(thiefId), "and disappeared");
            Assert.GreaterOrEqual(_controller.AttacksLanded, 6, "60 health / 10 a hit");
            Assert.Greater(Unit(guard.Id).Health, 50, "the thief only hits back a few times (6 each)");
            yield return null;
            Assert.AreNotEqual(GuardMode.Fighting, Mode(guard.Id));
            Assert.AreNotEqual(GuardMode.Chasing, Mode(guard.Id));
        }

        [UnityTest]
        public IEnumerator DevButton_SendsAThiefInFromTheMapEdge_InDevelopmentBuilds()
        {
            _selection.SetSelection(_window.Post);
            _window.Refresh();
            Assert.IsTrue(_window.IsOpen);
            Assert.AreEqual(Debug.isDebugBuild, _window.DevThiefButton.gameObject.activeSelf, "Dev only in development builds");
            Assert.IsTrue(_window.OnDevThiefClicked(), "a thief comes in");
            Assert.AreEqual(1, _thieves.Count);
            Vector3 at = _thieves.Thieves[0].transform.position;
            float toEdge = Mathf.Min(Mathf.Min(at.x - _thieves.EdgeMin.x, _thieves.EdgeMax.x - at.x),
                Mathf.Min(at.z - _thieves.EdgeMin.y, _thieves.EdgeMax.y - at.z));
            Assert.Less(toEdge, 1.1f, "on the map edge, inside the walls");
            yield return null;
        }

        [UnityTest]
        public IEnumerator ThiefFarOutsideTheZone_IsLeftAlone()
        {
            GuardRecord guard = Hire();
            Assert.IsTrue(CombatSystem.Current.Roster.TryAdd(CombatSystem.Current.Thief, out CombatUnit thief));
            var body = new GameObject("FarThief");
            try
            {
                body.transform.position = _spawner.ZoneCenter + new Vector3(0f, 0f, 30f);
                CombatSystem.Current.Positions.Register(thief.Id, body.transform);
                for (float t = 0f; t < 3f; t += Time.unscaledDeltaTime)
                {
                    yield return null;
                    Assert.AreEqual(GuardMode.Patrolling, Mode(guard.Id), "30 m from the post: not chased");
                }
            }
            finally
            {
                Object.Destroy(body);
            }
        }

        [UnityTest]
        public IEnumerator LowHealth_WalksBackToThePost_RestsTo70_ThenPatrols()
        {
            GuardRecord guard = Hire();
            yield return null;
            Assert.IsTrue(_spawner.TryGetGuard(guard.Id, out GuardView body));
            for (float t = 0f; t < 3f; t += Time.unscaledDeltaTime)
            {
                yield return null; // walk away from the post first
            }
            Unit(guard.Id).SetHealth(25);
            yield return null;
            Assert.AreEqual(GuardMode.Retreating, Mode(guard.Id));
            Assert.AreEqual(CombatState.Retreating, Unit(guard.Id).State);
            bool rested = false;
            for (float t = 0f; t < 15f && !rested; t += Time.unscaledDeltaTime)
            {
                yield return null;
                rested = Mode(guard.Id) == GuardMode.Recovering;
            }
            Assert.IsTrue(rested, "reached its place at the post");
            Assert.LessOrEqual(CombatPositions.FlatDistance(body.transform.position, _spawner.PlacePosition(guard.Place)), 1.6f);
            int before = Unit(guard.Id).Health;
            bool back = false;
            for (float t = 0f; t < 30f && !back; t += Time.unscaledDeltaTime)
            {
                yield return null;
                back = Mode(guard.Id) == GuardMode.Patrolling;
            }
            Assert.Greater(Unit(guard.Id).Health, before, "healed while resting");
            Assert.IsTrue(back, "patrols again");
            Assert.AreEqual(70, Unit(guard.Id).Health, "rested up to 70");
        }

        [UnityTest]
        public IEnumerator Unpaid_StandsStill()
        {
            GuardRecord guard = Hire();
            yield return null;
            Wallet wallet = EconomySystem.Current.Wallet;
            Assert.AreEqual(MoneyResult.Success, wallet.TrySpend(EconomySystem.Current.NewTransactionId(), wallet.Balance, "test.empty"));
            GuardPayroll payroll = GuardSystem.Current.Payroll;
            Assert.IsTrue(payroll.OnDayStarted(payroll.PaidThroughDay + 2));
            Assert.IsTrue(payroll.IsUnpaid(guard.Id));
            yield return null;
            yield return null;
            Assert.IsTrue(_spawner.TryGetGuard(guard.Id, out GuardView body));
            Vector3 at = body.transform.position;
            for (float t = 0f; t < 3f; t += Time.unscaledDeltaTime)
            {
                yield return null;
                Assert.AreEqual(GuardMode.Unpaid, Mode(guard.Id));
            }
            Assert.Less(CombatPositions.FlatDistance(body.transform.position, at), 0.3f, "stood still");
        }
    }
}
