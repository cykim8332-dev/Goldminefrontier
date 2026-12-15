using System.Collections.Generic;
using GoldMineFrontier.Combat;
using GoldMineFrontier.Core;
using GoldMineFrontier.UI;
using GoldMineFrontier.Workers;
using NUnit.Framework;
using UnityEngine;

namespace GoldMineFrontier.Tests.EditMode
{
    /// <summary>
    /// STEP 103: the player's strategy commands for all guards (developer decisions) — Move / Defend vault hold a spot and fight thieves
    /// near it, Focus sends every guard after one thief and ends by itself when it is gone, Retreat pulls them back to the post (only
    /// hitting back), Auto cancels; the low-health retreat, down and unpaid still come first.
    /// (전략 명령: 이동·창고 방어·집중 공격·후퇴·자동, 체력 낮음 우선, 명령 취소)
    /// </summary>
    public class GuardCommandTests
    {
        private static readonly Vector3 Post = Vector3.zero;
        private const float Zone = 15f;
        private static readonly Vector3 Home1 = new Vector3(-5f, 0f, 0f);
        private static readonly Vector3 Spot = new Vector3(30f, 0f, 0f); // far outside the zone

        private GuardTactics _tactics;
        private readonly List<GuardOrder> _orders = new List<GuardOrder>();
        private readonly List<GuardSense> _guards = new List<GuardSense>();
        private readonly List<ThreatSense> _threats = new List<ThreatSense>();

        private static readonly GameId G1 = new GameId(EntityKind.Guard, 1);
        private static readonly GameId G2 = new GameId(EntityKind.Guard, 2);
        private static readonly GameId T1 = new GameId(EntityKind.Thief, 11);
        private static readonly GameId T2 = new GameId(EntityKind.Thief, 12);

        [SetUp]
        public void SetUp()
        {
            _tactics = new GuardTactics(GuardBehaviour.Default, new GameRandom(12345));
            _tactics.SetZone(Post, Zone);
            _orders.Clear();
            _guards.Clear();
            _threats.Clear();
        }

        private static GuardSense Guard(GameId id, Vector3 at, int health = 100)
        {
            return new GuardSense
            {
                Id = id, Position = at, Home = Home1, Health = health, AttackRange = 1.5f, LastHitBy = GameId.None, LastHitTime = -1d,
            };
        }

        private void Think(double now = 0d, long minute = 600) => _tactics.Think(now, minute, _guards, _threats, _orders);

        [Test]
        public void Commands_StartAtAuto_FocusNeedsAThief_NewGameCancels()
        {
            Assert.AreEqual(GuardCommandKind.Auto, _tactics.Command.Kind);
            Assert.IsFalse(_tactics.SetCommand(GuardCommand.Focus(GameId.None)), "Focus without a thief is refused");
            Assert.AreEqual(GuardCommandKind.Auto, _tactics.Command.Kind);
            Assert.IsTrue(_tactics.SetCommand(GuardCommand.Retreat));
            _tactics.ResetToNewGame();
            Assert.AreEqual(GuardCommandKind.Auto, _tactics.Command.Kind);
        }

        [Test]
        public void MoveTo_GuardsWalkToTheSpotSideBySide_ThenStand()
        {
            _guards.Add(Guard(G1, Home1));
            _guards.Add(Guard(G2, Home1));
            _tactics.SetCommand(GuardCommand.MoveTo(Spot));
            Think();
            Assert.AreEqual(GuardOrderKind.MoveTo, _orders[0].Kind);
            Assert.AreEqual(Spot, _orders[0].Point, "the first guard stands on the spot");
            Assert.AreEqual(Spot + new Vector3(-GuardTactics.StandSpacing, 0f, 0f), _orders[1].Point, "the second beside it");
            Assert.AreEqual(GuardMode.Guarding, _tactics.ModeOf(G1));

            _guards[0] = Guard(G1, Spot + new Vector3(0.5f, 0f, 0f));
            Think();
            Assert.AreEqual(GuardOrderKind.Hold, _orders[0].Kind, "there: stands");
            Assert.AreEqual(GuardMode.Guarding, _tactics.ModeOf(G1));
            Assert.AreEqual("100/100 · Holding spot", GuardFormat.RowInfo(100, 100, GuardMode.Guarding, false, GuardCommandKind.MoveTo));
            Assert.AreEqual("100/100 · Vault guard", GuardFormat.RowInfo(100, 100, GuardMode.Guarding, false, GuardCommandKind.DefendVault));
        }

