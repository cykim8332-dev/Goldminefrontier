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
    /// STEP 103: the guard post window's Orders in the test mine — Move (the window closes, a tap guards cannot walk to says so, a good
    /// tap sends them there), Defend vault (they stand at the vault and catch a thief that comes for it), Focus (every guard goes after
    /// the thief nearest the vault, back to Auto when it is caught; refused without a thief), Retreat (back to the post, a thief in the
    /// zone is left alone) and the lit button of the command in force. Runs at 3x game speed.
    /// (전략 명령: 이동·창고 방어·집중 공격·후퇴, 명령 버튼 표시)
    /// </summary>
    public class GuardCommandSceneTests
    {
        private static readonly Vector3 EastEdge = new Vector3(28.5f, 0f, 0f);

        private GuardPostPanel _window;
        private GuardSpawner _spawner;
        private ThiefSpawner _thieves;
        private SelectionController _selection;
        private long _startMinute;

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
            _thieves = Object.FindAnyObjectByType<ThiefSpawner>();
            _selection = Object.FindAnyObjectByType<SelectionController>();
            Assert.IsNotNull(_window.MovePicker, "the Move command's ground tap is wired");
            Assert.AreEqual(5, _window.CommandButtons.Length, "Auto, Move, Defend vault, Focus, Retreat");
            _startMinute = GameTimeSystem.Current.Clock.TotalMinutes;
            GameTimeSystem.Current.Resume();
            GameTimeSystem.Current.SetSpeed(3f);
            yield return null;
        }

        [TearDown]
        public void TearDown()
        {
            GameTimeSystem.Current?.SetSpeed(1f);
            GameTimeSystem.Current?.Clock?.SetTime(_startMinute); // these runs are long at 3x: later tests expect day 1 still
            Object.FindAnyObjectByType<GuardMovePicker>()?.Cancel();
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

        private void Open()
        {
            _selection.SetSelection(_window.Post);
            _window.Refresh();
            Assert.IsTrue(_window.IsOpen);
        }

        private static GuardTactics Tactics => GuardSystem.Current.Tactics;

        private static GuardMode Mode(GameId id) => Tactics.ModeOf(id);

        private Vector3 Body(GameId id)
        {
            Assert.IsTrue(_spawner.TryGetGuard(id, out GuardView view));
            return view.transform.position;
        }

        private static Vector3 VaultEntrance()
        {
            Assert.Greater(RaidTarget.All.Count, 0, "a gold vault in the test mine");
            return RaidTarget.All[0].Entrance;
        }

        [UnityTest]
        public IEnumerator Move_ClosesTheWindow_RefusesAnUnreachableTap_SendsGuardsToAGoodOne()
        {
            GuardRecord a = Hire();
            GuardRecord b = Hire();
            Open();
            Assert.IsTrue(_window.OnCommandClicked(GuardCommandKind.MoveTo));
            Assert.IsTrue(_window.MovePicker.IsActive, "waits for the tap");
            Assert.IsNull(_selection.Current, "the window closed");
            Assert.IsTrue(_selection.IsPaused, "taps go to the ground, not to buildings");
            Assert.AreEqual(GuardFormat.MovePickText, _window.MovePicker.HintText.text);

            Assert.IsFalse(_window.MovePicker.TryPlace(new Vector3(45f, 0f, 45f)), "outside the mine walls");
            Assert.AreEqual(GuardFormat.CantGoText, _window.MovePicker.HintText.text);
            Assert.IsTrue(_window.MovePicker.IsActive, "still waiting");
            Assert.AreEqual(GuardCommandKind.Auto, Tactics.Command.Kind);

            Vector3 tap = _spawner.ZoneCenter + new Vector3(-18f, 0f, 14f); // outside the zone, open ground in front of the vault
            Assert.IsTrue(_window.MovePicker.TryPlace(tap), "guards can walk there");
            Assert.IsFalse(_window.MovePicker.IsActive);
            Assert.IsFalse(_selection.IsPaused);
            Assert.AreEqual(GuardCommandKind.MoveTo, Tactics.Command.Kind);
            Vector3 spot = Tactics.Command.Point;

            bool there = false;
            for (float t = 0f; t < 25f && !there; t += Time.unscaledDeltaTime)
            {
                yield return null;
                there = CombatPositions.FlatDistance(Body(a.Id), GuardTactics.StandPoint(spot, 0)) <= 2f
                        && CombatPositions.FlatDistance(Body(b.Id), GuardTactics.StandPoint(spot, 1)) <= 2f;
            }
            Assert.IsTrue(there, "both guards stand at the spot, side by side");
            Assert.AreEqual(GuardMode.Guarding, Mode(a.Id));
            Open();
            // STEP 123-B: the chosen order is the theme's yellow (Primary), the others grey
            Assert.AreEqual(ButtonRole.Primary, _window.CommandButtons[(int)GuardCommandKind.MoveTo].GetComponent<ThemedButton>().Role, "Move is lit");
            Assert.AreEqual(ButtonRole.Secondary, _window.CommandButtons[(int)GuardCommandKind.Auto].GetComponent<ThemedButton>().Role);
            StringAssert.Contains("Holding spot", _window.Rows[0].InfoText.text);
        }

        [UnityTest]
        public IEnumerator DefendVault_GuardsStandAtTheVault_AndCatchAThiefThatComesForIt()
        {
            GuardRecord a = Hire();
            GuardRecord b = Hire();
            Open();
            Assert.IsTrue(_window.OnCommandClicked(GuardCommandKind.DefendVault));
            Assert.AreEqual(GuardCommandKind.DefendVault, Tactics.Command.Kind);
            Vector3 vault = VaultEntrance();
            Assert.AreEqual(vault, Tactics.Command.Point);

            bool there = false;
            for (float t = 0f; t < 25f && !there; t += Time.unscaledDeltaTime)
            {
                yield return null;
                there = CombatPositions.FlatDistance(Body(a.Id), vault) <= 3f && CombatPositions.FlatDistance(Body(b.Id), vault) <= 3f;
            }
            Assert.IsTrue(there, "both guards at the vault");
            StringAssert.Contains("Vault guard", _window.Rows[0].InfoText.text);

            Assert.IsTrue(_thieves.TrySpawnAt(EastEdge, out ThiefView thief));
            GameId thiefId = thief.UnitId;
            bool fought = false;
            for (float t = 0f; t < 60f && CombatSystem.Current.Roster.Contains(thiefId); t += Time.unscaledDeltaTime)
            {
                yield return null;
                fought |= Mode(a.Id) == GuardMode.Fighting || Mode(b.Id) == GuardMode.Fighting;
            }
            Assert.IsTrue(fought, "the guards fought the thief at the vault");
            Assert.AreEqual(1, Object.FindAnyObjectByType<ThiefController>().Caught, "caught, not got away");
            yield return null;
            Assert.AreEqual(GuardCommandKind.DefendVault, Tactics.Command.Kind, "the command stays");
            Assert.That(Mode(a.Id) == GuardMode.Guarding || Mode(a.Id) == GuardMode.Retreating || Mode(a.Id) == GuardMode.Recovering,
                "back to holding the vault (or resting)");
        }

        [UnityTest]
        public IEnumerator Focus_RefusedWithoutAThief_EveryGuardGoesForTheThief_ThenAuto()
        {
            GuardRecord a = Hire();
            GuardRecord b = Hire();
            Open();
            Assert.IsFalse(_window.OnCommandClicked(GuardCommandKind.Focus));
            Assert.AreEqual(GuardFormat.NoThiefText, _window.CommandHint.text);
            Assert.AreEqual(GuardCommandKind.Auto, Tactics.Command.Kind);

            Assert.IsTrue(_thieves.TrySpawnAt(EastEdge, out ThiefView thief)); // outside the zone: on their own they would not go
            GameId thiefId = thief.UnitId;
            yield return null;
            Assert.IsTrue(_window.OnCommandClicked(GuardCommandKind.Focus));
            Assert.AreEqual("", _window.CommandHint.text);
            Assert.AreEqual(thiefId, Tactics.Command.Target);

            bool bothAfterIt = false;
            for (float t = 0f; t < 60f && CombatSystem.Current.Roster.Contains(thiefId); t += Time.unscaledDeltaTime)
            {
                yield return null;
                bothAfterIt |= Tactics.TargetOf(a.Id) == thiefId && Tactics.TargetOf(b.Id) == thiefId;
            }
            Assert.IsTrue(bothAfterIt, "both guards went for the same thief");
            Assert.AreEqual(1, Object.FindAnyObjectByType<ThiefController>().Caught, "caught");
            yield return null;
            Assert.AreEqual(GuardCommandKind.Auto, Tactics.Command.Kind, "back to Auto by itself");
        }

        [UnityTest]
        public IEnumerator Retreat_GuardsGoBackToThePost_AndLeaveAThiefInTheZoneAlone()
        {
            GuardRecord a = Hire();
            yield return null;
            Open();
            Assert.IsTrue(_window.OnCommandClicked(GuardCommandKind.Retreat));
            Assert.AreEqual(ButtonRole.Primary, _window.CommandButtons[(int)GuardCommandKind.Retreat].GetComponent<ThemedButton>().Role);
            Assert.IsTrue(_thieves.TrySpawnAt(_spawner.ZoneCenter + new Vector3(0f, 0f, _spawner.ZoneRadius - 1f), out ThiefView thief));
            for (float t = 0f; t < 6f; t += Time.unscaledDeltaTime)
            {
                yield return null;
                Assert.AreNotEqual(GuardMode.Chasing, Mode(a.Id), "a withdrawn guard does not chase");
            }
            Assert.AreEqual(GuardMode.Withdrawn, Mode(a.Id));
            Assert.LessOrEqual(CombatPositions.FlatDistance(Body(a.Id), _spawner.PlacePosition(0)), 2f, "at its place at the post");

            Assert.IsTrue(_window.OnCommandClicked(GuardCommandKind.Auto), "Auto cancels");
            Assert.AreEqual(GuardCommandKind.Auto, Tactics.Command.Kind);
            _thieves.Clear(); // the first thief may have stolen and got away by now (3x speed): a fresh one in the zone
            yield return null;
            Assert.IsTrue(_thieves.TrySpawnAt(_spawner.ZoneCenter + new Vector3(0f, 0f, _spawner.ZoneRadius - 1f), out _));
            bool chased = false;
            for (float t = 0f; t < 6f && !chased; t += Time.unscaledDeltaTime)
            {
                yield return null;
                chased = Mode(a.Id) == GuardMode.Chasing || Mode(a.Id) == GuardMode.Fighting;
            }
            Assert.IsTrue(chased, "on its own again it goes for the thief in the zone");
        }
    }
}
