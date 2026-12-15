using System.Collections.Generic;
using GoldMineFrontier.Combat;
using GoldMineFrontier.Core;
using GoldMineFrontier.Raid;
using NUnit.Framework;
using UnityEngine;

namespace GoldMineFrontier.Tests.EditMode
{
    /// <summary>
    /// STEP 102: the thieves' decisions (developer decisions) — walk to the nearest gold vault they can reach, stay 10 game minutes, run
    /// to the nearest map edge and leave; hit back when hit by a guard in reach; at 30% health (18 of 60) or less run away hurt (slower)
    /// without fighting; lie down when caught; another vault when one is gone or cannot be reached, run when none is left.
    /// (도둑 판단: 창고 접근·훔치기·도주·반격·다친 도주·제압·목표 변경·접근 불가)
    /// </summary>
    public class ThiefTacticsTests
    {
        private static readonly Vector3 VaultA = new Vector3(12f, 0f, -15f);
        private static readonly Vector3 VaultB = new Vector3(-10f, 0f, 10f);
        private static readonly GameId T1 = new GameId(EntityKind.Thief, 1);
        private static readonly GameId G1 = new GameId(EntityKind.Guard, 9);

        private ThiefTactics _tactics;
        private readonly List<ThiefSense> _thieves = new List<ThiefSense>();
        private readonly List<VaultSighting> _vaults = new List<VaultSighting>();
        private readonly List<GuardSighting> _guards = new List<GuardSighting>();
        private readonly List<ThiefOrder> _orders = new List<ThiefOrder>();

        [SetUp]
        public void SetUp()
        {
            _tactics = new ThiefTactics(ThiefBehaviour.Default);
            _tactics.SetEdge(-28.5f, -28.5f, 28.5f, 28.5f);
            _thieves.Clear();
            _vaults.Clear();
            _guards.Clear();
            _orders.Clear();
            _vaults.Add(new VaultSighting(1, VaultA));
            _vaults.Add(new VaultSighting(2, VaultB));
        }

        private static ThiefSense Thief(Vector3 at, int health = 60)
        {
            return new ThiefSense { Id = T1, Position = at, Health = health, MaxHealth = 60, AttackRange = 1.5f, LastHitBy = GameId.None, LastHitTime = -1d };
        }

        private ThiefOrder Think(double now = 0d, long minute = 600)
        {
            _tactics.Think(now, minute, _thieves, _vaults, _guards, _orders);
            return _orders[0];
        }

        [Test]
        public void ComesIn_WalksToTheNearestVault()
        {
            _thieves.Add(Thief(new Vector3(20f, 0f, -15f)));
            ThiefOrder order = Think();
            Assert.AreEqual(ThiefMode.Approaching, _tactics.ModeOf(T1));
            Assert.AreEqual(ThiefOrderKind.MoveTo, order.Kind);
            Assert.AreEqual(VaultA, order.Point);
            Assert.AreEqual(1, _tactics.VaultOf(T1));
            Assert.IsFalse(order.Wounded);
        }

        [Test]
        public void AtTheVault_Steals10Minutes_ThenRunsToTheNearestEdge_AndLeaves()
        {
            _thieves.Add(Thief(VaultA + new Vector3(0.5f, 0f, 0f)));
            Assert.AreEqual(ThiefOrderKind.Hold, Think(0d, 600).Kind);
            Assert.AreEqual(ThiefMode.Stealing, _tactics.ModeOf(T1));
            Assert.AreEqual(ThiefOrderKind.Hold, Think(0d, 609).Kind, "still stealing after 9 minutes");
            Assert.AreEqual(ThiefOrderKind.Steal, Think(0d, 610).Kind, "STEP 104: takes the gold at 10 minutes");
            ThiefOrder order = Think(0d, 610);
            Assert.AreEqual(ThiefMode.Fleeing, _tactics.ModeOf(T1), "runs after 10 minutes");
            Assert.AreEqual(ThiefOrderKind.MoveTo, order.Kind);
            Assert.AreEqual(new Vector3(12.5f, 0f, -28.5f), order.Point, "straight to the nearest (south) edge");
            Assert.IsFalse(order.Wounded, "not hurt: full speed");
            _thieves[0] = Thief(new Vector3(12.5f, 0f, -28f));
            Assert.AreEqual(ThiefOrderKind.Leave, Think(0d, 615).Kind);
            Assert.AreEqual(ThiefMode.Escaped, _tactics.ModeOf(T1));
        }