        [Test]
        public void HeldSpot_ThiefNearItIsFought_LetGoBeyondTheMargin_ThenBackToTheSpot()
        {
            _guards.Add(Guard(G1, Spot));
            _tactics.SetCommand(GuardCommand.DefendVault(Spot));
            _threats.Add(new ThreatSense(T1, Spot + new Vector3(0f, 0f, 9f)));
            Think();
            Assert.AreEqual(GuardMode.Chasing, _tactics.ModeOf(G1), "a thief within 10 m of the held spot is chased (even outside the zone)");
            Assert.AreEqual(T1, _orders[0].Target);

            _guards[0] = Guard(G1, Spot + new Vector3(0f, 0f, 8f));
            Think();
            Assert.AreEqual(GuardOrderKind.Attack, _orders[0].Kind);

            _guards[0] = Guard(G1, Spot + new Vector3(0f, 0f, 14f));
            _threats[0] = new ThreatSense(T1, Spot + new Vector3(0f, 0f, 15.5f));
            Think();
            Assert.AreEqual(GuardMode.Guarding, _tactics.ModeOf(G1), "let go 15 m from the spot");
            Assert.AreEqual(GuardOrderKind.MoveTo, _orders[0].Kind);
            Assert.AreEqual(Spot, _orders[0].Point, "walks back to the held spot");
        }

        [Test]
        public void HeldSpot_ThiefFarFromItIsLeftAlone_EvenInsideTheZone()
        {
            _guards.Add(Guard(G1, Spot));
            _tactics.SetCommand(GuardCommand.MoveTo(Spot));
            _threats.Add(new ThreatSense(T1, new Vector3(2f, 0f, 0f))); // in the zone, 28 m from the spot
            Think();
            Assert.AreEqual(GuardMode.Guarding, _tactics.ModeOf(G1));
            Assert.AreEqual(GameId.None, _tactics.TargetOf(G1));
        }

        [Test]
        public void Focus_EveryGuardGoesForThatThiefAnywhere_ThenAutoWhenItIsGone()
        {
            _guards.Add(Guard(G1, Home1));
            _guards.Add(Guard(G2, new Vector3(5f, 0f, 0f)));
            _threats.Add(new ThreatSense(T2, new Vector3(0f, 0f, 3f)));  // close to both
            _threats.Add(new ThreatSense(T1, new Vector3(40f, 0f, 0f))); // far outside the zone
            Assert.IsTrue(_tactics.SetCommand(GuardCommand.Focus(T1)));
            Think();
            Assert.AreEqual(T1, _orders[0].Target);
            Assert.AreEqual(T1, _orders[1].Target);
            Assert.AreEqual(GuardMode.Chasing, _tactics.ModeOf(G1));
            Assert.AreEqual(GuardMode.Chasing, _tactics.ModeOf(G2));

            _guards[1] = Guard(G2, new Vector3(39f, 0f, 0f));
            Think();
            Assert.AreEqual(GuardOrderKind.Attack, _orders[1].Kind);
            Assert.AreEqual(T1, _orders[1].Target);

            _threats.RemoveAt(1); // caught or got away
            Think();
            Assert.AreEqual(GuardCommandKind.Auto, _tactics.Command.Kind, "back to Auto by itself");
            Assert.AreNotEqual(T1, _orders[0].Target);
        }

