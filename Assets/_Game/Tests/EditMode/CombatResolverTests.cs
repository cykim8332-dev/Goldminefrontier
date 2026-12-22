using System.Collections.Generic;
using GoldMineFrontier.Combat;
using GoldMineFrontier.Core;
using GoldMineFrontier.Data;
using NUnit.Framework;
using UnityEditor;

namespace GoldMineFrontier.Tests.EditMode
{
    /// <summary>
    /// STEP 099: attack, damage and going down (developer decisions) — every attack hits for the fixed damage, the first attack comes
    /// at once in reach and then one per interval (game-speed seconds), the same attack is never applied twice, down characters
    /// neither attack nor get hit, a down guard gets up after 60 game minutes with 50 health, a thief stays caught.
    /// (공격 거리·주기·피해·제압·중복 방지·회복 계산)
    /// </summary>
    public class CombatResolverTests
    {
        private const string Folder = "Assets/_Game/Data/Configs/Combat/";

        private CombatantDefinition _guardCard;
        private CombatantDefinition _thiefCard;
        private EventBus _events;
        private CombatRoster _roster;
        private CombatResolver _resolver;
        private long _minute;
        private long _key;
        private readonly List<CombatUnitDownEvent> _downs = new List<CombatUnitDownEvent>();
        private readonly List<CombatUnitRecoveredEvent> _ups = new List<CombatUnitRecoveredEvent>();
        private CombatUnit _guard;
        private CombatUnit _thief;

        [SetUp]
        public void SetUp()
        {
            _guardCard = AssetDatabase.LoadAssetAtPath<CombatantDefinition>(Folder + "Combatant_Guard.asset");
            _thiefCard = AssetDatabase.LoadAssetAtPath<CombatantDefinition>(Folder + "Combatant_Thief.asset");
            _events = new EventBus();
            _events.Subscribe<CombatUnitDownEvent>(e => _downs.Add(e));
            _events.Subscribe<CombatUnitRecoveredEvent>(e => _ups.Add(e));
            _roster = new CombatRoster(new IdGenerator().Next);
            _minute = 600;
            _key = 0;
            _resolver = new CombatResolver(_roster, _events, () => _minute);
            Assert.IsTrue(_roster.TryAdd(_guardCard, out _guard));
            Assert.IsTrue(_roster.TryAdd(_thiefCard, out _thief));
        }

        [TearDown]
        public void TearDown()
        {
            _downs.Clear();
            _ups.Clear();
        }

        private AttackResult Hit(CombatUnit attacker, CombatUnit target, float distance = 1f) =>
            _resolver.TryAttack(attacker.Id, target.Id, distance, ++_key, out _);

        /// <summary>Hits again and again, waiting one interval between hits, until the target is down. Returns the hits.</summary>
        private int HitUntilDown(CombatUnit attacker, CombatUnit target)
        {
            int hits = 0;
            while (!target.IsDown && hits < 1000)
            {
                Assert.AreEqual(AttackResult.Success, Hit(attacker, target));
                hits++;
                _resolver.Advance(attacker.Card.AttackIntervalSeconds);
            }
            return hits;
        }

        [Test]
        public void Reach_OnlyWithinTheAttackRange()
        {
            float reach = _guardCard.AttackRange; // STEP 117: a rifle, 12 m
            Assert.AreEqual(AttackResult.OutOfRange, _resolver.CanAttack(_guard.Id, _thief.Id, reach + 0.1f));
            Assert.AreEqual(AttackResult.OutOfRange, Hit(_guard, _thief, reach + 3.5f));
            Assert.AreEqual(60, _thief.Health, "no damage from afar");
            Assert.AreEqual(AttackResult.Success, _resolver.CanAttack(_guard.Id, _thief.Id, reach), "exactly at the reach is fine");
            Assert.AreEqual(AttackResult.Success, Hit(_guard, _thief, reach));
            Assert.AreEqual(AttackResult.Invalid, _resolver.CanAttack(_thief.Id, _guard.Id, -1f));
            Assert.AreEqual(AttackResult.Invalid, _resolver.CanAttack(_thief.Id, _guard.Id, float.NaN));
        }

