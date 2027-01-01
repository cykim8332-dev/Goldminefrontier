using System.Collections.Generic;
using GoldMineFrontier.Combat;
using GoldMineFrontier.Core;
using GoldMineFrontier.Data;
using GoldMineFrontier.Workers;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace GoldMineFrontier.Tests.EditMode
{
    /// <summary>
    /// STEP 101: the guards' decisions (developer decisions) — patrol to any spot in the 15 m zone and wait 5–10 game minutes, see
    /// thieves within 10 m or take a thief inside the zone when nearest, attack at 1.5 m, let a thief go 20 m from the post, walk back
    /// to the post at 30 health and rest to 70 (1 a minute), fight back when hit while retreating, lie down when down, stand still
    /// when unpaid, and handle walks that fail. Also the combat system's healing and the combat position list.
    /// (경비원 판단: 순찰·발견·담당·공격·포기·후퇴·회복·반격·쓰러짐·미지급·길 실패)
    /// </summary>
    public class GuardTacticsTests
    {
        private static readonly Vector3 Post = new Vector3(0f, 0f, 0f);
        private const float Zone = 15f;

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
                Id = id, Position = at, Home = new Vector3(-5f, 0f, 0f), Health = health, AttackRange = 1.5f,
                LastHitBy = GameId.None, LastHitTime = -1d,
            };
        }

        private GuardOrder Think(double now = 0d, long minute = 600)
        {
            _tactics.Think(now, minute, _guards, _threats, _orders);
            return _orders[0];
        }

        [Test]
        public void Patrol_WalksToSpotsInsideTheZone_ThenWaits5To10Minutes()
        {
            _guards.Add(Guard(G1, new Vector3(-5f, 0f, 0f)));
            for (int i = 0; i < 50; i++)
            {
                GuardOrder order = Think(0d, 600);
                Assert.AreEqual(GuardOrderKind.MoveTo, order.Kind);
                Assert.AreEqual(GuardMode.Patrolling, _tactics.ModeOf(G1));
                Assert.LessOrEqual(CombatPositions.FlatDistance(order.Point, Post), Zone, "patrol spot inside the zone");
                Assert.AreEqual(order.Point, Think(0d, 600).Point, "the same spot until it gets there");
                _tactics.ReportArrived(G1, 600);
                Assert.AreEqual(GuardOrderKind.Hold, Think(0d, 604).Kind, "waits at least 5 minutes");
                Assert.AreEqual(GuardOrderKind.Hold, Think(0d, 604).Kind);
                Assert.AreEqual(GuardOrderKind.MoveTo, Think(0d, 610).Kind, "moves on after at most 10 minutes");
                _tactics.ResetToNewGame();
            }
        }

        [Test]
        public void ThiefWithin10m_IsChased_AttackedAt1point5m()
        {
            _guards.Add(Guard(G1, new Vector3(-5f, 0f, 0f)));
            _threats.Add(new ThreatSense(T1, new Vector3(-5f, 0f, 9.5f)));
            GuardOrder order = Think();
            Assert.AreEqual(GuardMode.Chasing, _tactics.ModeOf(G1));
            Assert.AreEqual(GuardOrderKind.MoveTo, order.Kind);
            Assert.AreEqual(T1, order.Target);
            Assert.AreEqual(new Vector3(-5f, 0f, 9.5f), order.Point, "walks to the thief");

            _guards[0] = Guard(G1, new Vector3(-5f, 0f, 8f));
            order = Think();
            Assert.AreEqual(GuardMode.Fighting, _tactics.ModeOf(G1));
            Assert.AreEqual(GuardOrderKind.Attack, order.Kind);
            Assert.AreEqual(T1, order.Target);
        }

        [Test]
        public void ThiefInsideTheZone_IsTakenByTheNearestFreeGuardOnly()
        {
            _guards.Add(Guard(G1, new Vector3(-12f, 0f, 0f))); // 24 m from the thief
            _guards.Add(Guard(G2, new Vector3(-2f, 0f, 0f)));  // 14 m from the thief
            _threats.Add(new ThreatSense(T1, new Vector3(12f, 0f, 0f)));
            Think();
            Assert.AreEqual(GameId.None, _tactics.TargetOf(G1), "the farther guard keeps patrolling");
            Assert.AreEqual(GuardMode.Patrolling, _tactics.ModeOf(G1));
            Assert.AreEqual(T1, _tactics.TargetOf(G2), "the nearest guard takes the thief in the zone");
            Assert.AreEqual(GuardMode.Chasing, _tactics.ModeOf(G2));
        }

        [Test]
        public void ThiefOutsideTheZoneAndFarAway_IsIgnored()
        {
            _guards.Add(Guard(G1, new Vector3(-5f, 0f, 0f)));
            _threats.Add(new ThreatSense(T1, new Vector3(17f, 0f, 0f))); // outside the zone, 22 m from the guard
            Think();
            Assert.AreEqual(GuardMode.Patrolling, _tactics.ModeOf(G1));
            Assert.AreEqual(GameId.None, _tactics.TargetOf(G1));
        }

        [Test]
        public void ThiefBeyond20mFromThePost_IsLetGo_GuardWalksBackIntoTheZone()
        {
            _guards.Add(Guard(G1, new Vector3(14f, 0f, 0f)));
            _threats.Add(new ThreatSense(T1, new Vector3(19f, 0f, 0f)));
            Think();
            Assert.AreEqual(GuardMode.Chasing, _tactics.ModeOf(G1), "still chased 19 m from the post");
            _guards[0] = Guard(G1, new Vector3(17f, 0f, 0f));
            _threats[0] = new ThreatSense(T1, new Vector3(20.5f, 0f, 0f));
            GuardOrder order = Think();
            Assert.AreEqual(GuardMode.Returning, _tactics.ModeOf(G1), "let go beyond zone + 5 m");
            Assert.AreEqual(GameId.None, _tactics.TargetOf(G1));
            Assert.AreEqual(GuardOrderKind.MoveTo, order.Kind);
            Assert.LessOrEqual(CombatPositions.FlatDistance(order.Point, Post), Zone, "back into the zone");
            _tactics.ReportArrived(G1, 600);
            Assert.AreEqual(GuardMode.Patrolling, _tactics.ModeOf(G1));
        }

        [Test]
        public void ThiefCaught_GuardReturnsToPatrol()
        {
            _guards.Add(Guard(G1, new Vector3(0f, 0f, 0f)));
            _threats.Add(new ThreatSense(T1, new Vector3(1f, 0f, 0f)));
            Assert.AreEqual(GuardOrderKind.Attack, Think().Kind);
            _threats.Clear(); // down thieves are not threats
            Assert.AreEqual(GuardOrderKind.MoveTo, Think().Kind);
            Assert.AreEqual(GuardMode.Returning, _tactics.ModeOf(G1));
        }

        [Test]
        public void At30Health_WalksBackToThePost_RestsThere_PatrolsAgainAt70()
        {
            _guards.Add(Guard(G1, new Vector3(8f, 0f, 0f), 30));
            _threats.Add(new ThreatSense(T1, new Vector3(9f, 0f, 0f)));
            GuardOrder order = Think(5d);
            Assert.AreEqual(GuardMode.Retreating, _tactics.ModeOf(G1), "30 or less: retreat, even next to a thief");
            Assert.AreEqual(GuardOrderKind.MoveTo, order.Kind);
            Assert.AreEqual(new Vector3(-5f, 0f, 0f), order.Point, "to its place at the post");
            _guards[0] = Guard(G1, new Vector3(-4.2f, 0f, 0f), 30);
            Assert.AreEqual(GuardOrderKind.Hold, Think(8d).Kind);
            Assert.AreEqual(GuardMode.Recovering, _tactics.ModeOf(G1), "rests within 1.5 m of its place");
            _guards[0] = Guard(G1, new Vector3(-4.2f, 0f, 0f), 69);
            Think(9d);
            Assert.AreEqual(GuardMode.Recovering, _tactics.ModeOf(G1), "not yet at 69");
            _guards[0] = Guard(G1, new Vector3(-4.2f, 0f, 0f), 70);
            Think(10d);
            Assert.AreNotEqual(GuardMode.Recovering, _tactics.ModeOf(G1), "back to work at 70");
            Assert.AreNotEqual(GuardMode.Retreating, _tactics.ModeOf(G1));
        }

        [Test]
        public void HitWhileRetreating_FightsBack_ThenGoesOnRetreating()
        {
            _guards.Add(Guard(G1, new Vector3(3f, 0f, 0f), 25));
            Think(10d); // starts to retreat at combat second 10
            Assert.AreEqual(GuardMode.Retreating, _tactics.ModeOf(G1));
            GuardSense hit = Guard(G1, new Vector3(3f, 0f, 0f), 19);
            hit.LastHitBy = T1;
            hit.LastHitTime = 11d;
            _guards[0] = hit;
            _threats.Add(new ThreatSense(T1, new Vector3(4f, 0f, 0f)));
            GuardOrder order = Think(11.5d);
            Assert.AreEqual(GuardOrderKind.Attack, order.Kind, "fights back against the thief that hit it");
            Assert.AreEqual(T1, order.Target);
            Assert.AreEqual(GuardMode.Fighting, _tactics.ModeOf(G1));
            _threats.Clear(); // caught
            order = Think(12d);
            Assert.AreEqual(GuardMode.Retreating, _tactics.ModeOf(G1), "then goes on to the post");
            Assert.AreEqual(GuardOrderKind.MoveTo, order.Kind);
        }

        [Test]
        public void HitFromBeforeTheRetreat_DoesNotStopIt()
        {
            GuardSense g = Guard(G1, new Vector3(3f, 0f, 0f), 28);
            g.LastHitBy = T1;
            g.LastHitTime = 10d; // the hit that took it to 28
            _guards.Add(g);
            _threats.Add(new ThreatSense(T1, new Vector3(4f, 0f, 0f)));
            GuardOrder order = Think(10d);
            Assert.AreEqual(GuardMode.Retreating, _tactics.ModeOf(G1), "gets away from the fight first");
            Assert.AreEqual(GuardOrderKind.MoveTo, order.Kind);
        }

        [Test]
        public void Down_LiesDown_ThenPatrolsAfterGettingUp()
        {
            GuardSense g = Guard(G1, new Vector3(0f, 0f, 0f), 0);
            g.IsDown = true;
            _guards.Add(g);
            _threats.Add(new ThreatSense(T1, new Vector3(1f, 0f, 0f)));
            Assert.AreEqual(GuardOrderKind.LieDown, Think().Kind);
            Assert.AreEqual(GuardMode.Down, _tactics.ModeOf(G1));
            _threats.Clear();
            _guards[0] = Guard(G1, new Vector3(0f, 0f, 0f), 50); // got up with 50
            Assert.AreEqual(GuardOrderKind.MoveTo, Think().Kind);
            Assert.AreEqual(GuardMode.Patrolling, _tactics.ModeOf(G1));
        }

        [Test]
        public void Unpaid_StandsStill_EvenWithAThiefNextToIt()
        {
            GuardSense g = Guard(G1, new Vector3(0f, 0f, 0f));
            g.IsUnpaid = true;
            _guards.Add(g);
            _threats.Add(new ThreatSense(T1, new Vector3(1f, 0f, 0f)));
            Assert.AreEqual(GuardOrderKind.Hold, Think().Kind);
            Assert.AreEqual(GuardMode.Unpaid, _tactics.ModeOf(G1));
            _guards[0] = Guard(G1, new Vector3(0f, 0f, 0f));
            Assert.AreEqual(GuardOrderKind.Attack, Think().Kind, "paid again: back to work");
        }

        [Test]
        public void WalkFailed_PatrolPicksAnotherSpot_ChaseLeavesThatThiefAlone10Seconds()
        {
            _guards.Add(Guard(G1, new Vector3(-5f, 0f, 0f)));
            Vector3 first = Think().Point;
            _tactics.ReportMoveFailed(G1, 0d);
            GuardOrder waiting = Think(0.5d);
            Assert.AreEqual(GuardOrderKind.Hold, waiting.Kind, "STEP 131: stands a moment after a failed patrol walk");
            Assert.AreEqual(GuardMode.Patrolling, _tactics.ModeOf(G1));
            Vector3 second = Think(GuardTactics.PatrolRetrySeconds).Point;
            Assert.AreNotEqual(first, second, "another patrol spot after the wait");

            _threats.Add(new ThreatSense(T1, new Vector3(-5f, 0f, 6f)));
            _threats.Add(new ThreatSense(T2, new Vector3(-5f, 0f, 8f)));
            Assert.AreEqual(T1, Think(20d).Target);
            _tactics.ReportMoveFailed(G1, 20d);
            Assert.IsTrue(_tactics.IsIgnoring(G1, T1, 25d));
            GuardOrder order = Think(21d);
            Assert.AreEqual(T2, order.Target, "the other thief is still chased");
            _threats.RemoveAt(1);
            order = Think(22d);
            Assert.AreEqual(GuardMode.Returning, _tactics.ModeOf(G1), "the unreachable thief is left alone");
            Think(30.5d);
            Assert.AreEqual(T1, _tactics.TargetOf(G1), "tried again after 10 seconds");
        }

        [Test]
        public void WalkFailedOverAndOver_SpotsAreTriedOncePerWait_AThiefIsStillChased()
        {
            // STEP 131: a guard shut in by buildings used to pick (and test) a new patrol spot every frame
            int tested = 0;
            _tactics.SpotFilter = spot => { tested++; return true; };
            _guards.Add(Guard(G1, new Vector3(-5f, 0f, 0f)));
            int walks = 0;
            for (int frame = 0; frame < 300; frame++) // 10 combat seconds at 30 frames a second
            {
                double now = frame / 30d;
                GuardOrder order = Think(now);
                if (order.Kind == GuardOrderKind.MoveTo)
                {
                    walks++;
                    _tactics.ReportMoveFailed(G1, now); // every walk fails at once
                }
            }
            Assert.LessOrEqual(walks, 11, "at most one new spot per wait (was 300)");
            Assert.GreaterOrEqual(walks, 9, "still tries again after each wait");
            Assert.AreEqual(walks, tested, "one spot check per new spot");

            _tactics.ReportMoveFailed(G1, 20d);
            Assert.AreEqual(GuardOrderKind.Hold, Think(20.1d).Kind, "waiting");
            _threats.Add(new ThreatSense(T1, new Vector3(-5f, 0f, 6f)));
            GuardOrder chase = Think(20.2d);
            Assert.AreEqual(T1, chase.Target, "a thief in sight is chased during the wait");
            Assert.AreEqual(GuardMode.Chasing, _tactics.ModeOf(G1));
        }

        [Test]
        public void CombatStateFollowsTheMode()
        {
            Assert.AreEqual(CombatState.Moving, GuardTactics.CombatStateOf(GuardMode.Patrolling));
            Assert.AreEqual(CombatState.Moving, GuardTactics.CombatStateOf(GuardMode.Chasing));
            Assert.AreEqual(CombatState.Attacking, GuardTactics.CombatStateOf(GuardMode.Fighting));
            Assert.AreEqual(CombatState.Retreating, GuardTactics.CombatStateOf(GuardMode.Retreating));
            Assert.AreEqual(CombatState.Idle, GuardTactics.CombatStateOf(GuardMode.Recovering));
            Assert.AreEqual(CombatState.Idle, GuardTactics.CombatStateOf(GuardMode.Unpaid));
            Assert.AreEqual(CombatState.Down, GuardTactics.CombatStateOf(GuardMode.Down));
            var errors = new List<string>();
            Assert.IsTrue(GuardBehaviour.Default.IsValid(errors), string.Join(" ", errors));
            Assert.IsFalse(new GuardBehaviour(10f, 5f, 70, 30, 1, 5, 10, 10d, 2d, 1.5f).IsValid(errors), "resume must be above retreat");
        }

        [Test]
        public void Heal_AddsUpTo70_NeverForTheDown_AndPositionsAreFlat()
        {
            var roster = new CombatRoster(new IdGenerator().Next);
            var resolver = new CombatResolver(roster, null, () => 0);
            var card = AssetDatabase.LoadAssetAtPath<CombatantDefinition>("Assets/_Game/Data/Configs/Combat/Combatant_Guard.asset");
            Assert.IsTrue(roster.TryAdd(card, out CombatUnit guard));
            guard.SetHealth(68);
            Assert.AreEqual(1, resolver.TryHeal(guard.Id, 1, 70));
            Assert.AreEqual(1, resolver.TryHeal(guard.Id, 1, 70));
            Assert.AreEqual(0, resolver.TryHeal(guard.Id, 1, 70), "stops at 70");
            Assert.AreEqual(70, guard.Health);
            Assert.AreEqual(0, resolver.TryHeal(guard.Id, 0, 100), "nothing for 0");
            guard.SetHealth(0);
            Assert.AreEqual(0, resolver.TryHeal(guard.Id, 5, 70), "a down guard gets up only through its recovery");
            Assert.IsTrue(guard.IsDown);

            var positions = new CombatPositions();
            var body = new GameObject("body");
            try
            {
                body.transform.position = new Vector3(3f, 5f, 4f);
                Assert.IsFalse(positions.Register(GameId.None, body.transform));
                Assert.IsTrue(positions.Register(guard.Id, body.transform));
                Assert.IsTrue(positions.TryGet(guard.Id, out Vector3 at));
                Assert.AreEqual(new Vector3(3f, 5f, 4f), at);
                Assert.AreEqual(5f, CombatPositions.FlatDistance(at, Vector3.zero), 1e-4f, "height does not count");
                positions.Unregister(guard.Id, body.transform);
                Assert.IsFalse(positions.Contains(guard.Id));
            }
            finally
            {
                Object.DestroyImmediate(body);
            }
        }
    }
}
