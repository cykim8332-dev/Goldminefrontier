using System.Collections;
using GoldMineFrontier.Combat;
using GoldMineFrontier.Core;
using GoldMineFrontier.Economy;
using GoldMineFrontier.UI;
using GoldMineFrontier.Workers;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace GoldMineFrontier.Tests.PlayMode
{
    /// <summary>
    /// STEP 100: the guard post window in the test mine — tapping the post opens it (not the building window) with the zone drawn,
    /// hiring pays $800 (STEP 133) and a navy guard appears in front of the post inside the zone, firing asks once more and takes it away,
    /// the fifth hire is locked, and the gold vault lies inside the 15 m zone.
    /// (경비 초소 창: 고용 → 경비원 등장, 해고 → 사라짐, 4명 제한, 금 창고가 경비 구역 안)
    /// </summary>
    public class GuardPostSceneTests
    {
        private GuardPostPanel _window;
        private GuardSpawner _spawner;
        private SelectionController _selection;

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            yield return SceneManager.LoadSceneAsync("TestMine", LoadSceneMode.Single);
            yield return null;
            Assert.IsNotNull(GuardSystem.Current, "Guards started");
            GuardSystem.Current.ResetToNewGame(); // the systems outlive scene loads; start every test from a new game
            CombatSystem.Current.ResetToNewGame();
            EconomySystem.Current.Wallet.ResetToNewGame();
            _window = Object.FindAnyObjectByType<GuardPostPanel>();
            _spawner = Object.FindAnyObjectByType<GuardSpawner>();
            _selection = Object.FindAnyObjectByType<SelectionController>();
            Assert.IsNotNull(_window, "guard post window");
            Assert.IsNotNull(_spawner, "guard spawner");
            yield return null;
        }

        [TearDown]
        public void TearDown()
        {
            Object.FindAnyObjectByType<SelectionController>()?.SetSelection(null);
            GuardSystem.Current?.ResetToNewGame();
            CombatSystem.Current?.ResetToNewGame();
            EconomySystem.Current?.Wallet?.ResetToNewGame();
        }

        private void Open()
        {
            _selection.SetSelection(_window.Post);
            _window.Refresh();
            Object.FindAnyObjectByType<BuildingInfoPanel>().Refresh();
        }

        [UnityTest]
        public IEnumerator TapThePost_HireAGuard_ItStandsInFrontOfThePost_ThenFireIt()
        {
            Wallet wallet = EconomySystem.Current.Wallet;
            long money = wallet.Balance;
            Open();
            Assert.IsTrue(_window.IsOpen, "the guard post opens its window");
            Assert.IsFalse(Object.FindAnyObjectByType<BuildingInfoPanel>().IsOpen, "not the locked building window");
            Assert.IsTrue(_spawner.IsZoneShown, "the zone is drawn while the window is open");
            Assert.AreEqual("Guards 0 / 4", _window.CountText.text);
            Assert.AreEqual("15 m around the post", _window.ZoneText.text);
            Assert.AreEqual("$180 / day each", _window.WageText.text);
            Assert.AreEqual("Hire guard $800", _window.HireText.text);
            Assert.IsTrue(_window.HireButton.interactable);
            Assert.IsFalse(_window.Rows[0].gameObject.activeSelf);

            _window.OnHireClicked();
            Assert.AreEqual(GuardResult.Success, _window.LastResult);
            Assert.AreEqual(money - 800, wallet.Balance, "$800 once");
            Assert.AreEqual("Guards 1 / 4", _window.CountText.text);
            GuardRecord guard = GuardSystem.Current.Hiring.Guards[0];
            Assert.IsTrue(_window.Rows[0].gameObject.activeSelf);
            Assert.AreEqual(guard.Name, _window.Rows[0].NameText.text);
            Assert.AreEqual("100/100 · Patrolling", _window.Rows[0].InfoText.text);
            yield return null;
            Assert.AreEqual(1, _spawner.Count, "one guard in the mine");
            Assert.IsTrue(_spawner.TryGetGuard(guard.Id, out GuardView body));
            Assert.AreEqual(EntityKind.Guard, body.Selectable.Kind);
            Assert.IsTrue(_spawner.IsInZone(body.transform.position), "it stands inside the zone");
            float toPost = Vector3.Distance(body.transform.position, _spawner.ZoneCenter);
            Assert.Less(toPost, 9f, "in the line next to the post");

            _window.OnFireClicked(0);
            Assert.AreEqual(guard.Id, _window.AskingAbout, "asks once more");
            Assert.AreEqual("Fire " + guard.Name + "?", _window.ConfirmText.text);
            Assert.AreEqual(1, GuardSystem.Current.Hiring.Count, "not fired yet");
            _window.OnKeepClicked();
            Assert.AreEqual(GameId.None, _window.AskingAbout);
            Assert.AreEqual(1, GuardSystem.Current.Hiring.Count, "Keep keeps the guard");
            _window.OnFireClicked(0);
            _window.OnConfirmClicked();
            Assert.AreEqual(0, GuardSystem.Current.Hiring.Count);
            Assert.AreEqual(money - 800, wallet.Balance, "firing is free");
            Assert.AreEqual("Guards 0 / 4", _window.CountText.text);
            Assert.IsFalse(CombatSystem.Current.Roster.Contains(guard.Id));
            yield return null;
            Assert.AreEqual(0, _spawner.Count, "the guard is gone");

            _selection.SetSelection(null);
            _window.Refresh();
            Assert.IsFalse(_window.IsOpen);
            Assert.IsFalse(_spawner.IsZoneShown, "the zone is hidden again");
        }

        [UnityTest]
        public IEnumerator FourGuards_StandApart_AndTheFifthIsLocked()
        {
            long money = EconomySystem.Current.Wallet.Balance;
            Open();
            for (int i = 0; i < 4; i++)
            {
                _window.OnHireClicked();
                Assert.AreEqual(GuardResult.Success, _window.LastResult);
            }
            Assert.AreEqual("Guards 4 / 4", _window.CountText.text);
            Assert.AreEqual("All 4 places taken", _window.HireText.text);
            Assert.IsFalse(_window.HireButton.interactable);
            _window.OnHireClicked();
            Assert.AreEqual(GuardResult.Full, _window.LastResult);
            Assert.AreEqual(money - 3200, EconomySystem.Current.Wallet.Balance, "4 x $800, the fifth paid nothing");
            yield return null;
            Assert.AreEqual(4, _spawner.Count);
            var bodies = new System.Collections.Generic.List<Vector3>();
            foreach (GuardRecord g in GuardSystem.Current.Hiring.Guards)
            {
                Assert.IsTrue(_spawner.TryGetGuard(g.Id, out GuardView body));
                foreach (Vector3 other in bodies)
                {
                    Assert.Greater(Vector3.Distance(other, body.transform.position), 0.8f, "guards stand apart");
                }
                bodies.Add(body.transform.position);
            }
        }

        [Test]
        public void TheGoldVault_IsInsideTheGuardZone()
        {
            GoldVaultPanel vault = Object.FindAnyObjectByType<GoldVaultPanel>();
            Assert.AreEqual(15f, _spawner.ZoneRadius, 1e-4f);
            Assert.IsTrue(_spawner.IsInZone(vault.Vault.transform.position), "the zone covers the gold vault");
            Assert.IsFalse(_spawner.IsInZone(_spawner.ZoneCenter + new Vector3(16f, 0f, 0f)), "16 m away is outside");
        }
    }
}