        [Test]
        public void FirstAttack_AtOnce_ThenOnePerInterval()
        {
            Assert.AreEqual(AttackResult.Success, Hit(_guard, _thief), "first attack at once");
            Assert.AreEqual(50, _thief.Health, "fixed damage 10");
            Assert.AreEqual(AttackResult.NotReady, Hit(_guard, _thief), "not again before 1 s");
            _resolver.Advance(0.99f);
            Assert.AreEqual(AttackResult.NotReady, Hit(_guard, _thief));
            _resolver.Advance(0.01f);
            Assert.AreEqual(AttackResult.Success, Hit(_guard, _thief), "after 1 s");
            Assert.AreEqual(40, _thief.Health);

            Assert.AreEqual(AttackResult.Success, Hit(_thief, _guard), "the thief has its own timer");
            Assert.AreEqual(94, _guard.Health, "fixed damage 6");
            _resolver.Advance(1.0f);
            Assert.AreEqual(AttackResult.NotReady, Hit(_thief, _guard), "the thief waits 1.2 s");
            _resolver.Advance(0.2f);
            Assert.AreEqual(AttackResult.Success, Hit(_thief, _guard));
            Assert.AreEqual(88, _guard.Health);
        }

        [Test]
        public void Clock_StandsStillWhenPaused_AndFollowsTheSpeed()
        {
            Assert.AreEqual(AttackResult.Success, Hit(_guard, _thief));
            _resolver.Advance(0f); // paused: SimulationDeltaTime is 0
            _resolver.Advance(-1f);
            _resolver.Advance(float.NaN);
            Assert.AreEqual(0.0, _resolver.Now, 1e-9);
            Assert.AreEqual(AttackResult.NotReady, Hit(_guard, _thief), "no attacks while paused");
            _resolver.Advance(0.5f * 2f); // half a real second at 2x speed
            Assert.AreEqual(AttackResult.Success, Hit(_guard, _thief), "2x speed attacks twice as often");
        }

        [Test]
        public void Thief_GoesDownAfterSixHits_HealthNeverBelowZero_OneEvent()
        {
            int hits = HitUntilDown(_guard, _thief);
            Assert.AreEqual(6, hits, "60 health / 10 damage");
            Assert.AreEqual(0, _thief.Health);
            Assert.IsTrue(_thief.IsDown);
            Assert.IsTrue(_thief.IsCaught, "a thief does not get up");
            Assert.AreEqual(1, _downs.Count, "one down event");
            Assert.AreEqual(_thief.Id, _downs[0].UnitId);
            Assert.AreEqual(_guard.Id, _downs[0].ByUnitId);
            Assert.IsTrue(_downs[0].IsCaught);
            Assert.AreEqual(600, _downs[0].TotalMinutes);

            // A last hit bigger than the health left takes only what is left.
            CombatUnit thief2 = Add(_thiefCard);
            thief2.SetHealth(4);
            Assert.AreEqual(AttackResult.Success, _resolver.TryAttack(_guard.Id, thief2.Id, 1f, ++_key, out int damage));
            Assert.AreEqual(4, damage);
            Assert.AreEqual(0, thief2.Health);
        }

        [Test]
        public void DownCharacters_NeitherGetHitNorAttack()
        {
            HitUntilDown(_guard, _thief);
            _resolver.Advance(10f);
            Assert.AreEqual(AttackResult.TargetDown, Hit(_guard, _thief), "no hitting someone already down");
            Assert.AreEqual(AttackResult.AttackerDown, Hit(_thief, _guard), "a down thief cannot attack");
            Assert.AreEqual(100, _guard.Health);
            Assert.AreEqual(1, _downs.Count, "still one event");
        }

        [Test]
        public void SameSide_Itself_AndUnknown_AreRefused()
        {
            CombatUnit guard2 = Add(_guardCard);
            Assert.AreEqual(AttackResult.NotEnemy, Hit(_guard, guard2));
            Assert.AreEqual(AttackResult.NotEnemy, Hit(_guard, _guard));
            Assert.AreEqual(AttackResult.NotFound, _resolver.TryAttack(_guard.Id, new GameId(EntityKind.Thief, 99), 1f, ++_key, out _));
            Assert.AreEqual(AttackResult.NotFound, _resolver.TryAttack(GameId.None, _thief.Id, 1f, ++_key, out _));
            Assert.AreEqual(100, guard2.Health);
        }