        [Test]
        public void Retreat_GuardsWalkBackAndStand_IgnoringThieves_OnlyHittingBack()
        {
            _guards.Add(Guard(G1, new Vector3(5f, 0f, 0f)));
            _threats.Add(new ThreatSense(T1, new Vector3(6f, 0f, 0f)));
            _tactics.SetCommand(GuardCommand.Retreat);
            Think(10d);
            Assert.AreEqual(GuardMode.Withdrawn, _tactics.ModeOf(G1));
            Assert.AreEqual(GuardOrderKind.MoveTo, _orders[0].Kind);
            Assert.AreEqual(Home1, _orders[0].Point, "back to its place at the post");

            GuardSense hit = Guard(G1, new Vector3(5f, 0f, 0f));
            hit.LastHitBy = T1;
            hit.LastHitTime = 10d;
            _guards[0] = hit;
            Think(10.5d);
            Assert.AreEqual(GuardOrderKind.Attack, _orders[0].Kind, "hits back");
            Assert.AreEqual(T1, _orders[0].Target);
            Think(13d);
            Assert.AreEqual(GuardMode.Withdrawn, _tactics.ModeOf(G1), "then goes on walking back");

            _guards[0] = Guard(G1, Home1 + new Vector3(0.5f, 0f, 0f));
            Think(14d);
            Assert.AreEqual(GuardOrderKind.Hold, _orders[0].Kind, "stands at the post");
        }

        [Test]
        public void LowHealth_RetreatsEvenUnderACommand_ThenBackToTheCommand()
        {
            _guards.Add(Guard(G1, Spot));
            _tactics.SetCommand(GuardCommand.DefendVault(Spot));
            Think();
            _guards[0] = Guard(G1, Spot, 30);
            Think(1d);
            Assert.AreEqual(GuardMode.Retreating, _tactics.ModeOf(G1));
            Assert.AreEqual(Home1, _orders[0].Point);
            _guards[0] = Guard(G1, Home1, 30);
            Think(2d);
            Assert.AreEqual(GuardMode.Recovering, _tactics.ModeOf(G1));
            _tactics.SetCommand(GuardCommand.MoveTo(Spot));
            Assert.AreEqual(GuardMode.Recovering, _tactics.ModeOf(G1), "a new command does not stop the rest");
            _guards[0] = Guard(G1, Home1, 70);
            Think(3d);
            Assert.AreEqual(GuardMode.Guarding, _tactics.ModeOf(G1), "rested: follows the command again");
            Assert.AreEqual(Spot, _orders[0].Point);
        }

        [Test]
        public void Auto_CancelsTheCommand_BackOnPatrolInTheZone()
        {
            _guards.Add(Guard(G1, Spot));
            _tactics.SetCommand(GuardCommand.MoveTo(Spot));
            Think();
            _tactics.SetCommand(GuardCommand.Auto);
            Think();
            Assert.AreEqual(GuardMode.Patrolling, _tactics.ModeOf(G1));
            Assert.AreEqual(GuardOrderKind.MoveTo, _orders[0].Kind);
            Assert.LessOrEqual(CombatPositions.FlatDistance(_orders[0].Point, Post), Zone, "a patrol spot in the zone again");
        }

        [Test]
        public void FailedWalkUnderACommand_StandsAMoment_ThenTriesAgain()
        {
            _guards.Add(Guard(G1, Home1));
            _tactics.SetCommand(GuardCommand.MoveTo(Spot));
            Think(0d);
            _tactics.ReportMoveFailed(G1, 0d);
            Think(1d);
            Assert.AreEqual(GuardOrderKind.Hold, _orders[0].Kind);
            Think(GuardTactics.CommandRetrySeconds + 0.1d);
            Assert.AreEqual(GuardOrderKind.MoveTo, _orders[0].Kind);
            Assert.AreEqual(Spot, _orders[0].Point);
        }

        [Test]
        public void DownAndUnpaidGuards_DoNotFollowCommands()
        {
            GuardSense down = Guard(G1, Home1, 0);
            down.IsDown = true;
            GuardSense unpaid = Guard(G2, Home1);
            unpaid.IsUnpaid = true;
            _guards.Add(down);
            _guards.Add(unpaid);
            _tactics.SetCommand(GuardCommand.MoveTo(Spot));
            Think();
            Assert.AreEqual(GuardOrderKind.LieDown, _orders[0].Kind);
            Assert.AreEqual(GuardOrderKind.Hold, _orders[1].Kind);
            Assert.AreEqual(GuardMode.Unpaid, _tactics.ModeOf(G2));
        }
    }
}