        [Test]
        public void ArrivalReport_StartsStealing_AndAtTheEdge_Escapes()
        {
            _thieves.Add(Thief(new Vector3(20f, 0f, -15f)));
            Think();
            _tactics.ReportArrived(T1, 600);
            Assert.AreEqual(ThiefMode.Stealing, _tactics.ModeOf(T1));
            Think(0d, 611);
            Assert.AreEqual(ThiefMode.Fleeing, _tactics.ModeOf(T1));
            _tactics.ReportArrived(T1, 612);
            Assert.AreEqual(ThiefMode.Escaped, _tactics.ModeOf(T1));
        }

        [Test]
        public void VaultGone_GoesForAnother_NoneLeft_Runs()
        {
            _thieves.Add(Thief(new Vector3(20f, 0f, -15f)));
            Think();
            _vaults.RemoveAt(0);
            ThiefOrder order = Think();
            Assert.AreEqual(VaultB, order.Point, "the other vault");
            Assert.AreEqual(2, _tactics.VaultOf(T1));
            _vaults.Clear();
            order = Think();
            Assert.AreEqual(ThiefMode.Fleeing, _tactics.ModeOf(T1), "no vault left: gives up");
            Assert.AreEqual(ThiefOrderKind.MoveTo, order.Kind);
        }

        [Test]
        public void VaultCannotBeReached_IsGivenUp()
        {
            _thieves.Add(Thief(new Vector3(20f, 0f, -15f)));
            _tactics.PathCheck = (from, to) => to != VaultA;
            Assert.AreEqual(VaultB, Think().Point, "the unreachable nearer vault is skipped");
            _tactics.PathCheck = null;
            _tactics.ReportMoveFailed(T1); // the walk to B failed on the way
            Assert.AreEqual(VaultA, Think().Point);
            _tactics.ReportMoveFailed(T1);
            Think();
            Assert.AreEqual(ThiefMode.Fleeing, _tactics.ModeOf(T1), "every vault failed: runs");
        }

        [Test]
        public void HitByAGuardInReach_HitsBack_ThenGoesOn()
        {
            ThiefSense t = Thief(new Vector3(20f, 0f, -15f), 50);
            t.LastHitBy = G1;
            t.LastHitTime = 10d;
            _thieves.Add(t);
            _guards.Add(new GuardSighting(G1, new Vector3(21f, 0f, -15f)));
            ThiefOrder order = Think(10.5d);
            Assert.AreEqual(ThiefOrderKind.Attack, order.Kind);
            Assert.AreEqual(G1, order.Target);
            Assert.AreEqual(ThiefMode.Fighting, _tactics.ModeOf(T1));
            order = Think(13d); // no new hit for 3 seconds
            Assert.AreEqual(ThiefMode.Approaching, _tactics.ModeOf(T1), "back to the vault");
            Assert.AreEqual(ThiefOrderKind.MoveTo, order.Kind);
        }

        [Test]
        public void HitWhileStealing_HitsBack_ThenStealsOn()
        {
            _thieves.Add(Thief(VaultA));
            Think(0d, 600);
            ThiefSense t = Thief(VaultA, 50);
            t.LastHitBy = G1;
            t.LastHitTime = 5d;
            _thieves[0] = t;
            _guards.Add(new GuardSighting(G1, VaultA + new Vector3(1f, 0f, 0f)));
            Assert.AreEqual(ThiefOrderKind.Attack, Think(5d, 603).Kind);
            Assert.AreEqual(ThiefOrderKind.Hold, Think(9d, 604).Kind);
            Assert.AreEqual(ThiefMode.Stealing, _tactics.ModeOf(T1), "the steal time keeps running");
            Assert.AreEqual(ThiefOrderKind.Steal, Think(9d, 610).Kind, "takes the gold at 10 minutes as before (STEP 104)");
            Assert.AreEqual(ThiefOrderKind.MoveTo, Think(9d, 610).Kind, "then runs");
        }