        [Test]
        public void SameAttack_IsAppliedOnlyOnce()
        {
            Assert.AreEqual(AttackResult.Success, _resolver.TryAttack(_guard.Id, _thief.Id, 1f, 5, out _));
            _resolver.Advance(5f);
            Assert.AreEqual(AttackResult.Duplicate, _resolver.TryAttack(_guard.Id, _thief.Id, 1f, 5, out int damage), "same key again");
            Assert.AreEqual(0, damage);
            Assert.AreEqual(AttackResult.Duplicate, _resolver.TryAttack(_guard.Id, _thief.Id, 1f, 4, out _), "an older key");
            Assert.AreEqual(AttackResult.Invalid, _resolver.TryAttack(_guard.Id, _thief.Id, 1f, 0, out _));
            Assert.AreEqual(50, _thief.Health, "damaged once");
            Assert.AreEqual(AttackResult.Success, _resolver.TryAttack(_guard.Id, _thief.Id, 1f, 6, out _), "a new key");
            Assert.AreEqual(40, _thief.Health);
        }

        [Test]
        public void Guard_GetsUpAfter60GameMinutes_WithHalfHealth_ThiefStaysCaught()
        {
            HitUntilDown(_thief, _guard);
            Assert.IsTrue(_guard.IsDown);
            Assert.IsFalse(_guard.IsCaught, "a guard gets up later");
            Assert.AreEqual(600, _guard.DownSinceMinute);
            CombatUnit thief2 = Add(_thiefCard);
            HitUntilDown(Add(_guardCard), thief2);

            Assert.AreEqual(0, _resolver.OnGameMinute(659), "59 minutes: still down");
            Assert.IsTrue(_guard.IsDown);
            Assert.AreEqual(1, _resolver.OnGameMinute(660), "60 minutes: up");
            Assert.IsFalse(_guard.IsDown);
            Assert.AreEqual(CombatState.Idle, _guard.State);
            Assert.AreEqual(50, _guard.Health);
            Assert.AreEqual(1, _ups.Count);
            Assert.AreEqual(_guard.Id, _ups[0].UnitId);
            Assert.AreEqual(50, _ups[0].Health);
            Assert.AreEqual(0, _resolver.OnGameMinute(661), "only once");
            Assert.AreEqual(0, _resolver.OnGameMinute(5000));
            Assert.IsTrue(thief2.IsCaught, "a thief never gets up");
            Assert.AreEqual(AttackResult.Success, Hit(_guard, _thief), "a guard that got up can fight at once");
        }

        [Test]
        public void OneGuardAgainstOneThief_TheGuardWins_WithTheExpectedHealthLeft()
        {
            // Both in reach, each attacks whenever ready; step the clock in 0.1 s.
            int steps = 0;
            while (!_guard.IsDown && !_thief.IsDown && steps < 10_000)
            {
                Hit(_guard, _thief);
                if (!_thief.IsDown)
                {
                    Hit(_thief, _guard);
                }
                _resolver.Advance(0.1f);
                steps++;
            }
            Assert.IsTrue(_thief.IsDown, "the guard wins one on one");
            Assert.IsFalse(_guard.IsDown);
            // The guard's 6th hit lands at 5.0 s; the thief hit at 0, 1.2, 2.4, 3.6 and 4.8 s = 5 hits x 6.
            Assert.AreEqual(70, _guard.Health);
        }

        [Test]
        public void NewGame_RestartsTheClock()
        {
            _resolver.Advance(30f);
            _resolver.ResetToNewGame();
            Assert.AreEqual(0.0, _resolver.Now, 1e-9);
        }

        private CombatUnit Add(CombatantDefinition card)
        {
            Assert.IsTrue(_roster.TryAdd(card, out CombatUnit unit));
            return unit;
        }
    }
}