        [Test]
        public void At18Health_RunsAwayHurt_AndDoesNotFight()
        {
            Assert.AreEqual(18, ThiefBehaviour.Default.FleeHealth(60), "30% of 60");
            ThiefSense t = Thief(new Vector3(20f, 0f, -15f), 18);
            t.LastHitBy = G1;
            t.LastHitTime = 10d;
            _thieves.Add(t);
            _guards.Add(new GuardSighting(G1, new Vector3(21f, 0f, -15f)));
            ThiefOrder order = Think(10.2d);
            Assert.AreEqual(ThiefMode.Fleeing, _tactics.ModeOf(T1));
            Assert.AreEqual(ThiefOrderKind.MoveTo, order.Kind, "runs instead of hitting back");
            Assert.IsTrue(order.Wounded, "hurt: slower");
            Assert.IsTrue(_tactics.IsWounded(T1));
            Assert.AreEqual(new Vector3(28.5f, 0f, -15f), order.Point, "nearest (east) edge");
            Assert.AreEqual(2.0f, ThiefBehaviour.Default.WoundedSpeed, "slower than a guard (2.5)");
        }

        [Test]
        public void Caught_LiesDown()
        {
            ThiefSense t = Thief(new Vector3(0f, 0f, 0f), 0);
            t.IsDown = true;
            _thieves.Add(t);
            Assert.AreEqual(ThiefOrderKind.LieDown, Think().Kind);
            Assert.AreEqual(ThiefMode.Down, _tactics.ModeOf(T1));
        }

        [Test]
        public void NoWayToAnEdge_TriesTheNextSide_ThenSlipsAway()
        {
            _thieves.Add(Thief(new Vector3(20f, 0f, -20f), 10));
            Vector3 first = Think().Point;
            _tactics.ReportMoveFailed(T1);
            Vector3 second = Think().Point;
            Assert.AreNotEqual(first, second, "another side");
            _tactics.ReportMoveFailed(T1);
            _tactics.ReportMoveFailed(T1);
            _tactics.ReportMoveFailed(T1);
            Assert.AreEqual(ThiefOrderKind.Leave, Think().Kind, "every side failed: leaves where it stands");
        }

        [Test]
        public void RulesAndStates()
        {
            var errors = new List<string>();
            Assert.IsTrue(ThiefBehaviour.Default.IsValid(errors), string.Join(" ", errors));
            Assert.IsFalse(new ThiefBehaviour(10, 100, 2f, 2d, 1f).IsValid(errors), "flee share below 100%");
            Assert.IsFalse(new ThiefBehaviour(10, 30, 0f, 2d, 1f).IsValid(errors), "a speed above 0");
            Assert.AreEqual(CombatState.Moving, ThiefController.CombatStateOf(ThiefMode.Approaching));
            Assert.AreEqual(CombatState.Idle, ThiefController.CombatStateOf(ThiefMode.Stealing));
            Assert.AreEqual(CombatState.Attacking, ThiefController.CombatStateOf(ThiefMode.Fighting));
            Assert.AreEqual(CombatState.Retreating, ThiefController.CombatStateOf(ThiefMode.Fleeing));
            Assert.AreEqual(CombatState.Down, ThiefController.CombatStateOf(ThiefMode.Down));
            Assert.AreEqual(new Vector3(-28.5f, 0f, 3f), _tactics.NearestEdgePoint(new Vector3(-25f, 0f, 3f)));
        }
    }
}
